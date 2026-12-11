using DentalClinic.Domain.ClinicBusiness;
using DentalClinic.Domain.Finance;
using DentalClinic.Domain.Treatments;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Infrastructure.Services;

internal sealed record MonthlyRevenue(DateTimeOffset Date, string? Patient, string Service, string Category,
    decimal Amount, decimal Collected)
{
    public decimal Due => Math.Max(0, Amount - Collected);
}

internal sealed record MonthlyExpense(DateTimeOffset Date, string Description, string Category, decimal Amount);
internal sealed record MonthlyDue(string Type, string? Name, decimal Amount, DateTimeOffset? Date, DateOnly? DueDay = null);
internal sealed record MonthlyPaymentMethod(PaymentMethod Method, decimal Amount);

internal sealed record MonthlyTotals(decimal Revenue, decimal Collected, decimal Expenses, decimal DoctorCost,
    decimal PatientDue, decimal? SupplierDue, decimal Inflow, decimal Outflow, decimal Opening)
{
    public decimal SettlementOverlap { get; init; }
    public decimal Profit => Revenue - Expenses - DoctorCost + SettlementOverlap;
    public decimal Closing => Opening + Inflow - Outflow;
}

internal sealed record MonthlyFinancialData(MonthlyTotals? Totals, MonthlyRevenue[] Revenue, MonthlyExpense[] Expenses,
    MonthlyDue[] Dues, MonthlyPaymentMethod[] PaymentMethods, bool OtherCurrencies, bool MixedBranchCurrencies);

