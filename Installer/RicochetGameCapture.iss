; Ricochet Game Capture - Windows installer (Inno Setup 6)
;
; Build it with:
;   ISCC.exe /DAppVersion=0.1.0 /DSourceDir="C:\path\to\Ricochet Game Capture" /DOutputDir="C:\out" Installer\RicochetGameCapture.iss
;
; SourceDir is the folder that holds "Ricochet Game Capture.exe" (the Unity Windows build).
; The release workflow (.github/workflows/release.yml) runs this for every release.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\Build\Windows"
#endif
#ifndef OutputDir
  #define OutputDir "..\Build\Installer"
#endif

#define AppName "Ricochet Game Capture"
#define AppExe "Ricochet Game Capture.exe"
#define AppPublisher "LuciRift"
#define AppUrl "https://github.com/LuciRift/Ricochet-Game-Capture"

[Setup]
; Never change AppId: it is how upgrades find the existing install.
AppId={{6C1F4E7A-2B8D-4F3E-9A51-7D0C2E8B4F19}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Per-user install by default (no admin prompt, and the app can keep Settings.json next to the exe).
; Users can still choose "install for all users" in the dialog.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=RicochetGameCapture-{#AppVersion}-Windows-Setup
SetupIconFile=..\Branding\ricochet-logo.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Runtime data a local test run may have created is never shipped.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; \
  Excludes: "\Settings.json,\languages,\Screenshots,\RetroPacks,*_BurstDebugInformation_DoNotShip,*_BackUpThisFolder_ButDontShipItWithYourGame"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
