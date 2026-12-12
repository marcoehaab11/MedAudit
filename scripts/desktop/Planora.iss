#ifndef Payload
  #error Missing staged payload directory
#endif
#ifndef ReleaseVersion
  #error Missing release version
#endif

[Setup]
AppId={{43E00668-F04A-4219-BE0E-AA2EAF8DA144}
AppName=Planora Desktop
AppVersion={#ReleaseVersion}
AppPublisher=Planora
DefaultDirName={autopf}\Planora Desktop
DefaultGroupName=Planora
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19044
OutputBaseFilename=Planora-Desktop-Setup-x64
Compression=lzma2/normal
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\Planora.Desktop.exe

[Files]
Source: "{#Payload}\launcher\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Payload}\api\*"; DestDir: "{app}\api"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Payload}\postgres\*"; DestDir: "{app}\postgres"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Payload}\desktop-public.pem"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Payload}\vc_redist.x64.exe"; Flags: dontcopy nocompression solidbreak
Source: "{#Payload}\MicrosoftEdgeWebView2RuntimeInstallerX64.exe"; Flags: dontcopy nocompression solidbreak

[Icons]
Name: "{group}\Planora Desktop"; Filename: "{app}\Planora.Desktop.exe"; WorkingDir: "{app}"

[Code]
var
  PrerequisitesNeedRestart: Boolean;

function NeedRestart(): Boolean;
begin
  Result := PrerequisitesNeedRestart;
end;

function HasWebViewRuntime(): Boolean;
var
  Version: String;
begin
  Result := RegQueryStringValue(HKLM32,
    'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', Version)
    and (Version <> '') and (Version <> '0.0.0.0');
end;

function HasVisualCppRuntime(): Boolean;
var
  Installed, Major, Minor: Cardinal;
  RuntimeKey: String;
begin
  RuntimeKey := 'SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64';
  Result := RegQueryDWordValue(HKLM64, RuntimeKey, 'Installed', Installed) and (Installed = 1)
    and RegQueryDWordValue(HKLM64, RuntimeKey, 'Major', Major) and (Major = 14)
    and RegQueryDWordValue(HKLM64, RuntimeKey, 'Minor', Minor) and (Minor >= 50);
end;

procedure InstallPrerequisite(const FileName: String; const Parameters: String; const DisplayName: String);
var
  ResultCode: Integer;
begin
  ExtractTemporaryFile(FileName);
  if not Exec(ExpandConstant('{tmp}\') + FileName, Parameters, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    RaiseException('Could not start ' + DisplayName + '.');
  if ResultCode = 3010 then
    PrerequisitesNeedRestart := True
  else if (ResultCode <> 0) and ((FileName <> 'vc_redist.x64.exe') or (ResultCode <> 1638)) then
    RaiseException(DisplayName + ' installation failed (code ' + IntToStr(ResultCode) + ').');
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    if not HasVisualCppRuntime() then
      InstallPrerequisite('vc_redist.x64.exe', '/install /quiet /norestart', 'Visual C++ Runtime');
    if not HasWebViewRuntime() then
      InstallPrerequisite('MicrosoftEdgeWebView2RuntimeInstallerX64.exe', '/silent /install', 'WebView2 Runtime');
  end;
end;
