#ifndef SourceDir
  #error "Pass /DSourceDir=<absolute path to dist> to ISCC."
#endif

#define AppVersion "0.1.0"

[Setup]
AppId={{A2D4D98C-9E09-493A-81FB-6E11FBB51F52}
AppName=Logix Toolbox
AppVersion={#AppVersion}
AppPublisher=Logix Toolbox contributors
DefaultDirName={localappdata}\Programs\Logix Toolbox
DefaultGroupName=Logix Toolbox
UninstallDisplayIcon={app}\LogixToolbox.exe
OutputDir={#SourceDir}\installer
OutputBaseFilename=LogixToolbox-Setup-win-x64
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
WizardStyle=modern
DisableProgramGroupPage=yes
SetupLogging=yes

[Files]
Source: "{#SourceDir}\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Logix Toolbox"; Filename: "{app}\LogixToolbox.exe"
Name: "{autodesktop}\Logix Toolbox"; Filename: "{app}\LogixToolbox.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Run]
Filename: "{app}\LogixToolbox.exe"; Description: "Launch Logix Toolbox"; Flags: nowait postinstall skipifsilent
