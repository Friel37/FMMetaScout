; FMMetaScout — Inno Setup script (per-user install, no admin rights required).
;
; Built by tools\build-release.ps1, which passes:
;   /DAppVersion=<package.json version>          e.g. 1.5.0-fm27.2
;   /DVersionNumeric=<x.y.z.w>                   e.g. 1.5.0.0
;   /DSourceDir=<staged release folder>
;
; Defaults allow compiling by hand (ISCC installer\FMMetaScout.iss) after build-release.ps1
; has staged the folder.

#ifndef AppVersion
  #define AppVersion "1.5.0-fm27.2"
#endif
#ifndef VersionNumeric
  #define VersionNumeric "1.5.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\release\FMMetaScout-" + AppVersion + "-windows-x64"
#endif

[Setup]
; AppId is the identity used for upgrades/uninstall: never change it.
AppId={{D9D37299-F65D-4B58-BB0A-D6553E37C56D}
AppName=FMMetaScout
AppVersion={#AppVersion}
AppVerName=FMMetaScout {#AppVersion}
AppPublisher=FMMetaScout
VersionInfoVersion={#VersionNumeric}
VersionInfoProductName=FMMetaScout
VersionInfoProductVersion={#VersionNumeric}
VersionInfoDescription=FMMetaScout Setup
VersionInfoCompany=FMMetaScout
VersionInfoCopyright=MIT License - see LICENSE
LicenseFile=..\LICENSE
DefaultDirName={autopf}\FMMetaScout
DefaultGroupName=FMMetaScout
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\release
OutputBaseFilename=FMMetaScout-Setup-{#AppVersion}
SetupIconFile=..\app\logo.ico
UninstallDisplayIcon={app}\FMMetaScout.exe
UninstallDisplayName=FMMetaScout
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
RestartApplications=no
AllowNoIcons=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\FMMetaScout"; Filename: "{app}\FMMetaScout.exe"; IconFilename: "{app}\FMMetaScout.exe"; Comment: "Football Manager 27 scouting viewer"
Name: "{autodesktop}\FMMetaScout"; Filename: "{app}\FMMetaScout.exe"; IconFilename: "{app}\FMMetaScout.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\FMMetaScout.exe"; Description: "{cm:LaunchProgram,FMMetaScout}"; Flags: nowait postinstall skipifsilent

; User data (%LOCALAPPDATA%\FMSuperScout\FM27) and browser storage are intentionally left
; in place on uninstall, so a reinstall keeps scan history, notes and shortlist.
