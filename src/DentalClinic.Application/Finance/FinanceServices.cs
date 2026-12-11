using System.Globalization;
using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Application.Identity;
using DentalClinic.Application.Tenants.Models;
using DentalClinic.Application.Treatments;
using DentalClinic.Domain.Doctors;
using DentalClinic.Domain.Finance;
using DentalClinic.Domain.Platform;
using DentalClinic.Domain.Treatments;

namespace DentalClinic.Application.Finance;

public sealed class DoctorCompensationCalculator : IDoctorCompensationCalculator
{
    public CompensationResult Calculate(FinanceDoctorRule? rule, decimal treatmentAmount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(treatmentAmount);
        if (rule?.Type is not (CompensationType.Percentage or CompensationType.FixedSalaryAndPercentage or CompensationType.DailyRateAndPercentage) || rule.Percentage is null)
            return new(0, null, rule is null ? "No effective compensation rule" : $"{rule.Type}; fixed salary excluded from treatment cost");
        var amount = decimal.Round(treatmentAmount * rule.Percentage.Value / 100m, 2, MidpointRounding.AwayFromZero);
        return new(amount, rule.Percentage, $"Rule={rule.Id:D};Type={rule.Type};Basis={rule.CommissionBasis};Percentage={rule.Percentage.Value.ToString(CultureInfo.InvariantCulture)};EffectiveFrom={rule.EffectiveFrom:yyyy-MM-dd};EffectiveTo={rule.EffectiveTo:yyyy-MM-dd}");
    }
}

internal sealed class FinanceQueries(IFinanceStore store, IPermissionService permissions, ICurrentUser user,
    TreatmentAccess treatmentAccess) : IFinanceQueries
{
    public async Task<DoctorDues?> MyDuesAsync(CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinanceView, token);
        return user.UserId.HasValue ? await store.MyDuesAsync(user.UserId.Value, token) : null;
    }
    public async Task<IReadOnlyCollection<BillingQueueItem>> BillingQueueAsync(CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinanceRevenueView, token);
        return await store.BillingQueueAsync(token);
    }
    public async Task<FinanceSummary> DashboardAsync(FinanceDateFilter filter, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinanceDashboard, token);
        var range = await store.ResolveRangeAsync(filter with { IncludeComparison = true }, token);
        return await store.DashboardAsync(range, token);
    }
    public async Task<RevenuePage> RevenuesAsync(RevenueSearch x, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinanceRevenueView, token);
        Validate(x.Page, x.PageSize, x.From, x.To);
        if (!string.IsNullOrWhiteSpace(x.Search))
        {
            var canReadTreatments = await permissions.HasPermissionAsync(Permissions.TreatmentsView, token);
            x = x with
            {
                SearchTreatmentNotes = canReadTreatments,
                TreatmentNotesDoctorId = canReadTreatments
                    ? await treatmentAccess.VisibleDoctorAsync(Permissions.TreatmentsView, token)
                    : null,
                SearchPaymentNotes = await permissions.HasPermissionAsync(Permissions.FinancePaymentsView, token),
            };
        }
        var range = await store.ResolveRangeAsync(new(FinancePeriod.Custom, x.From, x.To), token);
        return await store.RevenuesAsync(x, range, token);
    }
    public async Task<PagedResult<PaymentItem>> PaymentsAsync(PaymentSearch x, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinancePaymentsView, token); Validate(x.Page, x.PageSize, x.From, x.To); return await store.PaymentsAsync(x, await store.ResolveRangeAsync(new(FinancePeriod.Custom, x.From, x.To), token), token); }
    public async Task<PagedResult<ExpenseItem>> ExpensesAsync(ExpenseSearch x, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceExpensesView, token); Validate(x.Page, x.PageSize, x.From, x.To); return await store.ExpensesAsync(x, await store.ResolveRangeAsync(new(FinancePeriod.Custom, x.From, x.To), token), token); }
    public async Task<PatientBalance?> PatientBalanceAsync(Guid id, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceView, token); return await store.FindPatientAsync(id, token) is null ? null : await store.PatientBalanceAsync(id, token); }
    public async Task<RevenueItem?> RevenueAsync(Guid id, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceRevenueView, token); return await store.RevenueAsync(id, token); }
    private static void Validate(int page, int size, DateOnly? from, DateOnly? to) { if (page < 1 || size is < 1 or > 100 || from > to) throw new ArgumentException("Invalid finance search."); }
}

