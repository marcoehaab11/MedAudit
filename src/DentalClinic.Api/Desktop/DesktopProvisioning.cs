using System.Data;
using DentalClinic.Application.Tenants;
using DentalClinic.Domain.Identity;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Infrastructure.Persistence;
using DentalClinic.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Desktop;

internal static class DesktopProvisioning
{
    internal static async Task ProvisionAsync(IServiceProvider services, IConfiguration configuration, DesktopLicense license)
    {
        var now = DateTimeOffset.UtcNow;
        if (!license.Allows(license.ClinicId, now))
            throw new InvalidOperationException("An active desktop license is required to set up a clinic.");

        var input = configuration.GetRequiredSection("Desktop:InitialClinic");
        var email = Required(input, "AdminEmail");
        if (!Console.IsInputRedirected)
            throw new InvalidOperationException("Send the first administrator's password through a redirected input stream.");
        var password = Console.In.ReadLine();
        if (password is null || password.Length is < 12 or > 256)
            throw new InvalidOperationException("Supply the first administrator's password through standard input (12–256 characters).");

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Tenants.AnyAsync() || await db.Users.AnyAsync())
            throw new InvalidOperationException("Initial clinic setup requires an empty desktop database.");

        var clinic = Tenant.ForDesktop(license.ClinicId, Required(input, "Name"), Required(input, "Slug"), Required(input, "Phone"),
            email, Required(input, "Address"), Required(input, "City"), Required(input, "Country"),
            Required(input, "TimeZone"), Required(input, "Currency"), now);
        scope.ServiceProvider.GetRequiredService<CurrentTenant>().Set(clinic.Id);
        db.Tenants.Add(clinic);
        foreach (var initializer in scope.ServiceProvider.GetServices<ITenantInitializer>())
            await initializer.InitializeAsync(clinic, CancellationToken.None);
        var settings = db.TenantConfigurations.Local.Single(x => x.TenantId == clinic.Id);
        settings.UpdatePublicBookingSettings(false, settings.PublicBookingHorizonDays, false);
        await db.SaveChangesAsync();

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var account = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true, LockoutEnabled = true };
        if (!(await users.CreateAsync(account, password)).Succeeded)
            throw new InvalidOperationException("Could not create the local administrator. Verify the email and password.");

        var role = await db.TenantRoles.SingleAsync(x => x.TenantId == clinic.Id && x.NormalizedName == AuthConstants.ClinicAdminRoleNormalized);
        db.ClinicUsers.Add(new ClinicUser(account.Id, clinic.Id, Required(input, "AdminName"), null, UserStatus.Active, now));
        db.UserRoleAssignments.Add(new UserRoleAssignment(clinic.Id, account.Id, role.Id, now));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static string Required(IConfigurationSection settings, string name) =>
        settings[name] is { Length: > 0 } value ? value : throw new InvalidOperationException($"Initial clinic setup requires {name}.");
}
