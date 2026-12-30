#define MyAppName "Box Conveyor Transfer UI"
#define MyAppExeName "Conv_TF_UI.exe"
#define RepoRoot AddBackslash(SourcePath) + ".."
#define ProjectPath AddBackslash(RepoRoot) + "Conv_TF_UI\\Robot_3_Axis_UI\\Conveyer_UI.csproj"
#define BuildWorkingDir RepoRoot
#define BuildParams "publish """ + ProjectPath + """ -c Release -f net8.0-windows --self-contained true -r win-x64"
#define BuildExitCode Exec("dotnet", BuildParams, BuildWorkingDir, 1)

; Auto-build the WPF app in Release mode each time this installer script is compiled.
#if BuildExitCode != 0
  #error "dotnet publish failed with exit code " + Str(BuildExitCode)
#endif

#define MyAppSourceDir "..\Conv_TF_UI\Robot_3_Axis_UI\bin\Release\net8.0-windows\win-x64\publish"
#define MyAppExePath MyAppSourceDir + "\" + MyAppExeName
#ifndef MyAppVersion
  #define MyAppVersion GetVersionNumbersString(MyAppExePath)
#endif

#define MyAppIcon "..\Conv_TF_UI\Robot_3_Axis_UI\Image\Logo.ico"

[Setup]
AppId={{B5D0F99A-7E8A-4D5A-9C35-2FA8C8A4D112}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=DBI
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=auto
OutputDir=Output
OutputBaseFilename=Conv_TF_UI_Setup_v{#MyAppVersion}
SetupIconFile={#MyAppIcon}
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional options:"

[Files]
Source: "{#MyAppSourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