internal sealed class FinancialCategoryService(IFinanceStore store, IPermissionService permissions, ICurrentTenant tenant,
    ICurrentUser user, ISystemClock clock) : IFinancialCategoryService
{
    public async Task<IReadOnlyCollection<FinancialCategoryItem>> ListAsync(bool inactive, FinancialCategoryType? type, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceCategoriesView, token); return await store.CategoriesAsync(inactive, type, token); }
    public async Task<Guid> CreateAsync(FinancialCategoryInput x, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceCategoriesManage, token); await ValidateAsync(Guid.Empty, x, token); var item = new FinancialCategory(tenant.RequireTenantId(), x.Name, x.Code, x.Type, x.ParentId, clock.UtcNow); store.AddCategory(item); Audit(PlatformAuditAction.FinancialCategoryCreated, item.Id); await store.SaveChangesAsync(token); return item.Id; }
    public async Task<bool> UpdateAsync(Guid id, FinancialCategoryInput x, Guid version, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceCategoriesManage, token); var item = await store.FindCategoryAsync(id, true, token); if (item is null) return false; await ValidateAsync(id, x, token); item.Update(x.Name, x.Code, x.Type, x.ParentId, version, clock.UtcNow); Audit(PlatformAuditAction.FinancialCategoryUpdated, id); await store.SaveChangesAsync(token); return true; }
    public async Task<bool> SetActiveAsync(Guid id, bool active, Guid version, CancellationToken token)
    { await permissions.EnsurePermissionAsync(Permissions.FinanceCategoriesManage, token); var item = await store.FindCategoryAsync(id, true, token); if (item is null) return false; item.SetActive(active, version, clock.UtcNow); Audit(PlatformAuditAction.FinancialCategoryUpdated, id); await store.SaveChangesAsync(token); return true; }
    private async Task ValidateAsync(Guid id, FinancialCategoryInput x, CancellationToken token)
    { if (!Enum.IsDefined(x.Type)) throw new ArgumentException("Invalid category type."); if (await store.CategoryCodeExistsAsync(x.Code.Trim().ToUpperInvariant(), id == Guid.Empty ? null : id, token)) throw new FinanceConflictException("Category code is already in use."); if (x.ParentId.HasValue) { var p = await store.FindCategoryAsync(x.ParentId.Value, false, token); if (p is null || p.Type != x.Type || await store.CategoryCreatesCycleAsync(id, x.ParentId, token)) throw new ArgumentException("Invalid category parent."); } }
    private void Audit(PlatformAuditAction action, Guid id) => store.AddAudit(new(tenant.RequireTenantId(), user.UserId, action, nameof(FinancialCategory), id, clock.UtcNow, null));
}

