; Inno Setup 6.3 or newer: https://jrsoftware.org/isinfo.php
; Build the app first (see build.ps1), then compile this script to get the setup.exe.

#define MyAppName "ATLAS Display"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Luka Lekich"
#define MyAppURL "https://github.com/lukalekich/atlas-display"
#define MyAppExeName "AtlasDisplay.exe"

[Setup]
AppId={{04CB5935-F928-4806-9C0C-57858BB79A3F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=installer\output
OutputBaseFilename=AtlasDisplay-Setup-{#MyAppVersion}
SetupIconFile=Assets\app.ico
WizardSmallImageFile=logo.png
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[UninstallRun]
; Removes the "Start with Windows" task if the user had turned it on
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""ATLAS Display"" /F"; Flags: runhidden; RunOnceId: "RemoveStartupTask"
