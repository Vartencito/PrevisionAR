# 0013 — Instalador para Windows

- **Estado:** Aceptada por el responsable el 05/12/2026 ("hagamos un instalador de windows y base ligera con sqlite para que todo se guarde en la computadora de la persona"), con todas las recomendaciones de este ADR
- **Fecha:** 2026-12-05
- **Issue:** #37 (versión v0.4, "Distribución y beta" en `docs/plan-del-proyecto.md`) · relacionado con #36 (SQLite, ADR 0012)
- **Amplía:** ADR 0009 (el `.zip` autocontenido sigue publicándose)
- **Reemplazada en parte por:** ADR 0015 (05/12/2026), en la decisión 4: el programa instalado **sí** se actualiza solo si el abogado deja activada la casilla "Actualizaciones automáticas". El resto de este ADR sigue vigente

## Contexto

Hoy el abogado descarga un `.zip`, lo extrae y hace doble clic en `PrevisionAR.Web.exe` (ADR 0009). Funciona, pero no hay acceso directo en el menú Inicio, actualizar es extraer otro zip encima y es fácil abrir el programa desde adentro del zip (sale la pantalla sin formato). Para la beta con abogados (v0.4) el responsable pidió un instalador.

Condiciones:

- **Sin firma comercial** (cuesta dinero todos los años). Windows SmartScreen va a avisar "editor desconocido", como hoy con el `.exe`.
- **Sin permisos de administrador**, si se puede: en muchos estudios el abogado no es administrador de su PC.
- Se arma solo en GitHub Actions desde `release.yml`, al subir una etiqueta `v*`. Nunca a mano.
- Acceso directo, desinstalación desde "Agregar o quitar programas", y **la desinstalación no borra los casos guardados sin preguntar** (base de ADR 0012 en `%LOCALAPPDATA%\PrevisionAR`).
- El `.zip` actual sigue publicándose.
- El motor no cambia (regla 3). Ningún paquete nuevo en el código.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| App local segura (empaquetado para Windows) | Ya está hecho | `Program.cs` escucha solo en `127.0.0.1`, sin HTTPS (ADR 0009). El instalador no cambia eso. |
| Capa de datos, capa de aplicación, dependencias del motor | No | El instalador es una herramienta de armado, fuera del código de la aplicación. |

Conclusión: no cambia la arquitectura del código. Se agrega un script de instalador, cambios en `release.yml` y la guía.

## Decisión 1 — Con qué herramienta

| Opción | Pros | Contras |
|--------|------|---------|
| **Inno Setup** (recomendada) | Gratis y de código abierto, muy usada desde hace más de veinte años. Instala **por usuario sin administrador** (`PrivilegesRequired=lowest`). Acceso directo, desinstalador y entrada en "Agregar o quitar programas" con pocas líneas. Permite preguntar al desinstalar si se borran los datos, con "No" por defecto. Un solo archivo de script, legible. Se instala en el runner de Windows de GitHub con una línea. | Necesita un runner de Windows (o Wine). Su lenguaje de script (Pascal) es poco común, aunque acá se usa en unas veinte líneas. Sin actualización automática (ver decisión 4). |
| WiX Toolset (MSI) | Formato MSI "oficial", útil si un área de sistemas instala en muchas PC. Se arma con el SDK de .NET. | Mucho más complejo (XML extenso). Instalar por usuario y preguntar al desinstalar exige acciones personalizadas. Las versiones recientes cambiaron sus condiciones de licencia para algunos usuarios: habría que revisarlas. |
| MSIX | Formato moderno de Microsoft, actualizaciones limpias. | **Exige firma con un certificado de confianza**: sin firma comercial no se instala sin pasos técnicos (modo desarrollador o importar un certificado). Descartada. |
| Velopack | Instala por usuario y trae actualización automática. | Suma un paquete NuGet al código de la Web. La actualización automática **sale a internet**, lo que cambia la promesa de privacidad ("no usa internet"). Instala en `%LOCALAPPDATA%\<nombre>`: si el nombre fuera `PrevisionAR`, la desinstalación **borraría la carpeta de los casos**. |

**Recomendación: Inno Setup 6**, con la versión fija en el workflow (para que el armado sea repetible).

## Decisión 2 — Cómo instala

