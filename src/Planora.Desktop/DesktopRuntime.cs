using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Planora.Desktop;

internal sealed class DesktopRuntime : IAsyncDisposable
{
    private const int PostgresPort = 27857;
    private readonly string root;
    private readonly string install = AppContext.BaseDirectory;
    private readonly Secrets secrets;
    private Process? api;
    private bool databaseStarted;

    internal DesktopRuntime(string root)
    {
        this.root = root;
        secrets = LoadSecrets();
    }

    internal Uri Address { get; } = new("http://127.0.0.1:27856/");
    internal Guid InstallationId => secrets.InstallationId;
    private string License => Path.Combine(root, "Planora.license");
    private string Data => Path.Combine(root, "database");
    internal bool IsProvisioned => File.Exists(Path.Combine(root, "clinic-ready"));
    private string Api => Path.Combine(install, "api", "DentalClinic.Api.exe");

    internal bool OwnsAddress(string candidate) => Uri.TryCreate(candidate, UriKind.Absolute, out var uri) &&
        uri.Scheme == Address.Scheme && uri.Host == Address.Host && uri.Port == Address.Port;

    internal bool HasActiveLicense => File.Exists(License) && VerifyLicense(License);

    internal void ImportLicense(string source)
    {
        var pending = Path.Combine(root, "license.pending");
        using (var file = File.OpenRead(source))
        {
            if (file.Length is <= 0 or > 2048) throw new InvalidOperationException("The selected license file is invalid.");
            using var output = File.Create(pending);
            file.CopyTo(output);
        }
        try
        {
            if (!VerifyLicense(pending)) throw new InvalidOperationException("The license is not active for this installation.");
            File.Move(pending, License, overwrite: true);
        }
        finally { File.Delete(pending); }
    }

    internal async Task StartAsync(InitialClinic? clinic)
    {
        if (!File.Exists(Path.Combine(Data, "PG_VERSION")))
        {
            var passwordFile = Path.Combine(root, "database-init-password");
            try
            {
                await File.WriteAllTextAsync(passwordFile, secrets.OwnerPassword, Encoding.ASCII);
                await RunAsync(Postgres("initdb", "-D", Data, "-U", "planora_owner", "--auth=scram-sha-256",
                    "--encoding=UTF8", "--locale=C", $"--pwfile={passwordFile}"));
            }
            finally { File.Delete(passwordFile); }
        }

        if (await ExitCodeAsync(Postgres("pg_ctl", "-D", Data, "status")) != 0)
            await RunAsync(Postgres("pg_ctl", "-D", Data, "-l", Path.Combine(root, "postgres.log"), "-w", "-t", "30", "-o",
                $"-h 127.0.0.1 -p {PostgresPort} -c log_min_error_statement=panic", "start"));
        databaseStarted = true;

        if (!IsProvisioned)
        {
            if (clinic is null) throw new InvalidOperationException("The first clinic needs to be configured.");
            await RunAsync(ApiStart(owner: true, "--migrate"));
            var setup = ApiStart(owner: true, "--provision");
            setup.Environment["Desktop__InitialClinic__Slug"] = $"desktop-{InstallationId:N}";
            foreach (var (name, value) in clinic.Values)
                setup.Environment[$"Desktop__InitialClinic__{name}"] = value;
            await RunAsync(setup, clinic.Password);
            await File.WriteAllTextAsync(Path.Combine(root, "clinic-ready"), "1");
        }

        api = Start(ApiStart(owner: false));
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        using var startTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        while (!api.HasExited)
        {
            try
            {
                using var response = await http.GetAsync(new Uri(Address, "health/ready"), startTimeout.Token);
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException) when (!startTimeout.IsCancellationRequested) { }
            await Task.Delay(200, startTimeout.Token);
        }
        throw new InvalidOperationException("The Planora API could not start.");
    }

