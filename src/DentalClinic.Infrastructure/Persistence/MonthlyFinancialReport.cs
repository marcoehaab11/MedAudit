namespace DentalClinic.Infrastructure.Persistence;

public sealed class MonthlyFinancialReport
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid ClinicId { get; init; }
    public Guid? BranchId { get; init; }
    public string? BranchName { get; init; }
    public Guid[] IncludedBranches { get; init; } = [];
    public DateOnly Month { get; init; }
    public DateTimeOffset IssuedAt { get; init; }
    public string Currency { get; init; } = "";
    public string TotalsJson { get; init; } = "";
    public string Html { get; init; } = "";
    public byte[] Pdf { get; init; } = [];
}
