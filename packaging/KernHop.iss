; KernHop installer source, GPL-3.0-only. Build with Inno Setup 6.4 or later.
#ifndef PublishDir
  #error PublishDir is required
#endif
#ifndef AppVersion
  #error AppVersion is required
#endif
#ifndef OutputDir
  #error OutputDir is required
#endif

; Name of this app up to 0.1.1-beta.11. The AppId stays, so Windows sees one app that is updated.
#define FormerName "RustDeskHop"

[Setup]
AppId={{D5BFC459-E526-4C35-9A8C-38B9CD9EB528}
AppName=KernHop
AppVersion={#AppVersion}
AppPublisher=KernHop contributors
AppPublisherURL=https://github.com/Kernwerken/RustDeskHop
AppSupportURL=https://github.com/Kernwerken/RustDeskHop/issues
AppUpdatesURL=https://github.com/Kernwerken/RustDeskHop/releases
VersionInfoProductName=KernHop
VersionInfoVersion={#NumericVersion}
DefaultDirName={localappdata}\Programs\KernHop
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
DisableProgramGroupPage=yes
OutputDir={#OutputDir}
OutputBaseFilename=KernHop-v{#AppVersion}-win-x64-setup
SetupIconFile={#PublishDir}\Assets\KernHop.ico
UninstallDisplayIcon={app}\KernHop.exe
InfoBeforeFile=installer-info.txt
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
RestartApplications=no
Uninstallable=yes

[Tasks]
Name: startup; Description: "Start KernHop when I sign in to Windows"; Flags: unchecked
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#PublishDir}\KernHop.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\SECURITY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\CONTRIBUTING.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\Assets\*"; DestDir: "{app}\Assets"; Flags: ignoreversion
Source: "{#PublishDir}\docs\*"; DestDir: "{app}\docs"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PublishDir}\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\KernHop"; Filename: "{app}\KernHop.exe"; WorkingDir: "{app}"; Comment: "KernHop for RustDesk"
Name: "{userdesktop}\KernHop"; Filename: "{app}\KernHop.exe"; WorkingDir: "{app}"; Comment: "KernHop for RustDesk"; Tasks: desktopicon
Name: "{userstartup}\KernHop"; Filename: "{app}\KernHop.exe"; WorkingDir: "{app}"; Comment: "KernHop for RustDesk"; Tasks: startup

; No Run/UninstallRun hooks, service changes, broad UninstallDelete entries,
; or configuration deletion. Inno removes only its installed files/shortcuts.
; The code below only replaces files and shortcuts of this installation's former name.

[Code]
const
  StartupChoices = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder';
  TaskbarPins = '{userappdata}\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\';

var
  FormerStartupOffered: Boolean;

function FormerExe: String;
begin
  Result := ExpandConstant('{app}\{#FormerName}.exe');
end;

{ Shortcuts to another copy, such as a portable one, belong to the user. }
function IsFormerShortcut(Path: String): Boolean;
var
  Shell: Variant;
begin
  Result := False;
  if not FileExists(Path) then
    Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Result := CompareText(Shell.CreateShortcut(Path).TargetPath, FormerExe) = 0;
  except
    Log('Could not read shortcut ' + Path + ': ' + GetExceptionMessage);
  end;
end;

{ Windows refuses write access to a program that is running. }
function IsInUse(Path: String): Boolean;
var
  Stream: TFileStream;
begin
  Result := False;
  if not FileExists(Path) then
    Exit;
  try
    Stream := TFileStream.Create(Path, fmOpenReadWrite or fmShareDenyNone);
    Stream.Free;
  except
    Result := True;
  end;
end;

{ Stop before anything changes, so there are never two versions side by side. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Name: String;
begin
  Result := '';
  if IsInUse(FormerExe) then
    Name := '{#FormerName}'
  else if IsInUse(ExpandConstant('{app}\KernHop.exe')) then
    Name := 'KernHop';
  if Name <> '' then
    Result := Name + ' is still running. Right-click its icon beside the clock, choose Exit, then go back and try again. '
      + 'Leave RustDesk running.';
end;

{ Someone who started the former version with Windows keeps that, also when that shortcut was made by hand. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and not FormerStartupOffered then
  begin
    FormerStartupOffered := True;
    if IsFormerShortcut(ExpandConstant('{userstartup}\{#FormerName}.lnk')) then
      WizardSelectTasks('startup');
  end;
end;

{ Startup that was switched off in Windows' own settings stays off. }
procedure KeepStartupChoice;
var
  Choice: AnsiString;
begin
  if not RegQueryBinaryValue(HKCU, StartupChoices, '{#FormerName}.lnk', Choice) then
    Exit;
  if FileExists(ExpandConstant('{userstartup}\KernHop.lnk')) then
    RegWriteBinaryValue(HKCU, StartupChoices, 'KernHop.lnk', Choice);
  RegDeleteValue(HKCU, StartupChoices, '{#FormerName}.lnk');
end;

{ Windows finds a taskbar pin by its file name, so the pin keeps its name and opens the new app. }
procedure KeepTaskbarPin(Path: String);
var
  Shell, Pin: Variant;
begin
  if not IsFormerShortcut(Path) then
    Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Pin := Shell.CreateShortcut(Path);
    Pin.TargetPath := ExpandConstant('{app}\KernHop.exe');
    Pin.WorkingDirectory := ExpandConstant('{app}');
    Pin.IconLocation := ExpandConstant('{app}\KernHop.exe,0');
    Pin.Save;
  except
    Log('Could not update the taskbar pin: ' + GetExceptionMessage);
  end;
end;

procedure RemoveFormerShortcut(Path: String);
begin
  if IsFormerShortcut(Path) then
    DeleteFile(Path);
end;

procedure RemoveFormerArtwork;
var
  Found: TFindRec;
  Folder: String;
begin
  Folder := ExpandConstant('{app}\Assets\');
  if FindFirst(Folder + '{#FormerName}*', Found) then
  try
    repeat
      DeleteFile(Folder + Found.Name);
    until not FindNext(Found);
  finally
    FindClose(Found);
  end;
end;

{ The new app is in place before anything of the former one goes. }
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep <> ssPostInstall) or not FileExists(FormerExe) then
    Exit;
  if IsFormerShortcut(ExpandConstant('{userstartup}\{#FormerName}.lnk')) then
    KeepStartupChoice;
  KeepTaskbarPin(ExpandConstant(TaskbarPins + '{#FormerName}.lnk'));
  RemoveFormerShortcut(ExpandConstant('{userstartup}\{#FormerName}.lnk'));
  RemoveFormerShortcut(ExpandConstant('{userprograms}\{#FormerName}.lnk'));
  RemoveFormerShortcut(ExpandConstant('{userdesktop}\{#FormerName}.lnk'));
  RemoveFormerArtwork;
  if not DeleteFile(FormerExe) then
    Log('Could not remove ' + FormerExe);
end;