    public async ValueTask DisposeAsync()
    {
        if (api is not null)
        {
            if (!api.HasExited) api.Kill();
            await api.WaitForExitAsync().ConfigureAwait(false);
            api.Dispose();
        }
        if (databaseStarted)
            await ExitCodeAsync(Postgres("pg_ctl", "-D", Data, "-w", "-t", "15", "-m", "fast", "stop")).ConfigureAwait(false);
    }

    private bool VerifyLicense(string path)
    {
        var check = ApiStart(owner: false, "--check-license");
        check.Environment["Desktop__LicensePath"] = path;
        return ExitCodeAsync(check).GetAwaiter().GetResult() == 0;
    }

    private ProcessStartInfo ApiStart(bool owner, params string[] commands)
    {
        var start = Tool(Api, "--desktop");
        foreach (var command in commands) start.ArgumentList.Add(command);
        var connection = new DbConnectionStringBuilder
        {
            ["Host"] = "127.0.0.1", ["Port"] = PostgresPort, ["Database"] = "postgres",
            ["Username"] = owner ? "planora_owner" : "meddentist_app", ["Password"] = owner ? secrets.OwnerPassword : secrets.ApiPassword
        };
        start.Environment["ConnectionStrings__Postgres"] = connection.ConnectionString;
        if (commands.Contains("--migrate", StringComparer.Ordinal))
        {
            start.Environment["DatabaseSecurity__AppPassword"] = secrets.ApiPassword;
            start.Environment["DatabaseSecurity__WorkerPassword"] = secrets.WorkerPassword;
        }
        start.Environment["Desktop__Port"] = Address.Port.ToString(CultureInfo.InvariantCulture);
        start.Environment["Desktop__InstallationId"] = InstallationId.ToString("D");
        start.Environment["Desktop__LicensePath"] = License;
        start.Environment["Desktop__PublicKeyPath"] = Path.Combine(install, "desktop-public.pem");
        start.Environment["DataProtection__KeyPath"] = Path.Combine(root, "keys");
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        return start;
    }

    private ProcessStartInfo Postgres(string tool, params string[] arguments)
    {
        var start = Tool(Path.Combine(install, "postgres", "bin", tool + ".exe"), arguments);
        // pg_ctl starts a background process which can keep inherited output streams open.
        start.RedirectStandardOutput = false;
        start.RedirectStandardError = false;
        return start;
    }

    private static ProcessStartInfo Tool(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable)!,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    private static Process Start(ProcessStartInfo start)
    {
        var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start an installed Planora component.");
        if (start.RedirectStandardOutput) process.BeginOutputReadLine();
        if (start.RedirectStandardError) process.BeginErrorReadLine();
        return process;
    }

    private static async Task RunAsync(ProcessStartInfo start, string? password = null)
    {
        if (await ExitCodeAsync(start, password).ConfigureAwait(false) != 0)
            throw new InvalidOperationException($"{Path.GetFileName(start.FileName)} did not complete its setup step.");
    }

    private static async Task<int> ExitCodeAsync(ProcessStartInfo start, string? password = null)
    {
        start.RedirectStandardInput = password is not null;
        using var process = Start(start);
        if (password is not null)
        {
            await process.StandardInput.WriteLineAsync(password).ConfigureAwait(false);
            process.StandardInput.Close();
        }
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try { await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw;
        }
        return process.ExitCode;
    }

    private Secrets LoadSecrets()
    {
        var path = Path.Combine(root, "settings.bin");
        if (File.Exists(path))
        {
            var clear = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
            try { return JsonSerializer.Deserialize<Secrets>(clear) ?? throw new InvalidOperationException("Desktop setup settings are invalid."); }
            finally { CryptographicOperations.ZeroMemory(clear); }
        }

        var created = new Secrets(Guid.NewGuid(), RandomSecret(), RandomSecret(), RandomSecret());
        var bytes = JsonSerializer.SerializeToUtf8Bytes(created);
        try
        {
            var pending = path + ".pending";
            File.WriteAllBytes(pending, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));
            File.Move(pending, path);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
        return created;
    }

    private static string RandomSecret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private sealed record Secrets(Guid InstallationId, string OwnerPassword, string ApiPassword, string WorkerPassword);
}
