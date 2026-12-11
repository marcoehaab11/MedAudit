using System.Data;
using System.Diagnostics;
using System.Text.Json;
using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DentalClinic.Infrastructure.Services;

public sealed partial class MonthlyFinancialReportIssuer(ApplicationDbContext db, ISystemClock clock,
    ExpenseObligationsService obligations, IConfiguration configuration, ILogger<MonthlyFinancialReportIssuer> logger)
{
    public async Task IssueDueAsync(CancellationToken token)
    {
        using var access = db.Access.MonthlyReportIssuance();
        var clinics = await db.Tenants.AsNoTracking().Where(x => x.ParentClinicId == null && x.Status == TenantStatus.Active)
            .ToArrayAsync(token);
        foreach (var clinic in clinics)
        {
            try
            {
                // Catch up missed issues in order so the next report can use the previous frozen totals.
                while (await IssueNextAsync(clinic, token)) { }
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                LogIssueFailure(logger, clinic.Id, error);
            }
        }
    }

    private async Task<bool> IssueNextAsync(Tenant clinic, CancellationToken token)
    {
        var now = clock.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var lockKey = $"monthly-financial:{clinic.Id:D}";
        var acquired = await db.Database.SqlQuery<bool>(
            $"SELECT pg_try_advisory_xact_lock(hashtextextended({lockKey}, 0)) AS \"Value\"").SingleAsync(token);
        if (!acquired) return false;

        var branches = await db.Tenants.AsNoTracking()
            .Where(x => (x.Id == clinic.Id || x.ParentClinicId == clinic.Id) && x.Status == TenantStatus.Active)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                Currency = db.TenantConfigurations.IgnoreQueryFilters().Where(c => c.TenantId == x.Id)
                    .Select(c => c.Currency).FirstOrDefault() ?? x.Currency,
                Zone = db.TenantConfigurations.IgnoreQueryFilters().Where(c => c.TenantId == x.Id)
                    .Select(c => c.TimeZone).FirstOrDefault() ?? x.TimeZone,
            }).ToArrayAsync(token);
        var main = branches.SingleOrDefault(x => x.Id == clinic.Id);
        if (main is null) return false;

        var zone = TimeZoneInfo.FindSystemTimeZoneById(main.Zone);
        var today = TimeZoneInfo.ConvertTime(now, zone);
        var latest = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var last = await db.MonthlyFinancialReports.AsNoTracking().Where(x => x.ClinicId == clinic.Id)
            .MaxAsync(x => (DateOnly?)x.Month, token);
        var month = last?.AddMonths(1) ?? latest;
        if (month > latest) return false;

        DateTimeOffset Boundary(DateOnly day)
        {
            var local = day.ToDateTime(TimeOnly.MinValue);
            while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }
        var from = Boundary(month);
        var to = Boundary(month.AddMonths(1));
        if (clinic.CreatedAt >= to) return false;
        var logoPath = Path.Combine(AppContext.BaseDirectory, "planora-logo.jpg");
        var logo = "data:image/jpeg;base64," + Convert.ToBase64String(await File.ReadAllBytesAsync(logoPath, token));
        var reader = new MonthlyFinancialDataReader(db);

        async Task IssueAsync(Guid? branchId, string? branchName, Guid[] included, string[] names, string currency,
            bool mixedCurrencies)
        {
            var data = await reader.ReadAsync(included, currency, from, to, month.AddMonths(1).AddDays(-1),
                mixedCurrencies, token);
            var priorMonth = month.AddMonths(-1);
            var prior = await db.MonthlyFinancialReports.AsNoTracking()
                .Where(x => x.ClinicId == clinic.Id && x.BranchId == branchId && x.Month == priorMonth)
                .Select(x => new { x.IncludedBranches, x.Currency, x.TotalsJson }).SingleOrDefaultAsync(token);
            var comparable = prior is not null && prior.Currency == currency && prior.IncludedBranches.SequenceEqual(included);
            var previous = comparable ? JsonSerializer.Deserialize<MonthlyTotals>(prior!.TotalsJson) : null;
            var html = MonthlyFinancialDocument.Render(main.Name, branchName, names, month, now, zone, currency, data,
                previous, logo);
            var pdf = await PrintPdfAsync(html, token);
            db.MonthlyFinancialReports.Add(new()
            {
                ClinicId = clinic.Id,
                TenantId = branchId ?? clinic.Id,
                BranchId = branchId,
                BranchName = branchName,
                IncludedBranches = included,
                Month = month,
                IssuedAt = now,
                Currency = currency,
                TotalsJson = JsonSerializer.Serialize(data.Totals),
                Html = html,
                Pdf = pdf
            });
        }

        try
        {
            foreach (var branch in branches)
                await obligations.GenerateMonthlyAsync(branch.Id, token);

            if (branches.Length > 1)
                await IssueAsync(null, null, branches.Select(x => x.Id).ToArray(), branches.Select(x => x.Name).ToArray(),
                    main.Currency, branches.Any(x => x.Currency != main.Currency));
            foreach (var branch in branches)
                await IssueAsync(branch.Id, branch.Name, [branch.Id], [branch.Name], branch.Currency, false);
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
        return true;
    }

    private async Task<byte[]> PrintPdfAsync(string html, CancellationToken token)
    {
        var executable = configuration["MonthlyReports:ChromiumPath"] ??
            (OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Google", "Chrome", "Application", "chrome.exe") : "chromium");
        var workspace = Directory.CreateTempSubdirectory("planora-report-");
        try
        {
            var source = Path.Combine(workspace.FullName, "report.html");
            var pdf = Path.Combine(workspace.FullName, "report.pdf");
            await File.WriteAllTextAsync(source, html, token);
            var settings = new ProcessStartInfo(executable)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            foreach (var argument in new[]
            {
                "--headless", "--disable-gpu", "--disable-dev-shm-usage", "--disable-background-networking",
                "--disable-extensions", "--disable-default-apps", "--no-first-run", "--no-default-browser-check",
                "--no-pdf-header-footer", "--no-proxy-server", "--host-resolver-rules=MAP * ~NOTFOUND",
                $"--user-data-dir={Path.Combine(workspace.FullName, "profile")}", $"--print-to-pdf={pdf}",
                new Uri(source).AbsoluteUri
            }) settings.ArgumentList.Add(argument);
            if (configuration.GetValue<bool>("MonthlyReports:DisableChromiumSandbox"))
                settings.ArgumentList.Insert(0, "--no-sandbox");

            using var process = Process.Start(settings) ?? throw new InvalidOperationException("Could not launch Chromium.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromMinutes(2));
            var errorOutput = process.StandardError.ReadToEndAsync(CancellationToken.None);
            var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            try { await process.WaitForExitAsync(timeout.Token); }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync(CancellationToken.None);
                }
                await Task.WhenAll(errorOutput, output);
            }

            if (process.ExitCode != 0 || !File.Exists(pdf))
                throw new InvalidOperationException($"Chromium did not produce a monthly report PDF (exit {process.ExitCode}).");
            var bytes = await File.ReadAllBytesAsync(pdf, token);
            if (!bytes.AsSpan().StartsWith("%PDF-"u8)) throw new InvalidOperationException("Invalid monthly report PDF.");
            return bytes;
        }
        finally
        {
            try { workspace.Delete(recursive: true); }
            catch (IOException error) { LogCleanupFailure(logger, error); }
            catch (UnauthorizedAccessException error) { LogCleanupFailure(logger, error); }
        }
    }
    [LoggerMessage(EventId = 3400, Level = LogLevel.Error, Message = "Monthly financial report issuance failed for clinic {ClinicId}")]
    private static partial void LogIssueFailure(ILogger logger, Guid clinicId, Exception error);

    [LoggerMessage(EventId = 3401, Level = LogLevel.Warning, Message = "Could not clean up the report workspace")]
    private static partial void LogCleanupFailure(ILogger logger, Exception error);
}
