; -- InnoSetup.iss --
; Inno Setup release installer script for Panex

#ifndef AppName
  #define AppName "Panex"
#endif

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

#ifndef AppPublisher
  #define AppPublisher "DOST-PNRI"
#endif

#ifndef AppExeName
  #define AppExeName "Panex.exe"
#endif

#ifndef AppArch
  #define AppArch "win-x64"
#endif

#if AppArch == "win-arm64"
  #define ArchAllowed "arm64"
  #define ArchInstall64 "arm64"
#elif AppArch == "win-x86"
  #define ArchAllowed ""
  #define ArchInstall64 ""
#else
  #define ArchAllowed "x64compatible"
  #define ArchInstall64 "x64compatible"
#endif

; Target the published staging directory
#ifndef SourcePath
  #define SourcePath "..\dist\staging"
#endif

; Output folder for final deliverables
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

; Output executable base filename (without .exe)
#ifndef OutputBaseName
  #define OutputBaseName "Panex-v" + AppVersion + "-" + AppArch + "-Setup"
#endif

#define AppId "{{91F873F5-87BD-4DD0-B1A1-9929378905B8}"

[Setup]
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://hilafrederick.github.io/Panex/
AppSupportURL=https://github.com/hilafrederick/Panex/issues
AppUpdatesURL=https://github.com/hilafrederick/Panex/releases
AppCopyright=Copyright 2026 DOST-PNRI
LicenseFile=InstallerLicense.txt
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
OutputDir={#OutputDir}
OutputBaseFilename={#OutputBaseName}
Compression=lzma2/ultra
SolidCompression=yes
#if ArchAllowed != ""
ArchitecturesAllowed={#ArchAllowed}
#endif
#if ArchInstall64 != ""
ArchitecturesInstallIn64BitMode={#ArchInstall64}
#endif
SetupIconFile=..\Panex\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExeName}

[Messages]
LicenseLabel=Panex is free, open-source scientific software distributed under the Apache License 2.0.

[Tasks]
; Checkbox for creating desktop shortcut (checked by default)
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
; Primary application executable
Source: "{#SourcePath}\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion

; License and third-party/dataset notices
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\NOTICE"; DestDir: "{app}"; Flags: ignoreversion

; Supporting binaries, libraries, and data folders
Source: "{#SourcePath}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "{#AppExeName},LICENSE,NOTICE"

[Icons]
; Start Menu shortcut
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"

; Desktop shortcut
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; Option to launch the application immediately after installation
Filename: "{app}\{#AppExeName}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent
