param(
    [Parameter(Mandatory)][string]$Installed,
    [Parameter(Mandatory)][string]$Scratch,
    [Parameter(Mandatory)][string]$License,
    [Parameter(Mandatory)][guid]$InstallationId
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$pg = Join-Path $Installed 'postgres/bin'
$app = Join-Path $Installed 'api/DentalClinic.Api.exe'
$data = Join-Path $Scratch 'pgdata'
$base = 'http://127.0.0.1:28756'
$ownerPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$appPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$workerPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$adminPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))

function Launch-Api([hashtable]$Additional, [string[]]$Arguments, [bool]$PasswordInput = $false) {
    $start = [Diagnostics.ProcessStartInfo]::new($app)
    $start.WorkingDirectory = Split-Path -LiteralPath $app
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = $PasswordInput
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.ArgumentList.Add('--desktop')
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $start.Environment['ASPNETCORE_ENVIRONMENT'] = 'Production'
    $start.Environment['DOTNET_ENVIRONMENT'] = 'Production'
    $start.Environment['Desktop__Port'] = '28756'
    $start.Environment['Desktop__InstallationId'] = $InstallationId.ToString('D')
    $start.Environment['Desktop__LicensePath'] = $License
    $start.Environment['Desktop__PublicKeyPath'] = (Join-Path $Installed 'desktop-public.pem')
    $start.Environment['DataProtection__KeyPath'] = (Join-Path $Scratch 'keys')
    foreach ($item in $Additional.GetEnumerator()) { $start.Environment[$item.Key] = $item.Value }
    $process = [Diagnostics.Process]::Start($start)
    $process.BeginOutputReadLine()
    $process.BeginErrorReadLine()
    $process
}

function Wait-Command([Diagnostics.Process]$Process, [string]$Name) {
    try {
        if (!$Process.WaitForExit(60000)) { $Process.Kill($true); throw "$Name timed out." }
        if ($Process.ExitCode -ne 0) { throw "$Name exited with code $($Process.ExitCode)." }
    }
    finally { $Process.Dispose() }
}

function Run-PostgresTool([string]$Tool, [string]$Arguments) {
    $diagnostic = Join-Path $Scratch "$Tool-$([guid]::NewGuid().ToString('N'))"
    $process = Start-Process -FilePath (Join-Path $pg "$Tool.exe") -ArgumentList $Arguments `
        -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput "$diagnostic.stdout" -RedirectStandardError "$diagnostic.stderr"
    Wait-Command $process "Windows $Tool"
}

$pin = Join-Path $Scratch 'postgres-init.secret'
try {
    [IO.File]::WriteAllText($pin, $ownerPassword)
    Run-PostgresTool initdb "-D `"$data`" -U planora_owner --auth=scram-sha-256 --encoding=UTF8 --locale=C --pwfile=`"$pin`""
}
finally { Remove-Item -LiteralPath $pin -ErrorAction SilentlyContinue }

$postgresLog = Join-Path $Scratch 'postgres.log'
Run-PostgresTool pg_ctl "-D `"$data`" -w -t 30 -l `"$postgresLog`" -o `"-h 127.0.0.1 -p 28757 -c log_min_error_statement=panic`" start"
Write-Host 'Started the disposable Windows PostgreSQL instance.'
$running = $null
try {
    $owner = "Host=127.0.0.1;Port=28757;Database=postgres;Username=planora_owner;Password=$ownerPassword"
    $restricted = "Host=127.0.0.1;Port=28757;Database=postgres;Username=meddentist_app;Password=$appPassword"
    $migrate = Launch-Api @{
        ConnectionStrings__Postgres = $owner
        DatabaseSecurity__AppPassword = $appPassword
        DatabaseSecurity__WorkerPassword = $workerPassword
    } @('--migrate')
    Wait-Command $migrate 'Windows desktop database migration'
    Write-Host 'Applied desktop migrations on Windows.'

    $initial = @{
        ConnectionStrings__Postgres = $owner
        Desktop__InitialClinic__Name = 'Synthetic Windows Clinic'
        Desktop__InitialClinic__Slug = 'synthetic-windows'
        Desktop__InitialClinic__Phone = '01000000000'
        Desktop__InitialClinic__Address = 'Synthetic Street'
        Desktop__InitialClinic__City = 'Cairo'
        Desktop__InitialClinic__Country = 'Egypt'
        Desktop__InitialClinic__TimeZone = 'UTC'
        Desktop__InitialClinic__Currency = 'EGP'
        Desktop__InitialClinic__AdminEmail = 'desktop@example.invalid'
        Desktop__InitialClinic__AdminName = 'Synthetic Admin'
    }
    $setupClinic = Launch-Api $initial @('--provision') $true
    $setupClinic.StandardInput.WriteLine($adminPassword)
    $setupClinic.StandardInput.Close()
    Wait-Command $setupClinic 'Windows desktop clinic provisioning'
    Write-Host 'Provisioned the synthetic clinic on Windows.'

    $running = Launch-Api @{ ConnectionStrings__Postgres = $restricted } @()
    $ready = $false
    for ($attempt = 0; $attempt -lt 25 -and !$running.HasExited; $attempt++) {
        try {
            $ready = (Invoke-WebRequest -Uri "$base/health/ready" -NoProxy -TimeoutSec 2).StatusCode -eq 200
            if ($ready) { break }
        }
        catch { Start-Sleep -Seconds 1 }
    }
    if (!$ready) { throw 'The installed Windows desktop API did not become ready.' }
    $index = Invoke-WebRequest -Uri "$base/patients" -NoProxy
    if ($index.Content -notmatch '<title>Planora Desktop</title>') { throw 'The installed Angular shell could not be loaded.' }

    $headers = @{ 'X-App-Request' = '1' }
    $login = @{ email = 'desktop@example.invalid'; password = $adminPassword } | ConvertTo-Json
    $null = Invoke-RestMethod -Uri "$base/api/auth/login" -Method Post -Headers $headers -Body $login -ContentType 'application/json' -SessionVariable 'clinicSession' -NoProxy
    $patient = @{ firstName = 'Synthetic'; lastName = 'Windows'; gender = 2; dateOfBirth = '1990-01-01'; phone = '01000000000' } | ConvertTo-Json
    $created = Invoke-RestMethod -Uri "$base/api/patients" -Method Post -Headers $headers -Body $patient -ContentType 'application/json' -WebSession $clinicSession -NoProxy
    $saved = Invoke-RestMethod -Uri "$base/api/patients/$($created.id)" -WebSession $clinicSession -NoProxy
    if ($saved.firstName -ne 'Synthetic') { throw 'The installed Windows API did not read back the patient.' }
    Write-Host 'Installed Windows runtime provisioned and saved synthetic patient data with the restricted database role.'
}
finally {
    if ($null -ne $running) {
        if (!$running.HasExited) { $running.Kill($true); $running.WaitForExit() }
        $running.Dispose()
    }
    Run-PostgresTool pg_ctl "-D `"$data`" -w -t 20 -m fast stop"
}
