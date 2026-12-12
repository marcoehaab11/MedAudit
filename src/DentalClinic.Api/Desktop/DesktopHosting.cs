using System.Net;
using System.Security.Cryptography;
using DentalClinic.Infrastructure.Identity;
using Npgsql;

namespace DentalClinic.Api.Desktop;

internal static class DesktopHosting
{
    internal static int ConfigureDesktop(this WebApplicationBuilder builder)
    {
        var database = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Postgres"));
        if (database.Host != IPAddress.Loopback.ToString())
            throw new InvalidOperationException("Planora Desktop requires a PostgreSQL connection to 127.0.0.1.");

        var port = builder.Configuration.GetValue("Desktop:Port", 27856);
        if (port is < 1024 or > 65535)
            throw new InvalidOperationException("Desktop:Port must be between 1024 and 65535.");

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Configure(new ConfigurationBuilder().Build());
            options.Listen(IPAddress.Loopback, port);
        });
        builder.Configuration["RateLimiting:KeySecret"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        builder.Configuration["DataProtection:KeyPath"] ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Planora", "Desktop", "keys");
        return port;
    }

    internal static void UseDesktopHostRestriction(this WebApplication app, int port)
    {
        var expectedHost = new HostString(IPAddress.Loopback.ToString(), port);
        app.Use((context, next) =>
        {
            if (context.Request.Host == expectedHost)
                return next(context);

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return Task.CompletedTask;
        });
    }

    internal static DesktopLicense LoadDesktopLicense(this IConfiguration configuration)
    {
        var settings = configuration.GetSection("Desktop");
        var installationId = settings.GetValue<Guid>("InstallationId");
        var licensePath = settings["LicensePath"];
        var publicKeyPath = settings["PublicKeyPath"];
        if (installationId == Guid.Empty || string.IsNullOrWhiteSpace(licensePath) || string.IsNullOrWhiteSpace(publicKeyPath))
            throw new InvalidOperationException("Configure the desktop installation ID, license file, and verification key.");

        return DesktopLicense.Load(licensePath, publicKeyPath, installationId)
            ?? throw new InvalidOperationException("The license does not have a valid signature for this installation.");
    }

    internal static void MapDesktopUi(this WebApplication app)
    {
        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!index.Exists)
            throw new InvalidOperationException("The Planora Desktop interface is missing from wwwroot.");

        app.MapFallback((HttpContext context) =>
        {
            var path = context.Request.Path;
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method) ||
                path.StartsWithSegments("/api") || path.StartsWithSegments("/health"))
                return Results.NotFound();

            return Results.File(index.PhysicalPath!, "text/html; charset=utf-8");
        }).AllowAnonymous();
    }
}
