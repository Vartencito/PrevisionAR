; Instalador de Previsión AR para Windows (ADR 0013). Lo compila Inno Setup 6 en GitHub Actions (release.yml):
;   iscc /DVersion=0.4.0 /DOrigen=<carpeta de dotnet publish> instalador\PrevisionAR.iss
; Instala por usuario, sin pedir administrador, en %LOCALAPPDATA%\Programs\PrevisionAR. Los casos viven en OTRA carpeta,
; %LOCALAPPDATA%\PrevisionAR (ADR 0012): instalar, actualizar o desinstalar nunca los toca, salvo que el abogado
; elija borrarlos en la pregunta final de la desinstalación ("No" por defecto; en una desinstalación silenciosa, nunca).
; Este archivo está en UTF-8 con BOM: Inno Setup lo necesita para leer bien los acentos.

#ifndef Version
  #define Version "0.0.0-local"
#endif
#ifndef Origen
  #define Origen "..\publicar\PrevisionAR"
#endif

; Tiene que coincidir con CarpetaDeDatos.NombreDeLaCarpeta de la Web (lo controla InstaladorTests).
#define CarpetaDeDatos "PrevisionAR"
; Tienen que coincidir con CopiaUnica.MutexDelPrograma y CopiaUnica.MutexDelInstalador de la Web (ADR 0028).
#define MutexDelPrograma "Local\PrevisionAR-programa"
#define MutexDelInstalador "PrevisionAR-instalador"
; Tiene que coincidir con Actualizador.MarcaParaReabrir.
#define MarcaParaReabrir "reabrir"

