using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using DentalClinic.Application.Identity;
using DentalClinic.Domain.Identity;
using DentalClinic.Domain.Patients;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Infrastructure;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace DentalClinic.IntegrationTests;

public sealed class DesktopRuntimeTests
{
    [Fact]
    public async Task DesktopServesUiAndKeepsPatientDataAcrossRestartsWithoutRedis()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await postgres.StartAsync();
        var owner = new NpgsqlConnectionStringBuilder(postgres.GetConnectionString()) { Host = "127.0.0.1" };
        var directory = Directory.CreateTempSubdirectory("planora-desktop-test-");
        var webRoot = directory.CreateSubdirectory("wwwroot");
        await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<title>Planora Desktop</title>");
        var appPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var loginPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        try
        {
            var foreignPatientId = await ProvisionFixtureAsync(owner.ConnectionString, directory.FullName, appPassword, loginPassword);
            var runtime = new NpgsqlConnectionStringBuilder(owner.ConnectionString)
            { Username = "meddentist_app", Password = appPassword };
            var port = GetUnusedPort();
            using var browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(5) };
            browser.DefaultRequestHeaders.Add("X-App-Request", "1");

            Uri patientPath;
            using (var process = StartDesktop(directory.FullName, runtime.ConnectionString, port))
            try
            {
                await WaitUntilReadyAsync(browser, process);
                Assert.Contains("Planora Desktop", await browser.GetStringAsync("/patients"));
                Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("/api/public/clinics/customers")).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/patients")).StatusCode);
                using var invalidHost = new HttpRequestMessage(HttpMethod.Get, "/");
                invalidHost.Headers.Host = $"other.example.invalid:{port}";
                Assert.Equal(HttpStatusCode.BadRequest, (await browser.SendAsync(invalidHost)).StatusCode);

                await LoginAsync(browser, loginPassword);
                Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/api/patients/{foreignPatientId}")).StatusCode);
                using var created = await browser.PostAsJsonAsync("/api/patients", new
                {
                    firstName = "Synthetic",
                    lastName = "Desktop",
                    gender = (int)PatientGender.Female,
                    dateOfBirth = "1990-01-01",
                    phone = "01000000000"
                });
                Assert.Equal(HttpStatusCode.Created, created.StatusCode);
                patientPath = Assert.IsType<Uri>(created.Headers.Location, exactMatch: false);
            }
            finally { await StopAsync(process); }

            using (var process = StartDesktop(directory.FullName, runtime.ConnectionString, port))
            try
            {
                await WaitUntilReadyAsync(browser, process);
                Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(patientPath)).StatusCode);
                await LoginAsync(browser, loginPassword);
                Assert.Contains("Synthetic", await browser.GetStringAsync(patientPath));
            }
            finally { await StopAsync(process); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task<Guid> ProvisionFixtureAsync(string owner, string directory, string appPassword, string loginPassword)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Postgres"] = owner,
            ["DataProtection:KeyPath"] = Path.Combine(directory, "keys"),
            ["DatabaseSecurity:AppPassword"] = appPassword,
            ["DatabaseSecurity:WorkerPassword"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
        }).Build();
        await using var provider = new ServiceCollection().AddLogging().AddInfrastructure(configuration, useLocalSessions: true).BuildServiceProvider();
        await DatabaseSecurityBootstrap.MigrateAsync(provider, configuration, seedPlatformAdministrator: false);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Users.AnyAsync(user => user.IsPlatformAdmin));
        var now = DateTimeOffset.UtcNow.AddMinutes(-1);
        var clinic = Clinic("desktop-test", now);
        var foreign = Clinic("separate-test", now);
        db.Tenants.AddRange(clinic, foreign);
        await db.SaveChangesAsync();

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        const string email = "member@example.invalid";
        var account = new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true };
        Assert.True((await users.CreateAsync(account, loginPassword)).Succeeded);
        var role = new TenantRole(clinic.Id, "Receptionist", "Synthetic test role", true, now);
        db.ClinicUsers.Add(new ClinicUser(account.Id, clinic.Id, "Synthetic Staff", null, UserStatus.Active, now));
        db.TenantRoles.Add(role);
        db.UserRoleAssignments.Add(new UserRoleAssignment(clinic.Id, account.Id, role.Id, now));
        db.RolePermissions.AddRange(new RolePermissionGrant(clinic.Id, role.Id, Permissions.PatientsView),
            new RolePermissionGrant(clinic.Id, role.Id, Permissions.PatientsCreate));
        var patient = new Patient(foreign.Id, "P00001", "Separate", null, "Patient", PatientGender.Female,
            new DateOnly(1990, 1, 1), "01000000001", null, null, null, null, null, null, null, null, null, null, null, null, now);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        return patient.Id;
    }

    private static Tenant Clinic(string slug, DateTimeOffset now) =>
        new(slug, slug, "01000000000", "clinic@example.invalid", "Street", "Cairo", "Egypt", "UTC", "EGP", now, subscriptionMonths: 12);

    private static Process StartDesktop(string directory, string runtimeConnection, int port)
    {
        var start = new ProcessStartInfo("dotnet")
        { WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.ArgumentList.Add("--desktop");
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__Postgres"] = runtimeConnection;
        start.Environment.Remove("ConnectionStrings__Redis");
        start.Environment["Desktop__Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        start.Environment["DataProtection__KeyPath"] = Path.Combine(directory, "keys");
        var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the Desktop API process.");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static async Task LoginAsync(HttpClient browser, string password)
    {
        using var response = await browser.PostAsJsonAsync("/api/auth/login", new { email = "member@example.invalid", password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task WaitUntilReadyAsync(HttpClient browser, Process process)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        while (!process.HasExited)
        {
            try
            {
                using var response = await browser.GetAsync("/health/ready", timeout.Token);
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException) when (!timeout.IsCancellationRequested) { }
            await Task.Delay(200, timeout.Token);
        }
        throw new InvalidOperationException($"Desktop stopped before becoming ready (exit code {process.ExitCode}).");
    }

    private static async Task StopAsync(Process process)
    {
        if (!process.HasExited)
            process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync();
    }

    private static int GetUnusedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
