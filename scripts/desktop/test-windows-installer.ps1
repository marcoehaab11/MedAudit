# Test the installed preview on the same disposable Windows CI runner.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$StateFile)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$state = Get-Content -LiteralPath $StateFile -Raw | ConvertFrom-Json
$setup = Get-Item -LiteralPath $state.Setup
$inputs = $state.Inputs
$license = $state.License
$installationId = [guid]$state.InstallationId
$target = Join-Path $inputs 'installed'
$setupLog = Join-Path $inputs 'setup.log'
$install = Start-Process -FilePath $setup.FullName -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=`"$target`" /LOG=`"$setupLog`"" -WindowStyle Hidden -PassThru
$finished = $install.WaitForExit(180000)
if (!$finished -or $install.ExitCode -ne 0) {
    if (Test-Path -LiteralPath $setupLog) {
        Select-String -LiteralPath $setupLog -Pattern 'Exception message:|installation failed \(code |Could not start |Error creating file|Error copying file' |
            Select-Object -Last 5 -ExpandProperty Line | Write-Host
    }
    if (!$finished) { $install.Kill($true); throw 'Planora setup timed out.' }
    throw "Planora setup exited with code $($install.ExitCode)."
}

foreach ($file in @('Planora.Desktop.exe', 'api/DentalClinic.Api.exe', 'api/wwwroot/index.html', 'postgres/bin/pg_ctl.exe', 'desktop-public.pem')) {
    if (!(Test-Path -LiteralPath (Join-Path $target $file) -PathType Leaf)) { throw "Installation is missing $file." }
}
& (Join-Path $target 'postgres/bin/postgres.exe') --version
if ($LASTEXITCODE -ne 0) { throw 'Installed PostgreSQL executable could not run.' }
& (Join-Path $PSScriptRoot 'test-native-runtime.ps1') -Installed $target -Scratch $inputs -License $license -InstallationId $installationId

$uninstaller = Join-Path $target 'unins000.exe'
$remove = Start-Process -FilePath $uninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -PassThru
if (!$remove.WaitForExit(90000)) { $remove.Kill($true); throw 'Planora uninstaller timed out.' }
if ($remove.ExitCode -ne 0 -or (Test-Path -LiteralPath (Join-Path $target 'Planora.Desktop.exe'))) { throw 'Planora setup did not uninstall cleanly.' }

Copy-Item -LiteralPath $setup.FullName -Destination (Join-Path $env:RUNNER_TEMP 'Planora-Desktop-Setup-x64.exe')
