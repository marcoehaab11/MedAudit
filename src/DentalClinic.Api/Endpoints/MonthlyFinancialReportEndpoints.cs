using System.Globalization;
using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Application.Identity;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Endpoints;

internal static class MonthlyFinancialReportEndpoints
{
    public static void MapMonthlyFinancialReports(this RouteGroupBuilder reports)
    {
        var archive = reports.MapGroup("/monthly")
            .RequireAuthorization(Permissions.ReportsFinancial)
            .AddEndpointFilter(new DatabaseAccessFilter("branches"));
        archive.MapGet("", ListAsync);
        archive.MapGet("/{id:guid}/preview", PreviewAsync);
        archive.MapGet("/{id:guid}/pdf", DownloadAsync);
    }

    private static async Task<IResult> ListAsync(ApplicationDbContext db, ICurrentTenant tenant,
        HttpContext http, int? year, int? month, string? branch, int? page, CancellationToken token)
    {
        http.Response.Headers.CacheControl = "private, no-store";
        var pageNumber = page ?? 1;
        if (pageNumber is < 1 or > 1000000 || year is < 1 or > 9999 || month is < 1 or > 12 ||
            (branch is not null && branch != "all" && !Guid.TryParse(branch, out _)))
            return Results.BadRequest();

        var archive = await ArchiveAsync(db, tenant, token);
        var branches = await archive.Select(x => new { x.BranchId, x.BranchName }).Distinct()
            .ToArrayAsync(token);
        var options = branches.GroupBy(x => x.BranchId)
            .Select(g => new { id = g.Key, name = g.Select(x => x.BranchName).Order().FirstOrDefault() })
            .OrderBy(x => x.id.HasValue).ThenBy(x => x.name);
        if (year.HasValue) archive = archive.Where(x => x.Month.Year == year.Value);
        if (month.HasValue) archive = archive.Where(x => x.Month.Month == month.Value);
        if (branch == "all") archive = archive.Where(x => x.BranchId == null);
        else if (Guid.TryParse(branch, out var branchId)) archive = archive.Where(x => x.BranchId == branchId);
        const int pageSize = 24;
        var reports = await archive.OrderByDescending(x => x.Month).ThenBy(x => x.BranchId.HasValue)
            .ThenBy(x => x.BranchName).ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize + 1)
            .Select(x => new { x.Id, x.Month, x.IssuedAt, x.BranchId, x.BranchName }).ToArrayAsync(token);
        return Results.Ok(new { items = reports.Take(pageSize), branches = options, hasMore = reports.Length > pageSize });
    }

    private static async Task<IResult> PreviewAsync(Guid id, ApplicationDbContext db, ICurrentTenant tenant,
        HttpContext http, CancellationToken token)
    {
        http.Response.Headers.CacheControl = "private, no-store";
        http.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src data:";
        var archive = await ArchiveAsync(db, tenant, token);
        var html = await archive.Where(x => x.Id == id).Select(x => x.Html).SingleOrDefaultAsync(token);
        return html is null ? Results.NotFound() : Results.Content(html, "text/html; charset=utf-8");
    }

    private static async Task<IResult> DownloadAsync(Guid id, ApplicationDbContext db, ICurrentTenant tenant,
        HttpContext http, CancellationToken token)
    {
        http.Response.Headers.CacheControl = "private, no-store";
        var archive = await ArchiveAsync(db, tenant, token);
        var file = await archive.Where(x => x.Id == id).Select(x => new { x.Pdf, x.Month }).SingleOrDefaultAsync(token);
        return file is null ? Results.NotFound() : Results.File(file.Pdf, "application/pdf",
            $"planora-monthly-{file.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)}.pdf");
    }

    private static async Task<IQueryable<MonthlyFinancialReport>> ArchiveAsync(ApplicationDbContext db, ICurrentTenant tenant,
        CancellationToken token)
    {
        var id = tenant.RequireTenantId();
        var clinicId = await db.Tenants.Where(x => x.Id == id).Select(x => x.ParentClinicId ?? x.Id).SingleAsync(token);
        // The database policy applies branch permission separately from this clinic filter.
        return db.MonthlyFinancialReports.AsNoTracking().Where(x => x.ClinicId == clinicId);
    }
}
