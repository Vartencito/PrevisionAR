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

[Setup]
; Identificador fijo: NUNCA cambiarlo. Gracias a él, instalar una versión nueva encima actualiza en lugar de duplicar.
AppId={{EE8C476C-6DEF-4BAC-8A55-335B8843511B}
AppName=Previsión AR
AppVersion={#Version}
AppVerName=Previsión AR {#Version}
AppPublisher=Proyecto Previsión AR (software libre)
AppPublisherURL=https://github.com/Vartencito/PrevisionAR
; Por usuario y sin administrador.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\PrevisionAR
DisableProgramGroupPage=yes
DisableDirPage=yes
UninstallDisplayName=Previsión AR
UninstallDisplayIcon={app}\PrevisionAR.Web.exe
; Si el programa está abierto, el instalador pide cerrarlo antes de reemplazarlo.
CloseApplications=yes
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
Filename: "{app}\PrevisionAR.Web.exe"; Description: "Abrir Previsión AR"; Flags: nowait postinstall skipifsilent

; Sin sección [UninstallDelete]: el desinstalador borra solo lo que instaló. Los casos solo se borran con la pregunta de abajo.

[Code]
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
