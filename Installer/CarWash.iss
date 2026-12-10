#ifndef ApiOnly
  #define ApiOnly 0
#endif
#if ApiOnly == "1"
  #define SetupAppName "CarWash API"
  #define SetupOutputBaseFilename "CarWash-API-Setup-x64"
#else
  #define SetupAppName "CarWash"
  #define SetupOutputBaseFilename "CarWash-Setup-x64"
#endif
#define AppVersion "1.1.3"

[Setup]
AppId={{D6E4A1A7-38C2-43E3-8A89-C954D7AE2D23}
AppName={#SetupAppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\CarWash
DefaultGroupName={#SetupAppName}
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19045
OutputDir=output
OutputBaseFilename={#SetupOutputBaseFilename}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
UninstallDisplayName={#SetupAppName}
#if ApiOnly == "0"
SetupIconFile=..\splash_car_icon.ico
#endif

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

#if ApiOnly == "1"
[Types]
Name: "complete"; Description: "API local"

[Components]
Name: "api"; Description: "API local (inicia con Windows)"; Types: complete; Flags: fixed
Name: "api\newdb"; Description: "Crear base nueva y administrador inicial (no reemplaza una existente)"; Flags: dontinheritcheck
#else
[Types]
Name: "complete"; Description: "Escritorio y API local"
Name: "custom"; Description: "Seleccionar componentes"; Flags: iscustom

[Components]
Name: "desktop"; Description: "Aplicacion de escritorio"; Types: complete
Name: "api"; Description: "API local (inicia con Windows)"; Types: complete
Name: "printagent"; Description: "Agente de impresion (lee la cola remota)"; Types: complete
Name: "api\newdb"; Description: "Crear base nueva y administrador inicial (no reemplaza una existente)"; Flags: dontinheritcheck
#endif

[Files]
#if ApiOnly == "0"
Source: "cache\net481.exe"; Flags: dontcopy
Source: "cache\vc_redist.x64.exe"; Flags: dontcopy
#endif
Source: "configure.ps1"; Flags: dontcopy
#if ApiOnly == "0"
Source: "staging\desktop\*.exe"; DestDir: "{app}\Desktop"; Components: desktop; Flags: ignoreversion
Source: "staging\desktop\*.dll"; DestDir: "{app}\Desktop"; Components: desktop; Flags: ignoreversion
Source: "staging\desktop\CarWash.exe.config"; DestDir: "{app}\Desktop"; Components: desktop; Flags: onlyifdoesntexist
Source: "staging\desktop\CarWash.exe.config"; DestDir: "{app}\Templates"; DestName: "desktop.config"; Components: desktop; Flags: ignoreversion
Source: "staging\printagent\*"; DestDir: "{app}\PrintAgent"; Components: printagent; Excludes: "*.pdb"; Flags: recursesubdirs ignoreversion
#endif
Source: "staging\api\*"; DestDir: "{app}\Api"; Components: api; Excludes: "*.pdb,appsettings*.json,*.db,*.db-wal,*.db-shm"; Flags: recursesubdirs ignoreversion
Source: "staging\api\appsettings.json"; DestDir: "{app}\Api"; Components: api; Flags: onlyifdoesntexist
Source: "staging\empty.db"; DestDir: "{app}"; Components: api\newdb; Flags: ignoreversion
Source: "configure.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "uninstall.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "staging\payload-manifest.json"; DestDir: "{app}"; Flags: ignoreversion

#if ApiOnly == "0"
[Icons]
Name: "{group}\CarWash"; Filename: "{app}\Desktop\CarWash.exe"; WorkingDir: "{app}\Desktop"; Components: desktop
Name: "{autodesktop}\CarWash"; Filename: "{app}\Desktop\CarWash.exe"; WorkingDir: "{app}\Desktop"; Components: desktop
#endif

#if ApiOnly == "0"
[Run]
Filename: "{app}\Desktop\CarWash.exe"; Description: "Iniciar CarWash ahora para anclarlo a la barra de tareas"; WorkingDir: "{app}\Desktop"; Components: desktop; Check: ShouldLaunchCarWash; Flags: postinstall nowait skipifsilent
#endif

[UninstallDelete]
Type: dirifempty; Name: "{app}"

[Code]
var
  PortPage, DatabasePage, UserPage, UrlPage, PrintAgentPage: TInputQueryWizardPage;
  BackupPage: TInputDirWizardPage;
  RestartPending: Boolean;

function IsDesktopSelected: Boolean;
begin
#if ApiOnly == "1"
  Result := False;
#else
  Result := WizardIsComponentSelected('desktop');
#endif
end;

function IsPrintAgentSelected: Boolean;
begin
#if ApiOnly == "1"
  Result := False;
#else
  Result := WizardIsComponentSelected('printagent');
#endif
end;

function JsonEscape(Value: String): String;
begin
  Result := Value;
  StringChangeEx(Result, '\', '\\', True);
  StringChangeEx(Result, '"', '\"', True);
end;

function JsonBoolean(Value: Boolean): String;
begin
  if Value then Result := 'true' else Result := 'false';
end;

procedure WriteSelection;
var
  Json, Url, ApiPort, PrintAgentUrl: String;
  ResultCode: Integer;
begin
  if not Exec(ExpandConstant('{sys}\icacls.exe'), '"' + ExpandConstant('{tmp}') +
    '" /inheritance:r /grant:r *S-1-5-18:(OI)(CI)F *S-1-5-32-544:(OI)(CI)F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
    RaiseException('No se pudo proteger el directorio temporal.');
  Url := UrlPage.Values[0];
  ApiPort := IntToStr(StrToInt(PortPage.Values[0]));
  if WizardIsComponentSelected('api') then Url := 'http://localhost:' + ApiPort;
  PrintAgentUrl := PrintAgentPage.Values[0];
  Json := '{"Desktop":' + JsonBoolean(IsDesktopSelected) +
    ',"Api":' + JsonBoolean(WizardIsComponentSelected('api')) +
    ',"PrintAgent":' + JsonBoolean(IsPrintAgentSelected) +
    ',"NewDatabase":' + JsonBoolean(WizardIsComponentSelected('api\newdb')) +
    ',"ApiPort":' + ApiPort +
    ',"ApiUrl":"' + JsonEscape(Url) + '","DatabasePath":"' + JsonEscape(DatabasePage.Values[0]) +
    '","BackupDirectory":"' + JsonEscape(BackupPage.Values[0]) +
    '","PrintAgentApiUrl":"' + JsonEscape(PrintAgentUrl) + '","PrintAgentPrinter":"' + JsonEscape(PrintAgentPage.Values[1]) +
    '","PrintAgentToken":"' + JsonEscape(PrintAgentPage.Values[2]) +
    '","Usuario":"' + JsonEscape(UserPage.Values[0]) + '","Clave":"' + JsonEscape(UserPage.Values[1]) + '"}';
  if not SaveStringToFile(ExpandConstant('{tmp}\selection.json'), Utf8Encode(Json), False) then
    RaiseException('No se pudo guardar la seleccion temporal.');
end;

function Configure(Mode: String; Installed: Boolean): Boolean;
var
  Script, Arguments: String;
  ResultCode: Integer;
begin
  if Installed then Script := ExpandConstant('{app}\configure.ps1')
  else Script := ExpandConstant('{tmp}\configure.ps1');
  Arguments := '-NoProfile -ExecutionPolicy Bypass -File "' + Script + '" -Mode ' + Mode +
    ' -SelectionPath "' + ExpandConstant('{tmp}\selection.json') + '" -InstallDir "' + ExpandConstant('{app}') + '"';
  if (Mode = 'Validate') and WizardIsComponentSelected('api') then
    Arguments := Arguments + ' -CheckWifiProfile';
  if RestartPending then Arguments := Arguments + ' -SkipStart';
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'), Arguments, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

function ShouldLaunchCarWash: Boolean;
begin
  Result := not RestartPending;
end;

procedure InitializeWizard;
begin
  PortPage := CreateInputQueryPage(wpSelectComponents, 'Puerto de la API',
    'Puerto TCP local', 'Elija un puerto libre entre 1 y 65535. El puerto predeterminado es 5197.');
  PortPage.Add('Puerto TCP:', False);
  PortPage.Values[0] := '5197';
  DatabasePage := CreateInputQueryPage(PortPage.ID, 'Base de datos de la API',
    'Archivo SQLite del equipo', 'Si no crea una base nueva, indique una base CarWash existente.');
  DatabasePage.Add('Ruta completa del archivo .db:', False);
  DatabasePage.Values[0] := ExpandConstant('{commonappdata}\SplashCar\CarWash.db');
  BackupPage := CreateInputDirPage(DatabasePage.ID, 'Respaldos automaticos',
    'Carpeta local dedicada para los respaldos de la API',
    'Se realiza un respaldo cada hora. Elija una carpeta fuera de la instalacion y de SplashCar. Las copias externas se conservan al desinstalar. Para protegerse de una falla del disco, use otro disco y mantenga ademas una copia externa.', False, 'CarWashBackups');
  BackupPage.Add('Carpeta de respaldo:');
  BackupPage.Values[0] := ExpandConstant('{commonappdata}\CarWashBackups');
  UserPage := CreateInputQueryPage(BackupPage.ID, 'Administrador inicial',
    'Usuario inicial de CarWash', 'Solo se crea si la base no tiene usuarios activos; los existentes se conservan. Use de 4 a 64 caracteres ASCII. No hay contrasena predeterminada.');
  UserPage.Add('Usuario:', False);
  UserPage.Values[0] := 'master';
  UserPage.Add('Contrasena:', True);
  UserPage.Add('Confirmar contrasena:', True);
  UrlPage := CreateInputQueryPage(UserPage.ID, 'Conexion del escritorio',
    'Direccion de la API existente', 'Indique la URL base HTTP/HTTPS del servidor.');
  UrlPage.Add('URL de la API:', False);
  UrlPage.Values[0] := 'http://localhost:5197';
  PrintAgentPage := CreateInputQueryPage(UrlPage.ID, 'Agente de impresion',
    'Configuracion para leer la cola de impresion', 'Indique una URL HTTPS, la impresora local y el token del agente.');
  PrintAgentPage.Add('URL HTTPS de la API:', False);
  PrintAgentPage.Values[0] := 'https://api.example.com/';
  PrintAgentPage.Add('Nombre de la impresora:', False);
  PrintAgentPage.Add('Token del agente:', True);
end;

#if ApiOnly == "0"
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and IsDesktopSelected then begin
    if RestartPending then
      WizardForm.FinishedLabel.Caption :=
        'CarWash se agrego al escritorio y al menu Inicio. Reinicie Windows antes de iniciar la aplicacion. Luego haga clic derecho en CarWash desde Inicio y elija Anclar a la barra de tareas.'
    else
      WizardForm.FinishedLabel.Caption :=
        'CarWash se agrego al escritorio y al menu Inicio.'#13#10#13#10 +
        'Para anclarlo a la barra de tareas, deje marcada la opcion para iniciar CarWash. Cuando se abra, haga clic derecho en su icono de la barra y elija Anclar a la barra de tareas. Tambien puede buscar CarWash en Inicio y anclarlo desde su menu contextual. Windows requiere que el usuario realice esta accion.';
  end;
end;
#endif

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := ((PageID = DatabasePage.ID) and not WizardIsComponentSelected('api')) or
    ((PageID = PortPage.ID) and not WizardIsComponentSelected('api')) or
    ((PageID = BackupPage.ID) and not WizardIsComponentSelected('api')) or
    ((PageID = UserPage.ID) and not WizardIsComponentSelected('api')) or
    ((PageID = UrlPage.ID) and (not IsDesktopSelected or WizardIsComponentSelected('api'))) or
    ((PageID = PrintAgentPage.ID) and not IsPrintAgentSelected);
end;

function ValidPort(Value: String): Boolean;
var
  Index, Port: Integer;
begin
  Result := Length(Value) > 0;
  for Index := 1 to Length(Value) do
    if (Value[Index] < '0') or (Value[Index] > '9') then Result := False;
  Port := StrToIntDef(Value, 0);
  Result := Result and (Port >= 1) and (Port <= 65535);
end;

function ValidCredential(Value: String): Boolean;
var Index: Integer;
begin
  Result := (Length(Value) >= 4) and (Length(Value) <= 64) and (Value = Trim(Value));
  for Index := 1 to Length(Value) do
    if (Ord(Value[Index]) < 32) or (Ord(Value[Index]) > 126) then Result := False;
end;

function ValidHttpsUrl(Value: String): Boolean;
var
  Url: String;
begin
  Url := Trim(Value);
  Result := (Length(Url) >= 12) and
    ((Pos('https://', LowerCase(Url)) = 1)) and
    (Pos('@', Url) = 0) and (Pos('?', Url) = 0) and (Pos('#', Url) = 0);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = wpSelectComponents then
    Result := IsDesktopSelected or WizardIsComponentSelected('api') or IsPrintAgentSelected;
  if CurPageID = PortPage.ID then Result := ValidPort(PortPage.Values[0]);
  if CurPageID = DatabasePage.ID then begin
    if WizardIsComponentSelected('api\newdb') then Result := not FileExists(DatabasePage.Values[0])
    else Result := FileExists(DatabasePage.Values[0]);
  end;
  if CurPageID = UserPage.ID then
    Result := ValidCredential(UserPage.Values[0]) and ValidCredential(UserPage.Values[1]) and (UserPage.Values[1] = UserPage.Values[2]);
  if CurPageID = BackupPage.ID then Result := Length(Trim(BackupPage.Values[0])) > 3;
  if CurPageID = PrintAgentPage.ID then
    Result := ValidHttpsUrl(PrintAgentPage.Values[0]) and (Length(Trim(PrintAgentPage.Values[1])) > 0) and (Length(Trim(PrintAgentPage.Values[2])) > 0);
  if not Result then MsgBox('Revise la seleccion: el puerto debe estar entre 1 y 65535; base nueva no puede reemplazar un archivo existente; API sin base nueva requiere una base existente, la carpeta de respaldo debe ser valida, las claves deben coincidir y el agente requiere URL HTTPS, impresora y token.', mbError, MB_OK);
end;

function RunPrerequisite(Name, Arguments: String): String;
var ResultCode: Integer;
begin
  Result := '';
  ExtractTemporaryFile(Name);
  if not Exec(ExpandConstant('{tmp}\') + Name, Arguments, '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    Result := 'No se pudo iniciar el prerrequisito ' + Name
  else if ResultCode = 3010 then RestartPending := True
  else if (ResultCode <> 0) and (ResultCode <> 1638) then
    Result := 'No se pudo instalar ' + Name + '. Codigo: ' + IntToStr(ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Release: Cardinal;
begin
  Result := '';
  WriteSelection;
  ExtractTemporaryFile('configure.ps1');
  if not Configure('Validate', False) then begin
    Result := 'La configuracion no es valida. Revise puerto, perfil Wi-Fi, URL, ruta de base, carpeta de respaldo, credenciales y datos del agente de impresion.';
    Exit;
  end;
  if IsDesktopSelected and
    (not RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) or (Release < 533320)) then
    Result := RunPrerequisite('net481.exe', '/q /norestart');
  if (Result = '') and IsDesktopSelected then
    Result := RunPrerequisite('vc_redist.x64.exe', '/install /quiet /norestart');
  if (Result = '') and not Configure('Stop', False) then
    Result := 'No se pudo preparar la API: revise si ya existe otra instalacion o si el puerto ' + PortPage.Values[0] + ' esta ocupado.';
  NeedsRestart := RestartPending;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    if not Configure('Install', True) then
      RaiseException('No se pudo configurar CarWash. Los datos existentes no se eliminan. Revise la instalacion antes de iniciar la aplicacion.');
end;

function NeedRestart: Boolean;
begin
  Result := RestartPending;
end;

function InitializeUninstall: Boolean;
begin
  Result := MsgBox('Desinstalar CarWash eliminara PERMANENTEMENTE su base de datos, configuracion y archivos locales de todos los usuarios. Las copias de la carpeta externa de respaldo se conservan. Haga un respaldo FUERA de las carpetas CarWash antes de continuar. Desea eliminar todo CarWash?',
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then begin
    if not FileExists(ExpandConstant('{app}\uninstall.ps1')) then
      RaiseException('Falta el script de limpieza. Reinstale esta version antes de desinstalar.');
    if not Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
      '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\uninstall.ps1') +
      '" -InstallDir "' + ExpandConstant('{app}') + '"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
      RaiseException('No se pudo completar la limpieza de CarWash. Revise permisos, archivos en uso u otras instalaciones. Detalle: "' +
        ExpandConstant('{app}\uninstall.log') + '". No se declara una desinstalacion completa.');
  end;
end;