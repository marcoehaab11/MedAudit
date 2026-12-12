using System.Security.Cryptography;
using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Endpoints;

internal static class DesktopDistributionEndpoints
{
    private const string InstallerName = "Planora-Desktop-Setup-x64.exe";

    internal static void MapDesktopDistributionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/desktop")
            .RequireAuthorization(AuthConstants.TenantMemberPolicy)
            .RequireAuthorization(policy => policy.RequireRole(AuthConstants.ClinicAdminRole));
        group.MapGet("/availability", AvailabilityAsync);
        group.MapGet("/installer", DownloadInstallerAsync);
        group.MapPost("/license", IssueLicenseAsync);
    }

    private static async Task<IResult> AvailabilityAsync(ICurrentTenant tenant, ApplicationDbContext db,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        var clinic = await FindActiveRootClinicAsync(tenant, db, DateTimeOffset.UtcNow, cancellationToken);
        return Results.Ok(new
        {
            installerAvailable = clinic is not null && ConfiguredFile(configuration, "InstallerPath") is not null,
            licenseAvailable = clinic is not null && ConfiguredFile(configuration, "SigningKeyPath") is not null,
            expiresAt = clinic?.SubscriptionExpiresAt
        });
    }

    private static async Task<IResult> DownloadInstallerAsync(ICurrentTenant tenant, ApplicationDbContext db,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        var path = ConfiguredFile(configuration, "InstallerPath");
        if (path is null)
            return Results.NotFound();

        return await FindActiveRootClinicAsync(tenant, db, DateTimeOffset.UtcNow, cancellationToken) is null
            ? Results.Forbid()
            : Results.File(path, "application/octet-stream", InstallerName, enableRangeProcessing: true);
    }

    private static async Task<IResult> IssueLicenseAsync(LicenseRequest request, ICurrentTenant tenant, ApplicationDbContext db,
        IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (request.InstallationId == Guid.Empty)
            return Results.BadRequest(new { message = "Enter a valid desktop installation ID." });

        var keyPath = ConfiguredFile(configuration, "SigningKeyPath");
        if (keyPath is null)
            return Results.NotFound();

        var now = DateTimeOffset.UtcNow;
        var clinic = await FindActiveRootClinicAsync(tenant, db, now, cancellationToken);
        if (clinic is null)
            return Results.Forbid();

        using var key = ECDsa.Create();
        key.ImportFromPem(await File.ReadAllTextAsync(keyPath, cancellationToken));
        var license = new DesktopLicense(clinic.Id, request.InstallationId, now, clinic.SubscriptionExpiresAt);
        return Results.File(license.Sign(key), "application/octet-stream", "Planora.license");
    }

    private static string? ConfiguredFile(IConfiguration configuration, string name)
    {
        var path = configuration[$"DesktopDistribution:{name}"];
        return path is not null && Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
    }

    private static Task<Tenant?> FindActiveRootClinicAsync(ICurrentTenant tenant, ApplicationDbContext db,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var clinicId = tenant.RequireTenantId();
        return db.Tenants.AsNoTracking().SingleOrDefaultAsync(clinic => clinic.Id == clinicId && clinic.ParentClinicId == null &&
            clinic.Status == TenantStatus.Active && clinic.SubscriptionStartsAt <= now && clinic.SubscriptionExpiresAt > now, cancellationToken);
    }

    private sealed record LicenseRequest(Guid InstallationId);
}
