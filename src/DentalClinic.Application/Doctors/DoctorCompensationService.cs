using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Application.Finance;
using DentalClinic.Application.Identity;
using DentalClinic.Domain.Doctors;
using DentalClinic.Domain.Finance;
using DentalClinic.Domain.Platform;

namespace DentalClinic.Application.Doctors;

internal sealed class DoctorCompensationService(IDoctorCompensationStore store, IPermissionService permissions,
    ICurrentTenant currentTenant, ICurrentUser currentUser, ISystemClock clock, IFinanceStore finance) : IDoctorCompensationService
{
    public async Task<IReadOnlyCollection<ApprovedDoctorWorkDay>?> GetApprovedWorkDaysAsync(Guid doctorProfileId, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.DoctorsManageCompensation, token);
        return await store.FindDoctorAsync(doctorProfileId, token) is null
            ? null : await finance.ApprovedWorkDaysAsync(doctorProfileId, token);
    }

    public async Task<bool?> ApproveWorkDayAsync(Guid doctorProfileId, DateOnly workDate, CancellationToken token)
    {
        await permissions.EnsurePermissionAsync(Permissions.DoctorsManageCompensation, token);
        var doctor = await store.FindDoctorAsync(doctorProfileId, token);
        if (doctor is null) return null;
        var now = clock.UtcNow;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(await store.ClinicTimeZoneAsync(token));
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        if (workDate == default || workDate > today)
            throw DoctorValidation.Error(nameof(workDate), "Select a work date on or before today in the branch.");

        await using var transaction = await finance.BeginTransactionAsync(token);
        if (await finance.WorkDayApprovedAsync(doctorProfileId, workDate, token)) return false;
        var rule = await finance.FindCompensationRuleAsync(doctorProfileId, workDate, token);
        if (rule is not { Type: CompensationType.DailyRateAndPercentage, FixedAmount: > 0 })
            throw DoctorValidation.Error(nameof(workDate), "There is no daily rate in effect for this doctor on the selected date.");

        var currency = await finance.CurrencyAsync(token);
        // Local noon keeps the cost on the approved work date across midnight DST transitions.
        var occurredAt = TimeZoneInfo.ConvertTimeToUtc(workDate.ToDateTime(new TimeOnly(12, 0)), zone);
        var approvedBy = currentUser.UserId ?? throw new InvalidOperationException("Authenticated user is required.");
        var cost = new DoctorCompensationCost(doctor.TenantId, doctor.Id, workDate,
            rule.FixedAmount.Value, currency, rule.Id, approvedBy, occurredAt, now);
        finance.AddDoctorCost(cost);
        finance.AddTransaction(new(cost.TenantId, FinancialTransactionType.DoctorCompensation, cost.Amount, cost.Currency,
            cost.OccurredAt, FinancialSourceType.DoctorCompensation, cost.Id, "Approved doctor work day", now));
        Audit(PlatformAuditAction.DoctorCompensationRecorded, cost.Id, nameof(DoctorCompensationCost));
        await finance.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }
    public async Task<IReadOnlyCollection<DoctorCompensationModel>?> GetHistoryAsync(Guid doctorProfileId, CancellationToken cancellationToken)
    {
        await permissions.EnsurePermissionAsync(Permissions.DoctorsManageCompensation, cancellationToken);
        if (await store.FindDoctorAsync(doctorProfileId, cancellationToken) is null) return null;
        return (await store.GetHistoryAsync(doctorProfileId, false, cancellationToken)).Select(Map).ToArray();
    }

    public async Task<Guid?> CreateAsync(CreateDoctorCompensationCommand command, CancellationToken cancellationToken)
    {
        await permissions.EnsurePermissionAsync(Permissions.DoctorsManageCompensation, cancellationToken);
        var doctor = await ActiveDoctorAsync(command.DoctorProfileId, cancellationToken);
        if (doctor is null) return null;
        var item = New(doctor, command.Compensation);
        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        if (await store.HasOverlapAsync(doctor.Id, item.EffectiveFrom, item.EffectiveTo, null, cancellationToken))
            throw DoctorValidation.Error(nameof(command.Compensation.EffectiveFrom), "Compensation periods cannot overlap.");
        store.Add(item); Audit(PlatformAuditAction.DoctorCompensationCreated, item.Id);
        await store.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        return item.Id;
    }

    public async Task<Guid?> UpdateAsync(UpdateDoctorCompensationCommand command, CancellationToken cancellationToken)
    {
        await permissions.EnsurePermissionAsync(Permissions.DoctorsManageCompensation, cancellationToken);
        var doctor = await ActiveDoctorAsync(command.DoctorProfileId, cancellationToken);
        if (doctor is null) return null;
        var successor = New(doctor, command.Compensation);
        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        var history = await store.GetHistoryAsync(doctor.Id, true, cancellationToken);
        if (history.Any(x => x.EffectiveFrom >= successor.EffectiveFrom))
            throw DoctorValidation.Error(nameof(command.Compensation.EffectiveFrom), "A compensation change must begin after existing historical rules.");
        var current = history.SingleOrDefault(x => !x.EffectiveTo.HasValue || x.EffectiveTo >= successor.EffectiveFrom);
        if (current is not null)
        {
            current.Close(successor.EffectiveFrom.AddDays(-1), clock.UtcNow);
            await store.SaveChangesAsync(cancellationToken);
        }
        if (await store.HasOverlapAsync(doctor.Id, successor.EffectiveFrom, successor.EffectiveTo, null, cancellationToken))
            throw DoctorValidation.Error(nameof(command.Compensation.EffectiveFrom), "Compensation periods cannot overlap.");
        store.Add(successor); Audit(PlatformAuditAction.DoctorCompensationUpdated, successor.Id);
        await store.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        return successor.Id;
    }

    private async Task<DoctorProfile?> ActiveDoctorAsync(Guid id, CancellationToken cancellationToken)
    {
        var doctor = await store.FindDoctorAsync(id, cancellationToken);
        if (doctor?.Status == DoctorProfileStatus.Archived)
            throw DoctorValidation.Error(nameof(id), "Archived doctors cannot receive new compensation rules.");
        return doctor;
    }
    private DoctorCompensation New(DoctorProfile doctor, DoctorCompensationInput x) => new(doctor.TenantId, doctor.Id,
        x.CompensationType, x.FixedAmount, x.Percentage, x.EffectiveFrom, x.EffectiveTo, clock.UtcNow, x.CommissionBasis);
    private void Audit(PlatformAuditAction action, Guid id, string entity = nameof(DoctorCompensation)) => store.AddAudit(new PlatformAuditLog(
        currentTenant.RequireTenantId(), currentUser.UserId, action, entity, id, clock.UtcNow, null));
    private static DoctorCompensationModel Map(DoctorCompensation x) => new(x.Id, x.CompensationType,
        x.FixedAmount, x.Percentage, x.EffectiveFrom, x.EffectiveTo, x.CreatedAt, x.UpdatedAt, x.CommissionBasis);
}