internal sealed class MonthlyFinancialDataReader(ApplicationDbContext db)
{
    public async Task<MonthlyFinancialData> ReadAsync(Guid[] branches, string currency, DateTimeOffset from,
        DateTimeOffset to, DateOnly monthEnd, bool mixedCurrencies, CancellationToken token)
    {
        if (mixedCurrencies) return new(null, [], [], [], [], false, true);

        var categories = db.FinancialCategories.IgnoreQueryFilters().AsNoTracking();
        var patients = db.Patients.IgnoreQueryFilters().AsNoTracking();
        var allRevenues = db.Revenues.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.OccurredAt < to);
        var allPayments = db.Payments.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.PaidAt < to);
        var allExpenses = db.Expenses.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.ExpenseDate < to);
        var allCosts = db.DoctorCompensationCosts.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.OccurredAt < to);
        var ledger = db.FinancialTransactions.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.OccurredAt < to);
        var payments = allPayments.Where(x => x.Currency == currency);
        var revenues = allRevenues.Where(x => x.Currency == currency);
        var costs = allCosts.Where(x => x.Currency == currency && x.OccurredAt >= from);

        var revenueRows = await revenues.Where(x => x.OccurredAt >= from)
            .OrderBy(x => x.OccurredAt).ThenBy(x => x.Id)
            .Select(x => new MonthlyRevenue(x.OccurredAt,
                patients.Where(p => p.TenantId == x.TenantId && p.Id == x.PatientId)
                    .Select(p => p.FirstName + " " + (p.MiddleName ?? "") + " " + p.LastName).FirstOrDefault(),
                x.Description,
                categories.Where(c => c.TenantId == x.TenantId && c.Id == x.CategoryId).Select(c => c.Name)
                    .FirstOrDefault() ?? "غير مصنف",
                x.Amount, payments.Where(p => p.TenantId == x.TenantId && p.RevenueId == x.Id)
                    .Sum(p => (decimal?)p.Amount) ?? 0)).ToArrayAsync(token);

        var expenseRows = await allExpenses.Where(x => x.Currency == currency && x.ExpenseDate >= from)
            .OrderBy(x => x.ExpenseDate).ThenBy(x => x.Id)
            .Select(x => new MonthlyExpense(x.ExpenseDate, x.Description,
                categories.Where(c => c.TenantId == x.TenantId && c.Id == x.CategoryId).Select(c => c.Name)
                    .FirstOrDefault() ?? "غير مصنف", x.Amount)).ToArrayAsync(token);

        var patientBalances = await revenues.Where(x => x.PatientId != null)
            .Select(x => new
            {
                x.TenantId,
                x.PatientId,
                Balance = x.Amount - (payments.Where(p => p.TenantId == x.TenantId && p.RevenueId == x.Id)
                    .Sum(p => (decimal?)p.Amount) ?? 0)
            })
            .Where(x => x.Balance > 0)
            .GroupBy(x => new { x.TenantId, x.PatientId })
            .Select(g => new
            {
                Name = patients.Where(p => p.TenantId == g.Key.TenantId && p.Id == g.Key.PatientId)
                    .Select(p => p.FirstName + " " + (p.MiddleName ?? "") + " " + p.LastName).FirstOrDefault(),
                Total = g.Sum(x => x.Balance)
            }).ToArrayAsync(token);

        var doctors = db.DoctorProfiles.IgnoreQueryFilters().AsNoTracking();
        var members = db.ClinicUsers.IgnoreQueryFilters().AsNoTracking();
        var doctorDues = await (
            from cost in costs
            join doctor in doctors on new { cost.TenantId, Id = cost.DoctorProfileId } equals new { doctor.TenantId, doctor.Id }
            join member in members on new { doctor.TenantId, Id = doctor.ClinicUserId } equals new { member.TenantId, member.Id }
            group cost by new { cost.TenantId, cost.DoctorProfileId, member.DisplayName } into g
            select new MonthlyDue("مستحقات طبيب خلال الشهر", g.Key.DisplayName, g.Sum(x => x.Amount), null)
        ).ToArrayAsync(token);

        var supplierDues = await SupplierDuesAsync(branches, currency, to, monthEnd, token);
        var methods = await payments.Where(x => x.PaidAt >= from).GroupBy(x => x.PaymentMethod)
            .Select(g => new MonthlyPaymentMethod(g.Key, g.Sum(x => x.Amount))).ToArrayAsync(token);
        // Only actual cash movements belong here. Revenue and accrued compensation are separate ledger entries.
        var cash = await ledger.Where(x => x.Currency == currency &&
                (x.Type == FinancialTransactionType.Payment || x.Type == FinancialTransactionType.Expense ||
                    x.Type == FinancialTransactionType.Refund))
            .GroupBy(x => new { x.Type, BeforeMonth = x.OccurredAt < from })
            .Select(g => new { g.Key.Type, g.Key.BeforeMonth, Amount = g.Sum(x => x.Amount) }).ToArrayAsync(token);
        var inflow = cash.Where(x => !x.BeforeMonth && x.Type == FinancialTransactionType.Payment).Sum(x => x.Amount);
        var outflow = cash.Where(x => !x.BeforeMonth && x.Type != FinancialTransactionType.Payment).Sum(x => x.Amount);
        var opening = cash.Where(x => x.BeforeMonth).Sum(x => x.Type == FinancialTransactionType.Payment ? x.Amount : -x.Amount);

        var otherCurrencies = await allRevenues.AnyAsync(x => x.Currency != currency, token) ||
            await allPayments.AnyAsync(x => x.Currency != currency, token) ||
            await allExpenses.AnyAsync(x => x.Currency != currency, token) ||
            await allCosts.AnyAsync(x => x.Currency != currency, token) ||
            await ledger.AnyAsync(x => x.Currency != currency, token);

        var expenseTotal = expenseRows.Sum(x => x.Amount);
        // When compensation costs were accrued, the doctor-compensation expense category records settlement.
        // Net profit recognizes the accrual once, plus operating expenses and legacy compensation-only expenses.
        var doctorCost = await costs.SumAsync(x => (decimal?)x.Amount, token) ?? 0;
        var accruedByBranch = await costs.GroupBy(x => x.TenantId)
            .Select(g => new { TenantId = g.Key, Amount = g.Sum(x => x.Amount) }).ToDictionaryAsync(x => x.TenantId, token);
        var paidByBranch = await allExpenses.Where(x => x.Currency == currency && x.ExpenseDate >= from &&
                categories.Any(c => c.TenantId == x.TenantId && c.Id == x.CategoryId && c.Code == "DOCTOR_COMPENSATION"))
            .GroupBy(x => x.TenantId).Select(g => new { TenantId = g.Key, Amount = g.Sum(x => x.Amount) }).ToArrayAsync(token);
        var overlappingSettlements = paidByBranch.Sum(x =>
            Math.Min(x.Amount, accruedByBranch.GetValueOrDefault(x.TenantId)?.Amount ?? 0));

        var totals = new MonthlyTotals(revenueRows.Sum(x => x.Amount), methods.Sum(x => x.Amount),
            expenseTotal, doctorCost, patientBalances.Sum(x => x.Total), supplierDues?.Sum(x => x.Amount),
            inflow, outflow, opening)
        { SettlementOverlap = overlappingSettlements };
        var dues = patientBalances.Select(x => new MonthlyDue("مستحق على مريض", x.Name, x.Total, null))
            .Concat(doctorDues).Concat(supplierDues ?? []).OrderByDescending(x => x.Amount).ToArray();
        return new(totals, revenueRows, expenseRows, dues, methods, otherCurrencies, false);
    }

    private async Task<MonthlyDue[]?> SupplierDuesAsync(Guid[] branches, string currency, DateTimeOffset to,
        DateOnly monthEnd, CancellationToken token)
    {
        var vendors = db.LabVendors.IgnoreQueryFilters().AsNoTracking();
        var cases = db.LabCases.IgnoreQueryFilters().AsNoTracking().Where(x => branches.Contains(x.TenantId));
        var schedules = db.FixedExpenseSchedules.IgnoreQueryFilters().AsNoTracking()
            .Where(x => branches.Contains(x.TenantId) && x.StartsOn <= monthEnd);
        var haveLab = await vendors.AnyAsync(x => branches.Contains(x.TenantId), token);
        var fixedDues = await (
            from due in db.FixedExpensesDue.IgnoreQueryFilters().AsNoTracking()
            join schedule in schedules on new { due.TenantId, Id = due.ScheduleId } equals new { schedule.TenantId, schedule.Id }
            where due.Currency == currency && due.DueDate <= monthEnd &&
                !db.Expenses.IgnoreQueryFilters().Any(e => e.TenantId == due.TenantId && e.Id == due.ExpenseId && e.ExpenseDate < to)
            select new MonthlyDue("التزام ثابت", schedule.Beneficiary, schedule.MonthlyAmount, null, due.DueDate)
        ).ToArrayAsync(token);
        if (!haveLab && !await schedules.AnyAsync(token)) return null;

        var lab = await (
            from item in cases
            join treatment in db.Treatments.IgnoreQueryFilters().AsNoTracking()
                on new { item.TenantId, Id = item.TreatmentId } equals new { treatment.TenantId, Id = (Guid?)treatment.Id }
            join vendor in vendors on new { item.TenantId, Id = item.VendorId } equals new { vendor.TenantId, vendor.Id }
            where item.Status != LabCaseStatus.Cancelled && treatment.Status == TreatmentStatus.Completed &&
                treatment.CompletedAt < to && item.DueAt < to
            let paid = db.LabSettlements.IgnoreQueryFilters().Where(s => s.TenantId == item.TenantId && s.CaseId == item.Id &&
                s.PaidAt < to).Sum(s => (decimal?)s.Amount) ?? 0
            where item.Cost > paid
            select new MonthlyDue("مستحق معمل", vendor.Name, item.Cost - paid, item.DueAt)
        ).ToArrayAsync(token);
        return fixedDues.Concat(lab).ToArray();
    }
}
