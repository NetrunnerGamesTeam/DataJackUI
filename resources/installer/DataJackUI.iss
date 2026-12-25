; Rebuilt from DataJackUI-Inno-Setup.exe (Inno Setup 7.1.1)
; Run .\publish.ps1 first to populate ..\DotnetPublishFrameworkDependent\

#define MyAppName "DataJackUI"
#define MyAppVersion "2.25.0"
#define MyAppPublisher "NetrunnerGames"
#define MyAppURL "https://github.com/NetrunnerGamesTeam/DataJackUI"
#define MyAppExeName "DataJackUI.exe"

[Setup]
AppName={#MyAppName}
AppId={{D37A5C2B-5C8F-4B9F-8AE1-62021A5A9B8D}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
OutputDir=..\..\dist
OutputBaseFilename=DataJackUI-Inno-Setup
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesAllowed=x86compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline
ChangesAssociations=no
ShowLanguageDialog=yes
AllowNoIcons=yes
LicenseFile=embedded\License.txt
InfoBeforeFile=embedded\InfoBefore.txt
WizardStyle=modern dynamic
WizardImageFile=embedded\WizardImage0.png
WizardSmallImageFile=embedded\WizardSmallImage0.png

[Files]
Source: "..\..\DotnetPublishFrameworkDependent\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Registry]
Root: HKCU; Subkey: "Software\Classes\datajackui"; ValueType: String; ValueData: "URL:DataJackUI Protocol"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\datajackui"; ValueName: "URL Protocol"; ValueType: String; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\datajackui\DefaultIcon"; ValueType: String; ValueData: "{app}\{#MyAppExeName},0"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\datajackui\shell\open\command"; ValueType: String; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Flags: uninsdeletekey

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startmenuicon
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"; Tasks: startmenuicon
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startmenuicon"; Description: "Create a Start Menu shortcut"; GroupDescription: "{cm:AdditionalIcons}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: postinstall skipifsilent runasoriginaluser nowait

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
