#ifndef MyAppVersion
  #define MyAppVersion "0.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish\win-x64"
#endif

[Setup]
AppId={{A73F742B-4288-4A24-875E-2B2183FF7CF1}
AppName=TimeBeacon
AppVersion={#MyAppVersion}
AppPublisher=TimeBeacon
DefaultDirName={localappdata}\Programs\TimeBeacon
DefaultGroupName=TimeBeacon
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=TimeBeacon-{#MyAppVersion}-win-x64-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TimeBeacon.exe
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#MyAppVersion}

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\TimeBeacon"; Filename: "{app}\TimeBeacon.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "TimeBeacon"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "TimeWidget"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\TimeBeacon.exe"; Description: "Open TimeBeacon"; Flags: nowait postinstall skipifsilent; Check: not IsTimeBeaconUpdate
Filename: "{app}\TimeBeacon.exe"; Flags: nowait; Check: IsTimeBeaconUpdate

[Code]
function IsTimeBeaconUpdate: Boolean;
var
  Index: Integer;
begin
  Result := False;
  for Index := 1 to ParamCount do
  begin
    if CompareText(ParamStr(Index), '/TIMEBEACONUPDATE') = 0 then
    begin
      Result := True;
      Exit;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDirectory: string;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    if MsgBox(
      'Would you also like to delete TimeBeacon settings and screen-time history for this Windows account?',
      mbConfirmation,
      MB_YESNO) = IDYES then
    begin
      DataDirectory := ExpandConstant('{localappdata}\TimeBeacon');
      DelTree(DataDirectory, True, True, True);
      DelTree(ExpandConstant('{localappdata}\TimeWidget'), True, True, True);
    end;
  end;
end;
