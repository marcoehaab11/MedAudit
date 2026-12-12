# Prepare a preview installer and a disposable license on a Windows CI runner.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ApiPayload,
    [Parameter(Mandatory)][string]$StateFile
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$inputs = [IO.Directory]::CreateTempSubdirectory('planora-installer-test-').FullName
$archive = Join-Path $inputs 'postgres.zip'
$postgresUrl = 'https://get.enterprisedb.com/postgresql/postgresql-17.12-4-windows-x64-binaries.zip'
$postgresHash = 'a8cc32b7b87f849fe02f53a07a08f5f3fea1941bd607d347f1454e0502806a08'
$webView = Join-Path $inputs 'webview-x64.exe'
$visualCpp = Join-Path $inputs 'vcredist-x64.exe'
$innoSetup = Join-Path $inputs 'inno-setup.exe'
$compilerDirectory = Join-Path $inputs 'compiler'
$publicKey = Join-Path $inputs 'verification.pem'

function Get-InputFile([string]$Url, [string]$Path) {
    Write-Host "Downloading $(Split-Path -Leaf $Path)"
    curl.exe --fail --location --silent --show-error --retry 2 --max-time 240 --output $Path $Url
    if ($LASTEXITCODE -ne 0) { throw "Could not download $Url" }
}

$postgres = $env:PGROOT
if (![string]::IsNullOrEmpty($postgres) -and (Test-Path -LiteralPath (Join-Path $postgres 'bin/postgres.exe'))) {
    $pgVersion = & (Join-Path $postgres 'bin/postgres.exe') --version
    if ($LASTEXITCODE -ne 0 -or $pgVersion -notmatch 'PostgreSQL\) 17\.') { $postgres = $null }
}
else { $postgres = $null }
if ($null -eq $postgres) {
    Get-InputFile $postgresUrl $archive
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $postgresHash) { throw 'PostgreSQL archive checksum mismatch.' }
    tar.exe -xf $archive -C $inputs pgsql/bin pgsql/lib pgsql/share pgsql/server_license.txt pgsql/commandlinetools_3rd_party_licenses.txt
    if ($LASTEXITCODE -ne 0) { throw 'Could not extract PostgreSQL runtime files.' }
    $postgres = Join-Path $inputs 'pgsql'
}
Get-InputFile 'https://go.microsoft.com/fwlink/?linkid=2124701' $webView
Get-InputFile 'https://aka.ms/vc14/vc_redist.x64.exe' $visualCpp
$compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    Get-InputFile 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe' $innoSetup
    $compilerSignature = Get-AuthenticodeSignature -LiteralPath $innoSetup
    if ($compilerSignature.Status -ne 'Valid' -or $compilerSignature.SignerCertificate.Subject -notmatch 'Pyrsys B\.V\.') {
        throw 'Inno Setup signature verification failed.'
    }
    $installCompiler = Start-Process -FilePath $innoSetup -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$compilerDirectory`"" -WindowStyle Hidden -Wait -PassThru
    if ($installCompiler.ExitCode -ne 0) { throw 'Inno Setup compiler installation failed.' }
    $compiler = Join-Path $compilerDirectory 'ISCC.exe'
}

$key = [Security.Cryptography.ECDsa]::Create([Security.Cryptography.ECCurve+NamedCurves]::nistP256)
$license = Join-Path $inputs 'synthetic.license'
$installationId = [guid]::NewGuid()
$now = [DateTimeOffset]::UtcNow
try {
    [IO.File]::WriteAllText($publicKey, $key.ExportSubjectPublicKeyInfoPem())
    $claims = @{
        Version = 1; ClinicId = [guid]::NewGuid().ToString('D'); InstallationId = $installationId.ToString('D')
        StartsAt = $now.AddMinutes(-5).ToString('O'); ExpiresAt = $now.AddHours(4).ToString('O')
    } | ConvertTo-Json -Compress
    $payload = [Text.Encoding]::UTF8.GetBytes($claims)
    $signature = $key.SignData($payload, [Security.Cryptography.HashAlgorithmName]::SHA256)
    $document = @{ Payload = [Convert]::ToBase64String($payload); Signature = [Convert]::ToBase64String($signature) } | ConvertTo-Json -Compress
    [IO.File]::WriteAllText($license, $document)
}
finally { $key.Dispose() }

& (Join-Path $PSScriptRoot 'build-installer.ps1') -ApiPayload $ApiPayload -PostgresBinaries $postgres `
    -VisualCppInstaller $visualCpp -WebView2Installer $webView -LicensePublicKey $publicKey `
    -InnoCompiler $compiler -ReleaseVersion '0.1.0'

$setup = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot '../../src/Planora.Desktop/obj/setup') -Filter 'Planora-Desktop-Setup-x64.exe' -Recurse -File |
    Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
[IO.File]::WriteAllText($StateFile, (@{
    Setup = $setup.FullName; Inputs = $inputs; License = $license; InstallationId = $installationId.ToString('D')
} | ConvertTo-Json -Compress))
