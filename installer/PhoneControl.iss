#define AppName "Phone Control"
#define AppVersion "1.0.4"
#ifndef ScrcpyDir
  #define ScrcpyDir "..\scrcpy"
#endif
#define PlatformToolsDir "..\platform-tools"
#define PublishDir "..\ConsoleApp1\bin\Release\net10.0-windows\win-x64\publish"

[Setup]
AppId={{A48F3B74-62C2-4A62-9596-879A5E108F44}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\PhoneControl
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename=PhoneControl-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "{#PublishDir}\PhoneControl.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ScrcpyDir}\*"; DestDir: "{app}\scrcpy"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PlatformToolsDir}\*"; DestDir: "{app}\platform-tools"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\PhoneControl.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\PhoneControl.exe"

[Run]
Filename: "{app}\PhoneControl.exe"; Description: "Запустити {#AppName}"; Flags: postinstall nowait skipifsilent
