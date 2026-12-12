using DentalClinic.Infrastructure.Security;
using System.Globalization;
using DentalClinic.Api.Desktop;
using DentalClinic.Api.Endpoints;
using DentalClinic.Api.Extensions;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Api.Middleware;
using DentalClinic.Application;
using DentalClinic.Application.Identity;
using DentalClinic.Infrastructure;
using DentalClinic.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

var migrateDatabase = args.Contains("--migrate", StringComparer.Ordinal);
var desktop = args.Contains("--desktop", StringComparer.Ordinal);
var provisionDesktop = args.Contains("--provision", StringComparer.Ordinal);
var checkDesktopLicense = args.Contains("--check-license", StringComparer.Ordinal);
if (provisionDesktop && (!desktop || migrateDatabase))
    throw new ArgumentException("Run desktop provisioning separately after desktop migration.");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg is not ("--migrate" or "--desktop" or "--provision" or "--check-license")).ToArray());
if (checkDesktopLicense)
{
    var checkedLicense = builder.Configuration.LoadDesktopLicense();
    Environment.ExitCode = checkedLicense.Allows(checkedLicense.ClinicId, DateTimeOffset.UtcNow) ? 0 : 1;
    return;
}
var desktopPort = desktop ? builder.ConfigureDesktop() : 0;
var desktopLicense = desktop && !migrateDatabase ? builder.Configuration.LoadDesktopLicense() : null;
if (desktopLicense is not null)
    builder.Services.AddSingleton<IClinicEntitlement>(desktopLicense);

builder.Host.UseSerilog((context, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "DentalClinic.Api")
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture));

if (!desktop)
    builder.Services.AddHostedService<DentalClinic.Infrastructure.Services.PlatformMailQueueHost>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, useLocalSessions: desktop);
builder.Services.AddApiAuthentication(builder.Configuration);
builder.Services.AddApiAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddRequestProtection(builder.Configuration, useLocalQuotas: desktop);

var app = builder.Build();

if (desktop)
    app.UseDesktopHostRestriction(desktopPort);
else
    app.UseForwardedHeaders();

if (migrateDatabase)
{
    await DentalClinic.Infrastructure.Persistence.DatabaseSecurityBootstrap.MigrateAsync(app.Services, builder.Configuration, seedPlatformAdministrator: !desktop);
    return;
}
if (provisionDesktop)
{
    await DesktopProvisioning.ProvisionAsync(app.Services, builder.Configuration, desktopLicense!);
    return;
}
await DentalClinic.Infrastructure.Persistence.DatabaseSecurityBootstrap.VerifyRuntimeAsync(app.Services);

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:;");
    context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    await next();
});

app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api/public/bookings/manage"),
    branch => branch.UseSerilogRequestLogging());
if (desktop)
    app.UseStaticFiles();
else if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRouting();
app.UseMiddleware<SessionSecurityMiddleware>();
app.UseAuthentication();
app.UseMiddleware<RequestLimitMiddleware>(false);
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = HealthResponseWriter.WriteAsync
}).AllowAnonymous();

app.MapIdentityEndpoints(enableEmailInvitations: !desktop);
if (!desktop)
{
    app.MapOnboardingEndpoints();
    app.MapPublicBookingEndpoints();
    app.MapOnlineBookingManagementEndpoints();
    app.MapDesktopDistributionEndpoints();
}
app.MapPatientEndpoints();
app.MapDoctorEndpoints();
app.MapAppointmentEndpoints();
app.MapDentalEndpoints();
app.MapImplantEndpoints();
app.MapClinicalWorkflowEndpoints();
app.MapTreatmentEndpoints();
app.MapPrescriptionEndpoints();
app.MapCrmEndpoints();
app.MapFinanceEndpoints();
app.MapClinicBusinessEndpoints();
app.MapBackupEndpoints();
app.MapReportEndpoints();
app.MapNotificationEndpoints();
app.MapInventoryEndpoints();
app.MapPharmacyEndpoints();
app.MapSettingsEndpoints();
app.MapBranchEndpoints();
if (desktop)
    app.MapDesktopUi();

app.Run();

public partial class Program;