- **Por usuario, sin administrador:** `PrivilegesRequired=lowest`. Carpeta del programa: `%LOCALAPPDATA%\Programs\PrevisionAR` (la que usan los instaladores por usuario, como VS Code). **Nunca** la carpeta de datos `%LOCALAPPDATA%\PrevisionAR` (ADR 0012): son carpetas distintas y un test lo controla.
- **Qué instala:** exactamente la salida de `dotnet publish` que hoy va en el zip (el `.exe` autocontenido, `wwwroot`, la biblioteca nativa de SQLite y `appsettings.json`), más `LEEME.md` y `LICENSE`. Sin .NET aparte.
- **Accesos directos:** en el menú Inicio ("Previsión AR") siempre, y en el escritorio si el abogado marca la casilla (marcada por defecto). Apuntan al `.exe`; `Program.cs` ya usa la carpeta del programa como raíz (`ContentRootPath`), así que funciona aunque el acceso directo tenga otra carpeta de inicio.
- **Al terminar:** casilla "Abrir Previsión AR".
- **Idioma:** instalador en español (Inno Setup trae la traducción).
- **Identificador fijo** (`AppId`, un GUID que nunca cambia): instalar una versión nueva encima **actualiza** en lugar de duplicar. Si el programa está abierto, el instalador pide cerrarlo.
- **Nombre del archivo:** `PrevisionAR-vX.Y.Z-instalador-windows.exe`.

## Decisión 3 — Desinstalación sin perder casos

- El desinstalador borra solo lo que instaló (la carpeta del programa y los accesos directos).
- Después pregunta: **"¿Borrar también los casos guardados en esta PC? Esta acción no se puede deshacer. Si no hizo una copia de seguridad, elija No."** Botón por defecto: **No**. Si elige Sí, borra `%LOCALAPPDATA%\PrevisionAR`.
- En una desinstalación silenciosa (sin ventanas, la que usaría un técnico) **nunca** se borran los casos.
- Así, desinstalar y volver a instalar (o pasar al zip) mantiene los casos.

**Pregunta para el responsable (privacidad):** ¿se ofrece borrar los casos al desinstalar (recomendado, con "No" por defecto), o nunca se ofrece y la guía explica cómo borrarlos a mano? Ofrecerlo ayuda a quien deja de usar el programa en una PC compartida; no ofrecerlo elimina el riesgo de un clic equivocado.

## Decisión 4 — Actualizaciones

> **Reemplazada por el ADR 0015 (Actualizaciones automáticas).** Lo que sigue es el texto original, que vale solo como historia y para la versión `.zip`.

**Sin actualización automática.** El programa no sale a internet (es parte de la promesa de privacidad de la guía). Para actualizar, el abogado descarga el instalador nuevo y lo ejecuta: reemplaza el programa y conserva los casos. Un aviso de "hay versión nueva" exigiría consultar GitHub desde el programa: si se pide, va a un ADR aparte, con aprobación del responsable.

## Decisión 5 — Firma y verificación

- **Sin firma de código.** La guía explica el aviso de SmartScreen para el instalador (igual que hoy para el `.exe`).
- Se publica un archivo **`SHA256SUMS.txt`** con la huella de cada descarga (zip e instalador). Cuesta una línea en el workflow y permite que un técnico compruebe que el archivo es el publicado.
- Firmar más adelante (por ejemplo con un programa gratuito de firma para proyectos libres) se evalúa si SmartScreen resulta un obstáculo real en la beta.

## Decisión 6 — Cómo se arma en GitHub Actions

`release.yml` pasa de un trabajo a tres. El primero es el actual, casi sin cambios:

| Trabajo | Corre en | Qué hace |
|---------|----------|----------|
| `publicar` | Ubuntu (como hoy) | Tests, `dotnet publish` autocontenido y el `.zip`. Sube la carpeta publicada y el zip como artefactos del workflow. |
| `instalador` | Windows | Baja la carpeta publicada, instala Inno Setup con versión fija, compila `instalador/PrevisionAR.iss` pasándole la versión de la etiqueta y **prueba el instalador** (abajo). Sube el `.exe` del instalador como artefacto. |
| `crear-version` | Ubuntu | Baja el zip y el instalador, calcula `SHA256SUMS.txt` y crea la versión en GitHub Releases con los tres archivos (versión preliminar hasta la v0.6.1; desde el 14/12/2026, la versión principal, salvo las etiquetas con sufijo). |

Por qué tres trabajos: si falla el instalador, **no se publica nada a medias** y el zip sigue saliendo del mismo armado que hoy. El permiso `contents: write` queda solo en `crear-version`.

Se suma `workflow_dispatch` (ejecutar a mano desde GitHub), que arma y prueba sin crear la versión, para revisar un cambio del instalador sin subir una etiqueta.

### Prueba automática del instalador (en el runner de Windows)

1. Instala en silencio (`/VERYSILENT /CURRENTUSER`).
2. Comprueba que existe `%LOCALAPPDATA%\Programs\PrevisionAR\PrevisionAR.Web.exe` y el acceso directo del menú Inicio.
3. Arranca el programa con `--AbrirNavegador=false` y comprueba que `http://127.0.0.1:5064` responde 200. Lo cierra.
4. Crea un archivo de prueba en `%LOCALAPPDATA%\PrevisionAR` (simula la base), desinstala en silencio y comprueba que **la carpeta del programa ya no existe y el archivo de datos sigue ahí**.

