using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using DentalClinic.Domain.Appointments;
using DentalClinic.Domain.Doctors;
using DentalClinic.Domain.Patients;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Infrastructure;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Infrastructure.Persistence;
using DentalClinic.Infrastructure.Tenancy;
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
            var clinicId = Guid.NewGuid();
            var installationId = Guid.NewGuid();
            using (var authority = ECDsa.Create(ECCurve.NamedCurves.nistP256))
            {
                var license = new DesktopLicense(clinicId, installationId, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
                await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "Planora.license"), license.Sign(authority));
                await File.WriteAllTextAsync(Path.Combine(directory.FullName, "desktop-public.pem"), authority.ExportSubjectPublicKeyInfoPem());
            }
            var appointmentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
            var (foreignPatientId, doctorId) = await ProvisionFixtureAsync(owner.ConnectionString, directory.FullName,
                appPassword, loginPassword, installationId, clinicId, appointmentDate);
            var runtime = new NpgsqlConnectionStringBuilder(owner.ConnectionString)
            { Username = "meddentist_app", Password = appPassword };
            var port = GetUnusedPort();
            using var browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(5) };
            browser.DefaultRequestHeaders.Add("X-App-Request", "1");

            Uri patientPath;
            Uri appointmentPath;
            using (var process = StartDesktop(directory.FullName, runtime.ConnectionString, port, installationId))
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
                    using var appointment = await browser.PostAsJsonAsync("/api/appointments", new
                    {
                        patientId = Guid.Parse(patientPath.OriginalString.Split('/')[^1]),
                        doctorProfileId = doctorId,
                        type = (int)AppointmentType.Consultation,
                        time = new { date = appointmentDate, startTime = "10:00:00", durationMinutes = 30 }
                    });
                    Assert.Equal(HttpStatusCode.Created, appointment.StatusCode);
                    appointmentPath = Assert.IsType<Uri>(appointment.Headers.Location, exactMatch: false);
                }
                finally { await StopAsync(process); }

            using (var process = StartDesktop(directory.FullName, runtime.ConnectionString, port, installationId))
                try
                {
                    await WaitUntilReadyAsync(browser, process);
                    Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(patientPath)).StatusCode);
                    await LoginAsync(browser, loginPassword);
                    Assert.Contains("Synthetic", await browser.GetStringAsync(patientPath));
                    Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(appointmentPath)).StatusCode);
                }
                finally { await StopAsync(process); }
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task<(Guid ForeignPatientId, Guid DoctorId)> ProvisionFixtureAsync(string owner, string directory,
        string appPassword, string loginPassword, Guid installationId, Guid clinicId, DateOnly appointmentDate)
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
        using (var provisioning = StartDesktop(directory, owner, GetUnusedPort(), installationId, provision: true))
            try
            {
                await provisioning.StandardInput.WriteLineAsync(loginPassword);
                provisioning.StandardInput.Close();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                await provisioning.WaitForExitAsync(timeout.Token);
                Assert.Equal(0, provisioning.ExitCode);
            }
            finally { await StopAsync(provisioning); }

        var now = DateTimeOffset.UtcNow.AddMinutes(-1);
        scope.ServiceProvider.GetRequiredService<CurrentTenant>().Set(clinicId);
        var memberId = await db.ClinicUsers.Where(user => user.TenantId == clinicId).Select(user => user.Id).SingleAsync();
        var doctor = new DoctorProfile(clinicId, memberId, "Dentistry", null, null, 30, now);
        db.DoctorProfiles.Add(doctor);
        db.DoctorSchedules.Add(new DoctorSchedule(clinicId, doctor.Id, appointmentDate.DayOfWeek,
            new TimeOnly(9, 0), new TimeOnly(12, 0), 30, [], now));
        await db.SaveChangesAsync();
        var foreign = new Tenant("Separate Test", "separate-test", "01000000000", "separate@example.invalid",
            "Street", "Cairo", "Egypt", "UTC", "EGP", now, subscriptionMonths: 12);
        scope.ServiceProvider.GetRequiredService<CurrentTenant>().Set(foreign.Id);
        db.Tenants.Add(foreign);
        var patient = new Patient(foreign.Id, "P-000001", "Separate", null, "Patient", PatientGender.Female,
            new DateOnly(1990, 1, 1), "01000000001", null, null, null, null, null, null, null, null, null, null, null, null, now);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();
        return (patient.Id, doctor.Id);
    }

    private static Process StartDesktop(string directory, string runtimeConnection, int port, Guid installationId, bool provision = false)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = provision
        };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.ArgumentList.Add("--desktop");
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__Postgres"] = runtimeConnection;
        start.Environment.Remove("ConnectionStrings__Redis");
        start.Environment["Desktop__Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        start.Environment["Desktop__InstallationId"] = installationId.ToString("D");
        start.Environment["Desktop__LicensePath"] = Path.Combine(directory, "Planora.license");
        start.Environment["Desktop__PublicKeyPath"] = Path.Combine(directory, "desktop-public.pem");
        start.Environment["DataProtection__KeyPath"] = Path.Combine(directory, "keys");
        if (provision)
        {
            start.ArgumentList.Add("--provision");
            var clinic = new Dictionary<string, string>
            {
                ["Name"] = "Desktop Test",
                ["Slug"] = "desktop-test",
                ["Phone"] = "01000000000",
                ["Address"] = "Street",
                ["City"] = "Cairo",
                ["Country"] = "Egypt",
                ["TimeZone"] = "UTC",
                ["Currency"] = "EGP",
                ["AdminEmail"] = "member@example.invalid",
                ["AdminName"] = "Synthetic Staff"
            };
            foreach (var (name, value) in clinic)
                start.Environment[$"Desktop__InitialClinic__{name}"] = value;
        }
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
