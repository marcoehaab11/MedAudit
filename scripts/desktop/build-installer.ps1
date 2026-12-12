[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ApiPayload,
    [Parameter(Mandatory)][string]$PostgresBinaries,
    [Parameter(Mandatory)][string]$VisualCppInstaller,
    [Parameter(Mandatory)][string]$WebView2Installer,
    [Parameter(Mandatory)][string]$LicensePublicKey,
    [Parameter(Mandatory)][string]$InnoCompiler,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')][string]$ReleaseVersion
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$api = (Resolve-Path -LiteralPath $ApiPayload).Path
$postgres = (Resolve-Path -LiteralPath $PostgresBinaries).Path
$compiler = (Resolve-Path -LiteralPath $InnoCompiler).Path
$publicKey = (Resolve-Path -LiteralPath $LicensePublicKey).Path

foreach ($required in @((Join-Path $api 'DentalClinic.Api.exe'), (Join-Path $api 'wwwroot/index.html'),
        (Join-Path $postgres 'bin/initdb.exe'), (Join-Path $postgres 'bin/pg_ctl.exe'), (Join-Path $postgres 'bin/postgres.exe'))) {
    if (!(Test-Path -LiteralPath $required -PathType Leaf)) { throw "Missing installer input $required" }
}

function Copy-MicrosoftInstaller([string]$Source, [string]$Destination) {
    $sourcePath = (Resolve-Path -LiteralPath $Source).Path
    $signature = Get-AuthenticodeSignature -LiteralPath $sourcePath
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|,\s*)O=Microsoft Corporation(,|$)') {
        throw 'A runtime installer is missing a valid Microsoft signature.'
    }
    Copy-Item -LiteralPath $sourcePath -Destination $Destination
}

$pem = [IO.File]::ReadAllText($publicKey)
if ($pem -notmatch '\A\s*-----BEGIN PUBLIC KEY-----\s+[+/=A-Za-z0-9\s]+-----END PUBLIC KEY-----\s*\z') {
    throw 'Use a PEM-encoded public verification key only.'
}

$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$stage = Join-Path $repo "src/Planora.Desktop/obj/setup/$([guid]::NewGuid().ToString('N'))"
$launcher = Join-Path $stage 'launcher'
$output = Join-Path $stage 'output'
[IO.Directory]::CreateDirectory($stage) | Out-Null
[IO.Directory]::CreateDirectory($output) | Out-Null
Copy-Item -LiteralPath $api -Destination (Join-Path $stage 'api') -Recurse
$postgresOutput = Join-Path $stage 'postgres'
[IO.Directory]::CreateDirectory($postgresOutput) | Out-Null
foreach ($part in @('bin', 'lib', 'share', 'server_license.txt', 'commandlinetools_3rd_party_licenses.txt')) {
    Copy-Item -LiteralPath (Join-Path $postgres $part) -Destination $postgresOutput -Recurse
}
Copy-Item -LiteralPath $publicKey -Destination (Join-Path $stage 'desktop-public.pem')
Copy-MicrosoftInstaller $VisualCppInstaller (Join-Path $stage 'vc_redist.x64.exe')
Copy-MicrosoftInstaller $WebView2Installer (Join-Path $stage 'MicrosoftEdgeWebView2RuntimeInstallerX64.exe')

dotnet publish (Join-Path $repo 'src/Planora.Desktop/Planora.Desktop.csproj') --configuration Release --runtime win-x64 --self-contained true --output $launcher
if ($LASTEXITCODE -ne 0) { throw 'Publishing the Windows desktop launcher failed.' }

& $compiler "/DPayload=$stage" "/DReleaseVersion=$ReleaseVersion" "/O$output" (Join-Path $PSScriptRoot 'Planora.iss')
if ($LASTEXITCODE -ne 0) { throw 'Compiling the Planora installer failed.' }
$setup = Join-Path $output 'Planora-Desktop-Setup-x64.exe'
if (!(Test-Path -LiteralPath $setup -PathType Leaf)) { throw 'The setup executable was not generated.' }
Write-Host "Planora setup: $setup"
