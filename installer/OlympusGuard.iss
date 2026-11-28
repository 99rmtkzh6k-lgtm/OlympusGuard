[Setup]
AppId=OlympusGuard.LAB.Build7
AppName=Olympus Guard
AppVersion=1.0.0
AppPublisher=L A Botelho
DefaultDirName={localappdata}\Programs\OlympusGuard
DefaultGroupName=Olympus Guard
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\installer-output
OutputBaseFilename=OlympusGuard-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\OlympusGuard.exe
[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\Olympus Guard"; Filename: "{app}\OlympusGuard.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Olympus Guard"; Filename: "{app}\OlympusGuard.exe"; WorkingDir: "{app}"
[Run]
Filename: "{app}\OlympusGuard.exe"; Description: "Abrir Olympus Guard"; Flags: nowait postinstall skipifsilent