internal sealed class PaymentService(IFinanceStore store, IDoctorCompensationCalculator calculator, IPermissionService permissions, ICurrentTenant tenant,
    ICurrentUser user, ISystemClock clock) : IPaymentService
{
    public async Task<Guid> CreateAsync(PaymentInput x, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinancePaymentsCreate, token);
        var revenue = x.RevenueId.HasValue
            ? await store.FindRevenueAsync(x.RevenueId.Value, token)
            : x.TreatmentId.HasValue
                ? await store.FindRevenueByTreatmentAsync(x.TreatmentId.Value, token)
                : x.PatientId.HasValue
                    ? await store.FindLatestOutstandingRevenueByPatientAsync(x.PatientId.Value, token)
                    : null;

        if (revenue is not null && !x.RevenueId.HasValue && !x.TreatmentId.HasValue && x.PatientId.HasValue)
        {
            var existingPaid = await store.PaidForRevenueAsync(revenue.Id, token);
            if (revenue.Amount - existingPaid <= 0)
            {
                revenue = null;
            }
        }

        if (revenue is null && x.PatientId.HasValue)
        {
            var patient = await store.FindPatientAsync(x.PatientId.Value, token);
            if (patient is not null)
            {
                var category = await store.FindCategoryByCodeAsync("GENERAL_REVENUE", FinancialCategoryType.Revenue, token)
                    ?? await store.FindCategoryByCodeAsync("TREATMENT_REVENUE", FinancialCategoryType.Revenue, token);
                if (category is null)
                {
                    var firstCat = (await store.CategoriesAsync(false, FinancialCategoryType.Revenue, token)).FirstOrDefault();
                    if (firstCat is not null) category = await store.FindCategoryAsync(firstCat.Id, false, token);
                }
                if (category is not null)
                {
                    var currency = await store.CurrencyAsync(token);
                    var now = clock.UtcNow;
                    var desc = !string.IsNullOrWhiteSpace(x.Notes) ? x.Notes : "General patient payment / سداد كشف أو دفعة مريض";
                    revenue = new Revenue(tenant.RequireTenantId(), category.Id, patient.Id, null, null, null, x.Amount, currency, desc, now, now);
                    store.AddRevenue(revenue);
                    store.AddTransaction(new(revenue.TenantId, FinancialTransactionType.Revenue, revenue.Amount, revenue.Currency, revenue.OccurredAt, FinancialSourceType.Revenue, revenue.Id, revenue.Description, now));
                    store.AddAudit(new(revenue.TenantId, user.UserId, PlatformAuditAction.RevenueCreated, nameof(Revenue), revenue.Id, now, null));
                    await store.SaveChangesAsync(token);
                }
            }
        }

        if (revenue is null) throw new FinanceNotFoundException("A posted revenue, completed treatment, or patient revenue is required.");
        if (x.PatientId.HasValue && revenue.PatientId != x.PatientId || x.TreatmentId.HasValue && revenue.TreatmentId != x.TreatmentId) throw new ArgumentException("Payment references do not match the revenue.");
        var paidDate = x.PaidDate == default ? DateOnly.FromDateTime(clock.UtcNow.DateTime) : x.PaidDate;
        var paidTime = x.PaidTime == default ? TimeOnly.FromDateTime(clock.UtcNow.DateTime) : x.PaidTime;
        var range = await store.ResolveRangeAsync(new(FinancePeriod.Custom, paidDate, paidDate), token);
        var paidAt = ToUtc(paidDate, paidTime, range.TimeZone);
        await using var transaction = await store.BeginTransactionAsync(token); await store.LockRevenueAsync(revenue.Id, token);
        var paid = await store.PaidForRevenueAsync(revenue.Id, token); var amount = x.Amount;
        if (amount <= 0 || amount > revenue.Amount - paid) throw new FinanceConflictException($"Payment exceeds the outstanding revenue amount. (Amount: {amount}, Revenue: {revenue.Amount}, Paid: {paid})");
        var item = new Payment(tenant.RequireTenantId(), revenue.PatientId, revenue.Id, revenue.TreatmentId, amount, revenue.Currency, x.PaymentMethod, x.Reference, x.Notes, paidAt, user.UserId ?? throw new InvalidOperationException("Authenticated user is required."), clock.UtcNow);
        store.AddPayment(item); store.AddTransaction(new(item.TenantId, FinancialTransactionType.Payment, item.Amount, item.Currency, item.PaidAt, FinancialSourceType.Payment, item.Id, "Payment received", item.CreatedAt));
        if (revenue.PaidCommissionRuleId is Guid ruleId && revenue.TreatmentId is Guid treatmentId &&
            revenue.DoctorProfileId is Guid doctorId)
        {
            var rule = await store.CompensationRuleByIdAsync(ruleId, token)
                ?? throw new FinanceConflictException("The recorded doctor commission rule could not be found.");
            var total = calculator.Calculate(rule, paid + item.Amount);
            var previous = calculator.Calculate(rule, paid);
            var amountDue = total.Amount - previous.Amount;
            if (amountDue > 0)
            {
                var cost = new DoctorCompensationCost(item.TenantId, treatmentId, doctorId, amountDue,
                    item.Currency, total.Snapshot, item.PaidAt, item.CreatedAt, item.Id);
                store.AddDoctorCost(cost);
                store.AddTransaction(new(cost.TenantId, FinancialTransactionType.DoctorCompensation, cost.Amount,
                    cost.Currency, cost.OccurredAt, FinancialSourceType.DoctorCompensation, cost.Id,
                    "Payment-based doctor commission", item.CreatedAt));
                store.AddAudit(new(cost.TenantId, user.UserId, PlatformAuditAction.DoctorCompensationRecorded,
                    nameof(DoctorCompensationCost), cost.Id, item.CreatedAt, null));
            }
        }
        store.AddAudit(new(item.TenantId, user.UserId, PlatformAuditAction.PaymentCreated, nameof(Payment), item.Id, clock.UtcNow, null)); await store.SaveChangesAsync(token); await transaction.CommitAsync(token); return item.Id;
    }
    internal static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, string zoneId)
    { var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId); var local = date.ToDateTime(time, DateTimeKind.Unspecified); if (zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local)) throw new ArgumentException("The selected local time is invalid or ambiguous in the clinic timezone."); return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero); }
}

