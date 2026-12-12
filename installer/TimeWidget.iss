#ifndef MyAppVersion
  #define MyAppVersion "0.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish\win-x64"
#endif

[Setup]
AppId={{A73F742B-4288-4A24-875E-2B2183FF7CF1}
AppName=Time Widget
AppVersion={#MyAppVersion}
AppPublisher=Time Widget
DefaultDirName={localappdata}\Programs\TimeWidget
DefaultGroupName=Time Widget
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=TimeWidget-{#MyAppVersion}-win-x64-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TimeWidget.exe
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#MyAppVersion}

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Time Widget"; Filename: "{app}\TimeWidget.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "TimeWidget"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\TimeWidget.exe"; Description: "Open Time Widget"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDirectory: string;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    if MsgBox(
      'Would you also like to delete Time Widget settings and screen-time history for this Windows account?',
      mbConfirmation,
      MB_YESNO) = IDYES then
    begin
      DataDirectory := ExpandConstant('{localappdata}\TimeWidget');
      DelTree(DataDirectory, True, True, True);
    end;
  end;
end;