[Setup]
; Ícono del instalador y del desinstalador: el mismo del programa (src/PrevisionAR.Web/icono.ico).
SetupIconFile=..\src\PrevisionAR.Web\icono.ico
; Identificador fijo: NUNCA cambiarlo. Gracias a él, instalar una versión nueva encima actualiza en lugar de duplicar.
AppId={{EE8C476C-6DEF-4BAC-8A55-335B8843511B}
AppName=Previsión AR
AppVersion={#Version}
AppVerName=Previsión AR {#Version}
AppPublisher=Proyecto Previsión AR (software libre)
AppPublisherURL=https://github.com/Vartencito/PrevisionAR
; Datos del archivo (clic derecho → Propiedades → Detalles). La firma de SignPath exige que el nombre del producto sea
; siempre el mismo (ADR 0021). Va como texto: en los PR la versión es "0.0.0-prueba.N", que no es solo números.
VersionInfoProductName=Previsión AR
VersionInfoProductTextVersion={#Version}
; Por usuario y sin administrador.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\PrevisionAR
DisableProgramGroupPage=yes
DisableDirPage=yes
UninstallDisplayName=Previsión AR
UninstallDisplayIcon={app}\PrevisionAR.Web.exe
; Si el programa está abierto, el instalador pide cerrarlo antes de reemplazarlo (en la actualización silenciosa lo
; cierra solo, con /CLOSEAPPLICATIONS). "force" porque desde el ADR 0028 el programa no tiene ventana y Windows no
; puede pedirle que se cierre con amabilidad. En la actualización silenciosa, antes espera a que se cierre solo
; (PrepareToInstall, abajo).
CloseApplications=force
; Nunca dos instaladores a la vez (por ejemplo, la actualización al cerrar y una instalación a mano). El programa
; también lo mira: si se abre mientras se instala, espera y abre la versión nueva (ADR 0028).
SetupMutex={#MutexDelInstalador}
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputBaseFilename=PrevisionAR-v{#Version}-instalador-windows
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile={#Origen}\LICENSE

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"

[Files]
; Exactamente lo mismo que va en el .zip: el programa autocontenido (con la biblioteca de SQLite, e_sqlite3.dll),
; wwwroot, la configuración, LEEME.md y LICENSE.
Source: "{#Origen}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\Previsión AR"; Filename: "{app}\PrevisionAR.Web.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Previsión AR"; Filename: "{app}\PrevisionAR.Web.exe"; WorkingDir: "{app}"; Tasks: escritorio

[Run]
; --ReabiertoPorElInstalador: el programa arranca mientras el instalador todavía corre; con esa marca no se queda
; esperando a que termine la instalación (ADR 0028, decisión 2).
Filename: "{app}\PrevisionAR.Web.exe"; Parameters: "--ReabiertoPorElInstalador=true"; Description: "Abrir Previsión AR"; Flags: nowait postinstall skipifsilent
; "Instalar ahora" de las actualizaciones automáticas (ADR 0015): la instalación es silenciosa y vuelve a abrir el programa.
; También si alguien intentó abrir el programa durante la instalación (dejó la marca "reabrir", ADR 0028).
Filename: "{app}\PrevisionAR.Web.exe"; Parameters: "--ReabiertoPorElInstalador=true"; Flags: nowait; Check: AbrirAlTerminar or ReabrirPedido

; Sin sección [UninstallDelete]: el desinstalador borra solo lo que instaló. Los casos solo se borran con la pregunta de abajo.

[Code]
// --- Actualizaciones automáticas (ADR 0015) ---
// La casilla escribe preferencias.json en la carpeta de datos, con el MISMO texto que escribe el programa
// (PreferenciasDelPrograma.Texto; lo controla InstaladorTests). Reglas:
// - Con ventanas: la casilla arranca con lo ya elegido (en el programa o al instalar antes); si no hay nada, marcada.
// - Silenciosa con el archivo ya creado (la que lanza la propia actualización): no lo toca.
// - Silenciosa sin archivo (un técnico instalando en varias PC): activadas, salvo /ACTUALIZACIONES=no.
var
  PaginaDeActualizaciones: TInputOptionWizardPage;

function RutaDePreferencias: String;
begin
  Result := ExpandConstant('{localappdata}\{#CarpetaDeDatos}\preferencias.json');
end;

function TextoDePreferencias(Activadas: Boolean): String;
begin
  if Activadas then
    Result := '{"actualizacionesAutomaticas": true}'
  else
    Result := '{"actualizacionesAutomaticas": false}';
end;

function ActualizacionesYaElegidas: Boolean;
var
  Contenido: AnsiString;
begin
  Result := True;
  if LoadStringFromFile(RutaDePreferencias, Contenido) then
    Result := Pos('false', String(Contenido)) = 0;
end;

procedure GuardarPreferencias(Activadas: Boolean);
begin
  ForceDirectories(ExtractFileDir(RutaDePreferencias));
  SaveStringToFile(RutaDePreferencias, TextoDePreferencias(Activadas), False);
end;

// --- Esperar a que el programa se cierre (ADR 0028) ---
// La actualización silenciosa la lanza el programa al cerrarse o al arrancar, y el proceso tarda unos segundos en
// terminar; además el abogado puede volver a abrirlo mientras tanto. Antes de copiar nada, se espera hasta 60 segundos
// a que no quede ninguna copia abierta (las que se abren durante la instalación salen solas). Si sigue abierta, se
// cancela antes de tocar ningún archivo: el abogado lo está usando y no se le cierra; la actualización queda pendiente
// para el próximo cierre. Con ventanas no se espera: el instalador muestra qué está abierto y lo cierra (force).
const
  EsperaMaximaEnMedioSegundos = 120;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Esperas: Integer;
begin
  Result := '';
  if not WizardSilent then
    Exit;

  Esperas := 0;
  while CheckForMutexes('{#MutexDelPrograma}') and (Esperas < EsperaMaximaEnMedioSegundos) do
  begin
    Sleep(500);
    Esperas := Esperas + 1;
  end;

  if Esperas > 0 then
    Log(Format('Se esperó %d medios segundos a que se cerrara Previsión AR.', [Esperas]));
  if CheckForMutexes('{#MutexDelPrograma}') then
    Result := 'Previsión AR está abierto: la actualización se instalará la próxima vez que lo cierre.';
end;

// La copia que se abrió durante la instalación dejó esta marca y se cerró (ADR 0028, decisión 2).
function ReabrirPedido: Boolean;
var
  Marca: String;
begin
  Marca := ExpandConstant('{localappdata}\{#CarpetaDeDatos}\actualizacion\{#MarcaParaReabrir}');
  Result := FileExists(Marca);
  if Result then
    DeleteFile(Marca);
end;

function AbrirAlTerminar: Boolean;
begin
  Result := Pos('/ABRIRALTERMINAR', UpperCase(GetCmdTail)) > 0;
end;

procedure InitializeWizard;
begin
  PaginaDeActualizaciones := CreateInputOptionPage(wpSelectTasks,
    'Actualizaciones automáticas', '¿Quiere que el programa se actualice solo?',
    'El programa funciona sin internet. Si marca esta casilla, usará internet solo para esto: al abrirse, consulta en ' +
    'GitHub si hay una versión nueva y la instala cuando usted lo cierra. No envía datos de sus casos ni de su ' +
    'computadora. Puede cambiarlo después en Configuración. Aparte de esto, solo usa internet si usted envía un ' +
    'reporte desde "Reportar un problema" o si elige leer los PDF escaneados con un proveedor en internet (opción C, ' +
    'que le pide permiso antes de cada envío).',
    False, False);
  PaginaDeActualizaciones.Add('Actualizaciones automáticas');
  PaginaDeActualizaciones.Values[0] := ActualizacionesYaElegidas;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep <> ssPostInstall then
    Exit;

  if not WizardSilent then
    GuardarPreferencias(PaginaDeActualizaciones.Values[0])
  else if not FileExists(RutaDePreferencias) then
    GuardarPreferencias(Lowercase(ExpandConstant('{param:ACTUALIZACIONES|si}')) <> 'no');
end;

// --- Desinstalación ---
// Después de desinstalar, ofrece borrar los casos guardados en esta PC. "No" es el botón por defecto y en una
// desinstalación silenciosa (la que usaría un técnico) no se pregunta ni se borra nada. Borra la carpeta de datos
// habitual entera (casos.db y las bases "-antes-de-restaurar"); una base en otra carpeta (--CarpetaDeDatos) no se toca.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Carpeta: String;
begin
  if CurUninstallStep <> usPostUninstall then
    Exit;

  Carpeta := ExpandConstant('{localappdata}\{#CarpetaDeDatos}');
  if UninstallSilent or not DirExists(Carpeta) then
    Exit;

  if MsgBox('¿Borrar también los casos guardados en esta PC?' + #13#10#13#10 +
    'Esta acción no se puede deshacer. Si no hizo una copia de seguridad, elija No.',
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    DelTree(Carpeta, True, True, True);
end;
