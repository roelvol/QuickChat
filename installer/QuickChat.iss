#define AppExe "QuickChat.exe"
#define Version GetVersionNumbersString("..\bin\QuickChat.exe")
[Setup]
AppId=FullBright.QuickChat
AppName=FullBright Quick Chat
AppPublisher=roelvol
AppPublisherURL=https://github.com/roelvol/QuickChat
AppVersion={#Version}
AppMutex=Local\FullBright.QuickChat.Tray
DefaultDirName={localappdata}\FullBright\QuickChat
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\bin
OutputBaseFilename=QuickChat-Setup
SetupIconFile=..\src\QuickChat.ico
WizardStyle=modern
Compression=lzma2
CloseApplications=no
RestartApplications=no
InfoBeforeFile=BeforeInstall.txt

[Files]
Source: "..\bin\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "QuickChat-LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\FullBright Quick Chat"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"

[Run]
Filename: "{app}\{#AppExe}"; Parameters: "--tray"; Description: "Start Quick Chat in the tray"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\QuickChat.previous.exe"
Type: files; Name: "{app}\QuickChat.update.exe"

[Code]
procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Link: String;
  Shell, Shortcut: Variant;
begin
  if Step <> usUninstall then exit;
  Link := ExpandConstant('{userstartup}\FullBright Quick Chat.lnk');
  if not FileExists(Link) then exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Shortcut := Shell.CreateShortcut(Link);
    if CompareText(Shortcut.TargetPath, ExpandConstant('{app}\QuickChat.exe')) = 0 then
      DeleteFile(Link);
  except
    Log('Could not inspect the startup shortcut. Left it in place.');
  end;
end;
