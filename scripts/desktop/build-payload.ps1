# Builds the application inputs for the Windows installer on a build machine.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$frontend = Join-Path $repo 'frontend/dental-clinic-app'
$apiProject = Join-Path $repo 'src/DentalClinic.Api/DentalClinic.Api.csproj'
$payload = Join-Path $repo "src/DentalClinic.Api/obj/desktop/$([guid]::NewGuid().ToString('N'))"
$frontendOutput = Join-Path $payload 'frontend'
$apiOutput = Join-Path $payload 'api'

Push-Location -LiteralPath $frontend
try {
    npm run build -- --configuration production,desktop --output-path $frontendOutput
    if ($LASTEXITCODE -ne 0) { throw 'The Angular desktop build failed.' }
}
finally {
    Pop-Location
}

$index = Join-Path $frontendOutput 'browser/index.html'
if (!(Test-Path -LiteralPath $index -PathType Leaf)) {
    throw 'The Angular build did not generate browser/index.html.'
}
if (Select-String -LiteralPath $index -Pattern '(?:src|href)="(?:https?:)?//' -Quiet) {
    throw 'The desktop index references external resources.'
}

dotnet publish $apiProject --configuration Release --runtime win-x64 --self-contained true --output $apiOutput
if ($LASTEXITCODE -ne 0) { throw 'The self-contained Windows API publish failed.' }

if (!(Test-Path -LiteralPath (Join-Path $apiOutput 'DentalClinic.Api.exe') -PathType Leaf)) {
    throw 'The API publish did not generate DentalClinic.Api.exe.'
}
if (!(Test-Path -LiteralPath (Join-Path $apiOutput 'coreclr.dll') -PathType Leaf)) {
    throw 'The API publish did not include the .NET runtime.'
}

$webRoot = Join-Path $apiOutput 'wwwroot'
[IO.Directory]::CreateDirectory($webRoot) | Out-Null
Get-ChildItem -LiteralPath (Join-Path $frontendOutput 'browser') | Copy-Item -Destination $webRoot -Recurse -Force

Write-Host "Desktop build inputs: $payload"