## Dónde vive cada cosa

```
instalador/
  PrevisionAR.iss        NUEVO. Script de Inno Setup, con comentarios en español.
.github/workflows/
  release.yml            Tres trabajos (publicar, instalador, crear-version).
docs/guia-de-uso.md      "Instalar" con el instalador como opción principal y el zip como alternativa.
```

Fragmento de ejemplo del script (orientativo, no definitivo):

```
[Setup]
AppId={{GUID-FIJO-QUE-NUNCA-CAMBIA}
AppName=Previsión AR
AppVersion={#Version}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\PrevisionAR
DisableProgramGroupPage=yes
OutputBaseFilename=PrevisionAR-v{#Version}-instalador-windows

[Icons]
Name: "{userprograms}\Previsión AR"; Filename: "{app}\PrevisionAR.Web.exe"
Name: "{userdesktop}\Previsión AR"; Filename: "{app}\PrevisionAR.Web.exe"; Tasks: escritorio
```

La pregunta de la desinstalación va en la sección `[Code]` (unas veinte líneas), y solo se ejecuta si la desinstalación no es silenciosa.

## Cómo se prueba

- **Prueba automática del instalador** en el workflow (arriba): instalar, abrir, desinstalar y conservar datos.
- **Tests del script** en `tests/PrevisionAR.Web.Tests/Arquitectura/InstaladorTests.cs` (leen el texto del `.iss`, como los tests actuales que leen el código):
  - contiene `PrivilegesRequired=lowest` (sin administrador);
  - `DefaultDirName` no es la carpeta de datos ni la contiene;
  - la sección `[UninstallDelete]` no menciona la carpeta de datos (el borrado de casos solo puede pasar por la pregunta);
  - el nombre de la carpeta de datos del `.iss` coincide con la constante de la Web (ADR 0012), para que no se desincronicen.
- **Tests de arquitectura del motor:** sin cambios; `Motor_Referencias_SoloUsaEnsambladosDelFramework` sigue en verde (el instalador no toca el código).
- **Prueba manual del responsable** (en una PC con Windows o en "Windows Sandbox"): descargar el instalador de la versión, ejecutarlo sin ser administrador, abrir desde el menú Inicio, guardar un caso, instalar encima la misma versión (el caso sigue), desinstalar eligiendo "No" y reinstalar (el caso sigue).

## Plan de implementación (PR chicos)

Puede hacerse antes o después del ADR 0012; si va antes, la carpeta de datos se fija igual (`PrevisionAR`) para que la pregunta de la desinstalación ya sea correcta.

**PR 1 — Script del instalador y tests del script** (tamaño S)
- `instalador/PrevisionAR.iss`, `InstaladorTests.cs`, `CLAUDE.md` (estructura) y `docs/roadmap-tecnico.md`.
- Criterios: (1) tests del script en verde; (2) el motor y la Web no cambian.

**PR 2 — Armado en `release.yml`** (tamaño M)
- Tres trabajos, `workflow_dispatch`, prueba automática del instalador y `SHA256SUMS.txt`.
- Criterios: (1) una ejecución manual del workflow termina en verde con el instalador y el zip como artefactos; (2) la prueba automática confirma instalar, responder en `127.0.0.1:5064`, desinstalar y conservar el archivo de datos; (3) el zip tiene el mismo contenido que antes (más la biblioteca de SQLite si ya entró el ADR 0012).

**PR 3 — Guía de uso** (tamaño S)
- "Instalar" con el instalador (SmartScreen, menú Inicio, actualizar, desinstalar y qué pasa con los casos); el zip como alternativa "sin instalar".
- Criterio: el responsable sigue la guía en una PC con Windows sin ayuda.

## Consecuencias

- Instalar y actualizar se parece a cualquier programa de Windows, sin pedir administrador.
- Cada versión publica tres archivos: instalador, zip y huellas.
- El workflow de publicación tarda más (un runner de Windows) y depende de bajar Inno Setup.
- Sigue el aviso de SmartScreen; se reevalúa la firma con lo que digan los abogados de la beta.
- La ventana negra del programa sigue (cerrarla es salir). Ocultarla requiere un ícono junto al reloj para salir: fuera de este ADR, se evalúa si los abogados lo piden.

## Decisiones del responsable (05/12/2026)

Aceptó todas las recomendaciones:

1. Inno Setup.
2. Al desinstalar se ofrece borrar los casos, con "No" por defecto (en desinstalación silenciosa, nunca).
3. Sin actualización automática. (Reemplazado el 05/12/2026 por el ADR 0015.)
4. Sin firma en la beta, con `SHA256SUMS.txt`.
5. Los criterios de este ADR son los del issue #37.
