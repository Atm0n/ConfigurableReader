; Inno Setup script for the Windows installer.
;
; Build (after publishing the app), as CI does:
;   dotnet publish src/ConfigurableReader/ConfigurableReader.csproj -c Release -r win-x64 --self-contained true -o publish
;   ./packaging/windows/build-installer.ps1 -PublishDir publish -Version 1.2.0 -OutDir dist
;
; Output: dist\ConfigurableReader-Setup-<version>-x64.exe
;
; Installs per user by default (no administrator prompt); the user can choose "all users" instead.
; The uninstaller removes the program and offers to also delete the user's library, settings,
; covers and logs (%APPDATA%\ConfigurableReader) for a completely clean removal.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\..\publish"
#endif
; Where the app keeps per-user data (AppPaths.DataDirectory). Overridable only for testing the uninstaller.
#ifndef UserDataDir
  #define UserDataDir "{userappdata}\ConfigurableReader"
#endif

#define AppName "ConfigurableReader"
#define AppExe "ConfigurableReader.exe"
#define AppUrl "https://github.com/Atm0n/ConfigurableReader"

[Setup]
; Never change AppId: Windows uses it to recognise upgrades and the uninstaller.
AppId={{2DF5A783-BE0A-41FA-BD7D-BB62D0915B51}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Nil Riera
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\..\LICENSE
SetupIconFile=..\..\src\ConfigurableReader\icon.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
OutputBaseFilename={#AppName}-Setup-{#AppVersion}-x64
; Close a running copy before replacing its files, and reopen it afterwards.
CloseApplications=yes
RestartApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "catalan"; MessagesFile: "compiler:Languages\Catalan.isl"

[CustomMessages]
english.DeleteUserData=Do you also want to delete your library, reading positions, settings, cached covers and logs?%n%nChoose No to keep them for a future reinstall.
spanish.DeleteUserData=¿Quieres borrar también tu biblioteca, las posiciones de lectura, los ajustes, las portadas guardadas y los registros?%n%nElige No para conservarlos para una futura reinstalación.
catalan.DeleteUserData=Vols esborrar també la teva biblioteca, les posicions de lectura, la configuració, les portades desades i els registres?%n%nTria No per conservar-los per a una futura reinstal·lació.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; One Start menu entry; uninstalling is done from Windows Settings > Apps.
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Files the app may create next to itself are removed with the program folder.
Type: filesandordirs; Name: "{app}"

[Code]
// After the program is removed, offer to wipe the per-user data too. Silent uninstalls
// (e.g. upgrades or scripted removal) always keep the data.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;

  DataDir := ExpandConstant('{#UserDataDir}');
  if not DirExists(DataDir) then
    Exit;

  if UninstallSilent then
    Exit;

  if MsgBox(ExpandConstant('{cm:DeleteUserData}'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    DelTree(DataDir, True, True, True);
end;