internal sealed class ExpenseService(IFinanceStore store, IPermissionService permissions, ICurrentTenant tenant,
    ICurrentUser user, ISystemClock clock) : IExpenseService
{
    public async Task<Guid> CreateAsync(ExpenseInput x, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.FinanceExpensesCreate, token);
        var range = await store.ResolveRangeAsync(new(FinancePeriod.Custom, x.ExpenseDate, x.ExpenseDate), token);
        await using var transaction = x.FixedDueId.HasValue ? await store.BeginTransactionAsync(token) : null;
        FixedExpenseDue? due = null;
        var currency = string.IsNullOrWhiteSpace(x.Currency) ? range.Currency : x.Currency;
        if (x.FixedDueId is { } dueId)
        {
            due = await store.LockFixedExpenseDueAsync(dueId, token)
                ?? throw new FinanceNotFoundException("The outstanding expense was not found.");
            if (due.ExpenseId.HasValue) throw new FinanceConflictException("This expense has already been paid.");
            var schedule = await store.FixedExpenseScheduleAsync(due.ScheduleId, token);
            x = x with
            {
                CategoryId = schedule.CategoryId,
                Amount = schedule.MonthlyAmount,
                Description = schedule.Name,
                VendorName = schedule.Beneficiary
            };
            currency = due.Currency;
        }
        else
        {
            var category = await store.FindCategoryAsync(x.CategoryId, false, token);
            if (category is null || !category.IsActive || category.Type != FinancialCategoryType.Expense)
                throw new ArgumentException("An active expense category is required.");
            if (!string.Equals(currency, range.Currency, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Expense currency must match the clinic currency.");
        }

        var occurred = PaymentService.ToUtc(x.ExpenseDate, x.ExpenseTime, range.TimeZone);
        var now = clock.UtcNow;
        var item = new Expense(tenant.RequireTenantId(), x.CategoryId, x.Amount, currency, x.Description,
            x.VendorName, x.Reference, occurred, user.UserId ?? throw new InvalidOperationException("Authenticated user is required."), x.Notes, now);
        store.AddExpense(item);
        due?.Settle(item.Id);
        store.AddTransaction(new(item.TenantId, FinancialTransactionType.Expense, item.Amount, item.Currency,
            item.ExpenseDate, FinancialSourceType.Expense, item.Id, item.Description, now));
        store.AddAudit(new(item.TenantId, user.UserId, PlatformAuditAction.ExpenseCreated, nameof(Expense), item.Id, now, null));
        await store.SaveChangesAsync(token);
        if (transaction is not null) await transaction.CommitAsync(token);
        return item.Id;
    }
}

internal sealed class TreatmentRevenueCreator(IFinanceStore store, IDoctorCompensationCalculator calculator,
    ICurrentTenant tenant, ICurrentUser user, ISystemClock clock) : ITreatmentRevenueCreator
{
    public async Task EnsureForCompletedTreatmentAsync(Guid treatmentId, CancellationToken token)
    {
        if (await store.FindRevenueByTreatmentAsync(treatmentId, token) is not null) return;
        var treatment = await store.FindTreatmentAsync(treatmentId, token) ?? throw new FinanceNotFoundException("Treatment was not found.");
        if (treatment.Status != TreatmentStatus.Completed) return;
        if (treatment.IsClinicalFlowContainer || !treatment.PriceConfirmed || treatment.Amount <= 0) return;
        if (treatment.TreatmentPlanId.HasValue && await store.FindRevenueByPlanAsync(treatment.TreatmentPlanId.Value, token) is { TreatmentId: null })
            throw new FinanceConflictException("هذه الخطة لها فاتورة مجمعة قديمة. راجع الحسابات قبل إضافة تكلفة إجراء مستقل لتجنب التحصيل مرتين.");
        var category = await store.FindCategoryByCodeAsync("TREATMENT_REVENUE", FinancialCategoryType.Revenue, token)
            ?? await store.FindCategoryByCodeAsync("GENERAL_REVENUE", FinancialCategoryType.Revenue, token);
        if (category is null)
        {
            var firstCat = (await store.CategoriesAsync(false, FinancialCategoryType.Revenue, token)).FirstOrDefault();
            if (firstCat is not null) category = await store.FindCategoryAsync(firstCat.Id, false, token);
        }
        if (category is null) throw new FinanceConflictException("Treatment revenue category is not initialized.");
        var currency = await store.CurrencyAsync(token); var now = clock.UtcNow;
        var occurredAt = treatment.CompletedAt ?? treatment.CreatedAt;
        var range = await store.ResolveRangeAsync(new(FinancePeriod.Custom, DateOnly.FromDateTime(occurredAt.UtcDateTime), DateOnly.FromDateTime(occurredAt.UtcDateTime)), token);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(occurredAt, TimeZoneInfo.FindSystemTimeZoneById(range.TimeZone)).DateTime);
        var rule = await store.FindCompensationRuleAsync(treatment.DoctorProfileId, date, token);
        var paymentBasis = rule?.CommissionBasis == CommissionBasis.AmountPaid;
        var revenue = new Revenue(tenant.RequireTenantId(), category.Id, treatment.PatientId, treatment.Id,
            treatment.TreatmentPlanId, treatment.DoctorProfileId, treatment.Amount, currency, treatment.Name,
            occurredAt, now, paymentBasis ? rule!.Id : null);
        store.AddRevenue(revenue);
        store.AddTransaction(new(revenue.TenantId, FinancialTransactionType.Revenue, revenue.Amount, revenue.Currency,
            revenue.OccurredAt, FinancialSourceType.Revenue, revenue.Id, revenue.Description, now));
        store.AddAudit(new(revenue.TenantId, user.UserId, PlatformAuditAction.RevenueCreated, nameof(Revenue), revenue.Id, now, null));
        if (paymentBasis) return;
        var result = calculator.Calculate(rule, treatment.Amount);
        store.AddAudit(new(revenue.TenantId, user.UserId, PlatformAuditAction.DoctorCompensationCalculated, nameof(DoctorCompensationCost), treatment.Id, now, null));
        if (result.Amount > 0) { var cost = new DoctorCompensationCost(revenue.TenantId, treatment.Id, treatment.DoctorProfileId, result.Amount, currency, result.Snapshot, occurredAt, now); store.AddDoctorCost(cost); store.AddTransaction(new(cost.TenantId, FinancialTransactionType.DoctorCompensation, cost.Amount, cost.Currency, cost.OccurredAt, FinancialSourceType.DoctorCompensation, cost.Id, "Treatment percentage compensation", now)); store.AddAudit(new(cost.TenantId, user.UserId, PlatformAuditAction.DoctorCompensationRecorded, nameof(DoctorCompensationCost), cost.Id, now, null)); }
    }

    // A plan is an estimate. Its individual completed treatments create invoice lines.
    // Keep existing invoices unchanged; editing a plan must never rewrite historical charges.
    public Task EnsureForTreatmentPlanAsync(Guid planId, CancellationToken token) => Task.CompletedTask;
}
