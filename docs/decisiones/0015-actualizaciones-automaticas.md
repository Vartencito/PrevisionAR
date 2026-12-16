# 0015 — Actualizaciones automáticas

- **Estado:** Aceptada. El responsable decidió el mecanismo, qué versiones llegan y la casilla marcada por defecto, y el 05/12/2026 respondió todo lo pendiente (ver "Respuestas del responsable"). El resto lo aprueba la IA por delegación (ADR 0010)
- **Fecha:** 2026-12-05
- **Issue:** #67 (versión v0.4, "Distribución y beta")
- **Reemplaza en parte:** ADR 0013, decisión 4 ("Sin actualización automática"). El resto del ADR 0013 sigue vigente: el instalador de Inno Setup es justamente lo que se descarga e instala
- **Relacionados:** ADR 0009 (app solo en `127.0.0.1`), ADR 0012 (base SQLite y sus migraciones), ADR 0010 (revisiones delegadas)

## Contexto

Pedido del responsable (05/12/2026): una casilla **"Actualizaciones automáticas"** en el instalador, que después se pueda cambiar dentro del programa. Al abrir el programa, si está activada, se fija si hay una versión nueva y la instala, para que las correcciones lleguen rápido a los abogados (cerrar el ciclo CI/CD). Tiene que poder desactivarse sin problemas.

Hoy (ADR 0013, decisión 4) el programa **no sale a internet** y la guía lo promete. Este ADR cambia esa promesa: por eso el texto nuevo de la guía es parte de la decisión.

### Decisiones ya tomadas por el responsable

1. **Mecanismo:** el programa consulta GitHub Releases del repositorio `Vartencito/PrevisionAR`, baja el instalador de Inno Setup que ya arma `release.yml`, comprueba su huella contra `SHA256SUMS.txt` y lo instala en silencio. Sin Docker ni permisos de administrador.
2. **Qué llega:** solo versiones publicadas con una etiqueta `v*`, que sube el responsable. Nunca cada cambio de `main`.
3. **Casilla marcada por defecto.** La guía y el instalador explican que solo consulta GitHub (no envía datos de casos) y que se puede desactivar.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| App local segura | Sigue igual | La app sigue escuchando **solo** en `127.0.0.1`. Lo nuevo es una conexión **saliente**, no entrante. |
| Acceso a internet (fila nueva) | **Sí** | Es la primera funcionalidad que sale a internet. Se agrega la fila a la tabla de disparadores con su regla: una sola clase habla con la red, con una lista fija de servidores y sin datos de casos. |
| Capa de aplicación (casos de uso con varios pasos) | No | Consultar, descargar, verificar e instalar son pasos de **mantenimiento del programa**, no un caso de uso del dominio previsional. Viven en una carpeta de la Web, como `Guardado/`. Se reevalúa con una segunda interfaz. |
| Dependencias nuevas | No | `HttpClient`, `System.Text.Json`, `SHA256` y `BackgroundService` vienen con .NET. Ningún paquete nuevo. |
| Motor | No | El motor no cambia (regla 3). |

## Decisión 1 — Dónde se guarda la preferencia

El instalador la escribe (casilla) y el programa la lee y la cambia (pantalla "Configuración").

| Opción | Pros | Contras |
|--------|------|---------|
| **A. Archivo `preferencias.json` en la carpeta de datos** `%LOCALAPPDATA%\PrevisionAR` (recomendada) | Un solo lugar para todo lo que el programa escribe (casos y preferencias), ya conocido y controlado por tests. Se lee con `System.Text.Json` y se prueba en Linux (CI) igual que en Windows. Respeta `--CarpetaDeDatos` (los tests y un uso portátil). Auditable: un técnico abre el archivo y ve la preferencia. Inno Setup lo escribe con `SaveStringToFile` en pocas líneas. | Si el abogado elige "borrar los casos" al desinstalar, también se borra la preferencia (al reinstalar vuelve a elegir, así que no es un problema). El instalador tiene que leer el valor anterior para no pisarlo (ver abajo). |
| B. Registro de Windows (`HKCU\Software\PrevisionAR`) | Lugar "clásico" de Windows. Inno Setup lo escribe con una línea (`[Registry]`). Un área de sistemas podría fijarlo para todas las PC. | `Microsoft.Win32.Registry` solo existe en Windows: los analizadores avisan (CA1416) y no se puede probar en el CI de Linux sin otra abstracción. Invisible para el abogado y difícil de auditar. Deja un segundo lugar con datos del programa fuera de la carpeta conocida. |

**Recomendación: A.** El código que escribe el archivo vive en `Guardado/PreferenciasDelPrograma.cs`, así se mantiene la regla "`Guardado/` es lo que escribe datos en disco".

Formato fijo (el instalador y la app escriben exactamente este texto):

```json
{"actualizacionesAutomaticas": true}
```

Reglas:

| Situación | Qué hace |
|-----------|----------|
| Instalación con ventanas (el abogado ve la casilla) | Si ya existe el archivo, la casilla arranca con **el valor guardado** (el que el abogado haya elegido dentro del programa); si no existe, **marcada**. Escribe lo que el abogado deje. Hay que anular la memoria propia de Inno Setup (`UsePreviousTasks`), que si no mostraría lo elegido en la instalación anterior y no lo cambiado en el programa |
| Instalación silenciosa con archivo existente (la que lanza la propia actualización) | **No toca el archivo** |
| Instalación silenciosa sin archivo (un técnico instalando en varias PC) | Escribe `true`, salvo que se pase `/ACTUALIZACIONES=no`. Ojo: así queda activada la red sin que el abogado vea la casilla (incluido en la pregunta 1) |
| Archivo que no existe al abrir el programa (borrado a mano) o que no se puede leer | **Desactivadas** (confirmado por el responsable) y el archivo dañado no se pisa. La pantalla "Configuración" lo muestra y deja activarlas. Criterio: el programa sale a internet solo con una elección registrada |
| Versión `.zip` | No consulta nunca (decisión 2); la pantalla lo explica |

## Decisión 2 — Cuándo y cómo consulta

- **Solo** cuando se cumplen todas: (1) no es desarrollo (`dotnet run`); (2) el programa corre desde la carpeta del instalador (`%LOCALAPPDATA%\Programs\PrevisionAR`, fija en el `.iss` con `DisableDirPage=yes`); (3) la versión actual es una versión publicada `X.Y.Z` (no `0.0.0-prueba.N` del CI ni `desconocida`); (4) la preferencia está activada.
- **Versión `.zip`: no consulta.** No tiene instalador que reemplazar (el instalador pondría una segunda copia en otra carpeta) y quien elige el zip suele querer "nada instalado y nada que salga a internet". La detección es una comparación de rutas pura, sin leer el disco. (Ver pregunta 2.)
- **En segundo plano**, con un `BackgroundService` que empieza **30 segundos después** de que el programa arrancó. El inicio y la apertura del navegador no esperan nada.
- **Con el programa abierto (agregado el 14/12/2026):** desde el ADR 0028 el abogado deja el programa abierto y el segundo doble clic solo abre otra pestaña, así que una consulta por arranque no alcanzaba: el responsable abrió el programa y no recibió la v0.6.5, publicada media hora después de que la copia abierta consultara. Ahora, después de "sin novedades" o de un fallo sin aviso, se vuelve a consultar **al abrir una pestaña** si pasaron **10 minutos** desde la última consulta, y **cada 6 horas** aunque no se abra ninguna. Como máximo son 6 consultas por hora, debajo del límite de GitHub. Una versión pendiente, una huella distinta o las actualizaciones apagadas no se vuelven a consultar. Un fallo de la descarga (por ejemplo, el instalador cortado por tiempo) sí se reintenta, y cada intento baja el instalador completo de nuevo. Si el abogado vuelve a activar la casilla con el programa abierto, se consulta en ese momento.
- **Al arrancar, una consulta sin reintentos.** Si falla, se vuelve a intentar la próxima vez que se abra el programa. No hace falta guardar "última consulta": la API de GitHub sin cuenta permite 60 consultas por hora por dirección IP, de sobra para un estudio aunque varios abogados abran el programa seguido. Si GitHub responde "límite alcanzado" (403/429), se toma como "sin novedades".
- **Tiempos máximos:** 10 segundos para la consulta de versiones y para `SHA256SUMS.txt`; 10 minutos para el instalador (pesa decenas de MB). Al cerrar el programa se cancela lo que esté en curso y se borra la descarga parcial.
- **Consulta:** `GET https://api.github.com/repos/Vartencito/PrevisionAR/releases?per_page=20`. No sirve `releases/latest` porque excluye las versiones preliminares, y hoy todas lo son.

## Decisión 3 — Qué versión toma

| Regla | Por qué |
|-------|---------|
| Solo etiquetas con forma exacta `vX.Y.Z` (números) | Son las que publica el responsable para los abogados |
| **Se ignora la marca "versión preliminar" de GitHub** | Hasta la v0.6.1 `release.yml` publicaba todas con `--prerelease`; desde el 14/12/2026 cada versión nueva queda como la principal (`--latest`, decisión del responsable), salvo las del canal de prueba (con sufijo). Igual se sigue ignorando la marca, para no dejar afuera las viejas |
| **Se ignoran las etiquetas con sufijo** (`v0.5.0-rc.1`, `v0.5.0-beta.2`) | Le da al responsable un "canal de prueba": publica una versión con sufijo, la prueba él o un abogado a mano, y recién con `vX.Y.Z` llega a todos. `release.yml` no cambia |
| Solo una versión **estrictamente mayor** que la actual, comparando los tres números (0.10.0 > 0.9.9) | **Nunca vuelve atrás** (ver decisión 7: una versión vieja no abre una base nueva) |
| La versión tiene que traer `PrevisionAR-vX.Y.Z-instalador-windows.exe` y `SHA256SUMS.txt` | Si falta alguno, se salta esa versión y se mira la siguiente mayor que la actual |
| Entre las que cumplen, la mayor | Saltar de 0.4.0 a 0.4.3 directo: cada instalador es completo |

Si el responsable publica una versión con un error, la forma de arreglarlo es **publicar otra mayor** con la corrección (no hay "volver atrás" automático). Borrar la versión rota en GitHub frena que siga llegando a quien todavía no la tomó.

## Decisión 4 — Cómo instala sin romper la sesión del abogado

El programa no puede reemplazar su propio `.exe` mientras corre.

| Opción | Pros | Contras |
|--------|------|---------|
| Instalar al arrancar, antes de abrir el navegador | Simple. | El abogado espera (descarga e instalación) justo cuando quiere trabajar. Si no hay internet o es lenta, el inicio se demora. |
| Instalar en el momento, apenas se descargó | La corrección llega antes. | Corta lo que el abogado está haciendo; puede perder datos sin guardar. |
| **Descargar en segundo plano e instalar al cerrar** (recomendada), con botón opcional **"Instalar ahora y volver a abrir"** | No interrumpe nunca. El abogado ve un aviso discreto y decide si quiere instalar ya. | Si el abogado no cierra el programa en días, la corrección espera. Más casos que probar (cierre, próximo inicio). |

**Cómo funciona la recomendada:**

1. Descarga y verifica (decisión 5) en `%LOCALAPPDATA%\PrevisionAR\actualizacion\`. Mientras descarga, el archivo se llama `.parcial`; recién con la huella correcta toma su nombre final. Ese archivo verificado es la "actualización pendiente".
2. Aviso discreto arriba de todas las pantallas: **"Hay una versión nueva (v0.4.1). Se instalará cuando cierre el programa."** con dos enlaces: **"Instalar ahora"** (pide confirmar: "Guarde sus casos antes. El programa se cerrará y volverá a abrirse en menos de un minuto.") y **"Qué cambió"** (abre la página de esa versión en GitHub).
3. **Al cerrar** (la ventana negra; desde el ADR 0028, el botón "Cerrar Previsión AR" o el cierre solo sin pestañas), el programa lanza el instalador pendiente, desacoplado, con `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /LOG="<carpeta de datos>\actualizacion\instalacion.log"` y termina. Inno Setup ya tiene `CloseApplications=yes`: espera a que se libere el `.exe` (Restart Manager) y lo reemplaza. **No vuelve a abrir** el programa: el abogado lo cerró a propósito.
4. **"Instalar ahora"**: igual, más `/ABRIRALTERMINAR`. En el `.iss`, una segunda línea en `[Run]` con `Check: AbrirAlTerminar` (lee ese parámetro) abre el programa al terminar, también en modo silencioso. El navegador muestra el aviso de reconexión de Blazor y el programa nuevo abre otra pestaña.
5. **Red de seguridad:** Windows da pocos segundos al cerrar la ventana de consola. Si al arrancar todavía hay una actualización pendiente verificada (el cierre no llegó a lanzarla), el programa la instala **en ese arranque**, antes de abrir el navegador, con el mensaje en la ventana negra "Instalando la versión v0.4.1, el programa se abrirá solo en unos segundos" y `/ABRIRALTERMINAR`. Es la única vez que el inicio se demora, y solo con un archivo ya descargado y verificado.
6. Al arrancar la versión nueva, se borra la carpeta `actualizacion\` (salvo el `.log` de la última instalación, para soporte).

Desactivar la casilla en "Configuración" **cancela la descarga en curso y borra la actualización pendiente**: no se instala nada al cerrar.

Detalle a confirmar en la prueba en Windows (PR 4): que en modo `/VERYSILENT` Inno Setup cierre el programa sin preguntar (si hiciera falta, `CloseApplications=force`).

## Decisión 5 — Seguridad de la cadena de suministro

### Lo que se hace desde la primera versión

- **Solo HTTPS y solo a una lista fija de servidores:** `api.github.com`, `github.com` y los de descarga de archivos de GitHub (`objects.githubusercontent.com`, `release-assets.githubusercontent.com`). Las redirecciones se siguen **a mano** (máximo 3) comprobando cada destino: si GitHub redirige a otro servidor o a `http`, no se descarga. Riesgo honesto: si GitHub cambia el servidor de descargas, las actualizaciones se frenan (sin instalar nada raro) hasta que se publique una versión con la lista corregida, que habría que instalar a mano. La pantalla y la consola lo muestran como "No se pudo comprobar si hay versiones nuevas".
- **Huella SHA256** del instalador contra la línea con su nombre exacto en `SHA256SUMS.txt` de la **misma versión**. Se calcula mientras se descarga; si no coincide, se borra y no se instala.
- **Tamaño máximo** (300 MB): si el archivo es más grande que lo que anuncia GitHub o que ese límite, se corta.
- Solo del repositorio `Vartencito/PrevisionAR` (constante en el código, no configurable).

### Lo que la huella protege y lo que no (explicado sin vueltas)

La huella publicada **en la misma versión** que el instalador **protege contra descargas cortadas o dañadas** y contra un cambio del archivo en el camino (que HTTPS ya hace muy difícil). **No protege contra una cuenta de GitHub comprometida:** quien pueda publicar una versión puede subir un instalador malicioso **y** su huella. Con las actualizaciones automáticas, ese instalador llegaría solo a todas las PC con la casilla activada, en horas. Hoy un ataque así también es posible (el abogado descarga a mano), pero más lento y con más chances de que alguien lo note.

Además: un archivo bajado por el programa no tiene la "marca de internet" de Windows, así que **SmartScreen no lo revisa**. Es lo que permite instalar en silencio, pero también saca una red de seguridad.

### Medidas para cerrar ese hueco

| Opción | Pros | Contras |
|--------|------|---------|
| **Proteger la cuenta y las etiquetas** (sin código) | Gratis, inmediato. Verificación en dos pasos (idealmente una llave de seguridad o *passkey*) en la cuenta del responsable, y una regla de GitHub que permita crear etiquetas `v*` solo a él. | No protege si se compromete esa misma cuenta. |
| **Firma de las huellas con una clave del responsable** (recomendada para después) | El responsable firma `SHA256SUMS.txt` en **su** PC con una clave privada que **no** está en GitHub y sube la firma (`SHA256SUMS.txt.sig`). El programa trae la clave pública adentro y verifica con **ECDSA P-256 de .NET** (`System.Security.Cryptography.ECDsa`), **sin paquete nuevo**. Para firmar alcanza `openssl` (viene con Git para Windows). Una cuenta de GitHub comprometida ya no alcanza. | Un paso manual por versión (un comando). El responsable tiene que **guardar la clave** (y una copia de respaldo): si la pierde, las PC dejan de aceptar actualizaciones automáticas hasta instalar a mano una versión con la clave nueva. Si la clave estuviera en los secretos de GitHub no serviría: la misma cuenta comprometida la usaría. |
| Firma de código del `.exe` (Authenticode; por ejemplo el programa gratuito de SignPath para proyectos libres) | Además saca el aviso de SmartScreen en la primera instalación. El programa puede exigir que el instalador esté firmado por ese certificado. | Trámite con un tercero, que firma desde el CI (si el CI queda comprometido, firma igual). Verificar desde .NET pide llamar a una función de Windows (`WinVerifyTrust`). Ya se evaluaba en ADR 0013, decisión 5. |
| minisign (formato de firma conocido) | Herramienta pensada para esto. | Para verificar dentro del programa hace falta un paquete de criptografía (Ed25519 no viene en .NET): dependencia nueva. |

**Recomendación:**

1. **Ya (antes de publicar la primera versión con actualizaciones):** proteger la cuenta y las etiquetas (pregunta 4).
2. ~~Firma de `SHA256SUMS.txt` con la clave del responsable.~~ **Descartada por el responsable** (05/12/2026): se mantiene la huella y la protección de la cuenta, que ya tiene hecha. Se puede reabrir con un ADR nuevo si la beta crece.

Cuando se active la firma, una versión con la clave pública adentro rechaza versiones sin firma válida. Las PC con versiones anteriores (solo huella) se actualizan una vez a la versión con firma y desde ahí quedan protegidas.

## Decisión 6 — Privacidad: qué se envía

- **Nada del caso ni del abogado.** La clase que habla con la red no puede ver casos: un test de arquitectura prohíbe que use `Casos/`, `Guardado/` (salvo las preferencias, que lee otra clase) o el motor.
- **Encabezados:** solo `User-Agent: PrevisionAR/0.4.1` (GitHub exige uno) y `Accept`. Sin cookies, sin cuenta, sin token, sin identificador de instalación.
- **Lo que GitHub (Microsoft) ve inevitablemente:** la dirección IP de la conexión, la hora y la versión del programa, como cuando alguien visita una página web.

**Texto nuevo de la guía (sección Privacidad), reemplaza "No usa internet ni manda datos a ningún servidor":**

> - El programa corre **solo en su computadora**. Sus casos nunca se envían a ningún servidor.
> - **Actualizaciones automáticas** (vienen activadas; se cambian en "Configuración" o al instalar): al abrir el programa, consulta la página de versiones del proyecto en GitHub y, si hay una versión nueva, la descarga y la instala cuando usted cierra el programa. Esa consulta solo dice "Previsión AR, versión X": GitHub ve la dirección de internet de su conexión, como cuando visita cualquier página, pero **no recibe nada de sus casos ni de su computadora**. Si las desactiva, el programa no usa internet para nada.
> - La versión `.zip` (sin instalar) no consulta nunca: se actualiza a mano.

**Texto de la casilla en el instalador** (con el pedido del responsable de aclarar que internet se usa solo para esto): "Actualizaciones automáticas. El programa funciona sin internet; si marca esta casilla, usará internet solo para esto: al abrirse, consulta en GitHub si hay una versión nueva y la instala cuando usted lo cierra. No envía datos de sus casos ni de su computadora. Puede cambiarlo después en Configuración."

El mismo aviso ("internet se usa solo para buscar versiones nuevas") aparece al lado de la casilla de la pantalla "Configuración".

El paso "Actualizar" de la guía también cambia: "Con las actualizaciones automáticas activadas, no tiene que hacer nada. Si las desactivó o usa el .zip, descargue el instalador de la versión nueva y ábralo: conserva sus casos."

## Decisión 7 — La base de casos y las versiones

- Una versión nueva **actualiza el esquema** de la base al arrancar, si cambió (ADR 0012, `Preparar()`, en una transacción).
- Una versión anterior **no puede abrir** una base más nueva (ADR 0012 lo detecta y avisa). Por eso **no hay "volver atrás" automático** y la decisión 3 nunca baja de versión.
- Con actualizaciones automáticas, la migración ocurre sin que el abogado lo elija. ~~Propuesta:~~ **Descartada por el responsable** (05/12/2026, no se hace): antes de migrar, `Preparar()` hace una copia `casos-antes-de-actualizar-v1.db` (con `VACUUM INTO`, como el respaldo) en la misma carpeta y conserva solo la última. Así, si una versión nueva tiene un problema con la base, hay de dónde recuperar. Es un cambio del ADR 0012 y toca manejo de datos (una copia más de los casos en la PC): ver pregunta 5.
- La guía explica: "Si una versión nueva le trae un problema, avísenos desde 'Reportar un problema' (ADR 0016). No instale una versión anterior encima: no podría abrir sus casos."

## Decisión 8 — Qué pasa si algo falla

| Falla | Qué hace | Qué ve el abogado |
|-------|----------|-------------------|
| Sin internet, tiempo agotado, GitHub caído o con límite | Nada; sigue con la versión actual | Nada en pantalla. En "Configuración": "Última comprobación: no se pudo (sin conexión)". Una línea en la ventana negra |
| Servidor fuera de la lista o `http` | No descarga | Igual que arriba |
| Huella que no coincide, o firma inválida (cuando exista) | Borra el archivo, no instala | Aviso discreto: "No se instaló la actualización porque el archivo descargado no coincide con el publicado. Se volverá a intentar la próxima vez." |
| Disco lleno o sin permiso en la carpeta de datos | Borra lo parcial | En "Configuración", con el motivo |
| El instalador falla al instalar | Inno Setup deja la versión anterior; el log queda en `actualizacion\instalacion.log` | Al próximo arranque, la versión sigue siendo la vieja: se reintenta una vez; si vuelve a fallar con el mismo archivo, se deja de intentar con esa versión y "Configuración" lo muestra |

Nunca se muestra una excepción técnica ni se bloquea el uso del programa por una actualización.

## Dónde vive cada cosa

```
src/PrevisionAR.Web/
  Actualizaciones/                 NUEVO
    VersionPublicada.cs            Puro. Lee "vX.Y.Z" y compara. Rechaza sufijos.
    HuellasPublicadas.cs           Puro. Lee SHA256SUMS.txt y busca la línea de un archivo.
    DecisionDeActualizacion.cs     Puro. Con la versión actual, el modo (desarrollo / zip / instalado), la preferencia
                                   y la lista de versiones, decide: no consultar, sin novedades o descargar tal versión.
    ModoDeEjecucion.cs             Puro. Desarrollo, zip o instalado, comparando rutas.
    ClienteDeGitHub.cs             LA ÚNICA clase de toda la solución que usa HttpClient. Lista de servidores, User-Agent,
                                   redirecciones a mano, tiempos y tamaño máximo.
    Actualizador.cs                BackgroundService: consulta, descarga, verifica, guarda el estado para la pantalla y
                                   lanza el instalador al cerrar (el delegado real con `Process.Start` se arma aquí;
                                   los tests le pasan uno falso). Único lugar fuera de Guardado/ que escribe en disco
                                   (solo en actualizacion\) y, con Program.cs, el único que inicia un proceso.
    EstadoDeLaActualizacion.cs     Record inmutable que lee la pantalla (sin novedades, descargando, pendiente, error).
  Guardado/
    PreferenciasDelPrograma.cs     NUEVO. Lee y escribe preferencias.json.
  Components/
    Layout/AvisoDeActualizacion.razor   NUEVO. Aviso discreto arriba.
    Pages/Configuracion.razor      NUEVO (/configuracion). Casilla, versión actual, última comprobación.
  Program.cs                       Registra Actualizador solo si DecisionDeActualizacion lo permite.
instalador/PrevisionAR.iss         Casilla, preferencias.json, UsePreviousTasks, /ACTUALIZACIONES, /ABRIRALTERMINAR.
.github/workflows/release.yml      Prueba de actualización silenciosa sobre el programa abierto.
docs/guia-de-uso.md                Privacidad, Actualizar y Configuración.
```

`CLAUDE.md` (sección Estructura y la línea de `Guardado/`) necesita una actualización para mencionar `Actualizaciones/`: la hace la IA en el PR 3, como cambio de documentación (no toca permisos).

Firmas de ejemplo (orientativas, no son código definitivo):

```csharp
/// <summary>Versión publicada "vX.Y.Z". Solo números: las etiquetas con sufijo no se distribuyen (ADR 0015, decisión 3).</summary>
public readonly record struct VersionPublicada(int Mayor, int Menor, int Parche) : IComparable<VersionPublicada>
{
    public static bool TryLeer(string etiquetaOVersion, out VersionPublicada version);
}

public static class HuellasPublicadas
{
    /// <summary>Huella (64 hex, minúsculas) del archivo con ese nombre exacto, o null si no está o está repetido.</summary>
    public static string? HuellaDe(string contenidoDeSha256Sums, string nombreDelArchivo);
}

public enum ModoDeEjecucion { Desarrollo, Zip, Instalado }

public abstract record DecisionDeActualizacion
{
    public sealed record NoConsultar(string Motivo) : DecisionDeActualizacion;
    public sealed record SinNovedades : DecisionDeActualizacion;
    public sealed record Descargar(VersionPublicada Version, Uri Instalador, Uri Huellas, long Tamaño) : DecisionDeActualizacion;

    public static DecisionDeActualizacion AntesDeConsultar(ModoDeEjecucion modo, string versionActual, bool activadas);
    public static DecisionDeActualizacion ConVersiones(string versionActual, IReadOnlyList<VersionEnGitHub> versiones);
}

/// <summary>Única clase con acceso a la red (ADR 0015). Recibe el HttpMessageHandler para poder probarla sin internet.</summary>
public sealed class ClienteDeGitHub(HttpMessageHandler manejador, string versionDelPrograma)
{
    public Task<IReadOnlyList<VersionEnGitHub>> Versiones(CancellationToken cancelar);
    public Task<string> Texto(Uri archivo, CancellationToken cancelar);
    /// <summary>Copia al destino calculando SHA256; corta si supera el tamaño máximo. Devuelve la huella.</summary>
    public Task<string> Descargar(Uri archivo, Stream destino, long tamañoMaximo, CancellationToken cancelar);
}

public sealed class PreferenciasDelPrograma(string carpetaDeDatos)
{
    public const string NombreDelArchivo = "preferencias.json";
    /// <summary>Si no existe o no se puede leer: false (sin elección registrada no se sale a internet).</summary>
    public bool ActualizacionesAutomaticas();
    public void CambiarActualizacionesAutomaticas(bool activadas);
}
```

`Actualizador` recibe por constructor un delegado para lanzar el instalador (`Action<string, IReadOnlyList<string>>`), así los tests comprueban qué se lanzaría y con qué argumentos sin iniciar procesos. No hace falta una interfaz: hay una sola implementación real.

## Cómo se prueba

En `tests/PrevisionAR.Web.Tests/Actualizaciones/`, sin internet.

- **`VersionPublicada`:** `v0.4.0` y `0.4.0` se leen; `v0.4.0-rc.1`, `v0.4`, `v0.4.0.1`, `0.0.0-prueba.12`, `desconocida` y texto vacío no; 0.10.0 > 0.9.9; 1.0.0 > 0.99.99; iguales no son mayores.
- **`HuellasPublicadas`:** formato de `sha256sum` (`<huella>  <archivo>` y `<huella> *<archivo>`), con fin de línea Windows o Linux, huella en mayúsculas; nombre parecido no coincide (`...-windows.zip` vs el instalador); nombre repetido o huella de largo incorrecto → null.
- **`DecisionDeActualizacion`:** desarrollo, zip, preferencia desactivada y versión actual de prueba → no consulta; elige la mayor válida; nunca una menor o igual; salta las que tienen sufijo o les falta el instalador o `SHA256SUMS.txt`; ignora la marca "preliminar".
- **`ModoDeEjecucion`:** carpeta del instalador (con y sin barra final, mayúsculas distintas) → instalado; cualquier otra → zip.
- **`ClienteDeGitHub` con un `HttpMessageHandler` falso:** manda `User-Agent: PrevisionAR/x.y.z` y ningún otro encabezado identificatorio (sin `Authorization` ni `Cookie`); redirección a un servidor fuera de la lista o a `http` → error sin descargar; más de 3 redirecciones → error; cuerpo más grande que el máximo → corta; 403 y 429 → sin novedades; el manejador lanza `TaskCanceledException` (tiempo agotado) → error controlado, sin excepción hacia afuera. La huella devuelta coincide con la de un contenido conocido.
- **`Actualizador`** con cliente falso, carpeta temporal y delegado de lanzamiento falso: huella correcta → queda pendiente con el nombre final y sin `.parcial`; huella distinta → no queda ningún archivo y no se lanza nada; desactivar la preferencia → se borra lo pendiente; al cerrar con pendiente → se lanza con `/VERYSILENT ... /CURRENTUSER` y sin `/ABRIRALTERMINAR`; "Instalar ahora" → con `/ABRIRALTERMINAR`; pendiente al arrancar → se instala en ese arranque.
- **`PreferenciasDelPrograma`:** ida y vuelta; archivo inexistente → false; archivo dañado → false y **queda idéntico**; el texto que escribe es exactamente el del instalador.

### Tests de arquitectura que se agregan

| Test | Dónde | Qué protege |
|------|-------|-------------|
| Red solo en `ClienteDeGitHub.cs` | `CodigoPuroDeLaWebTests` (o uno nuevo al lado) | Ningún `.cs` ni `.razor` de la Web fuera de ese archivo contiene `HttpClient`, `HttpRequestMessage`, `System.Net.Http`, `WebClient`, `Socket` ni `TcpClient`. El motor ya lo prohíbe (`CodigoDelMotorTests`) |
| La clase de red no ve casos | Mismo archivo | `ClienteDeGitHub.cs` no menciona `PrevisionAR.Web.Casos`, `PrevisionAR.Web.Guardado`, `PrevisionAR.Motor`, `CasoEnEdicion` ni `BaseDeCasos` |
| Servidores en un solo lugar | Mismo archivo | Las direcciones `github.com` / `githubusercontent.com` solo aparecen en `ClienteDeGitHub.cs` (y el enlace "Qué cambió", que solo abre el navegador) |
| Disco fuera de `Guardado/` | `AccesoADisco_FueraDeGuardado_NoAparece` (ya existe) | Se agrega **una sola excepción con nombre**: `Actualizaciones/Actualizador.cs` |
| Procesos solo en dos lugares | Nuevo | `Process.Start` solo en `Program.cs` (navegador) y `Actualizaciones/Actualizador.cs` |
| Piezas puras de `Actualizaciones/` | `CodigoPuroDeLaWebTests` | `VersionPublicada`, `HuellasPublicadas`, `DecisionDeActualizacion` y `ModoDeEjecucion` sin `File`, `Directory`, `HttpClient` ni Blazor |
| Instalador | `InstaladorTests` | El nombre del archivo y el texto de `preferencias.json` coinciden con `PreferenciasDelPrograma`; en instalación silenciosa con archivo existente no se escribe; hay `[Run]` con `Check: AbrirAlTerminar` y `skipifsilent` en el otro; `CloseApplications=yes` |

### Prueba en `release.yml` (Windows)

Probar contra GitHub de verdad exigiría una versión publicada de prueba. Lo que sí se prueba de punta a punta, sin red, es **la parte de Inno Setup**, que es la que no se puede probar en Linux. Se agrega al trabajo `instalador`:

1. Instalar en silencio (ya existe) y crear `preferencias.json` con `false` y un `casos.db` de prueba.
2. Abrir el programa y esperar que responda en `127.0.0.1:5064` (ya existe).
3. **Con el programa abierto**, ejecutar el mismo instalador con `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /ABRIRALTERMINAR`.
4. Comprobar: el proceso viejo terminó, el programa vuelve a responder en `127.0.0.1:5064` (lo abrió el instalador), `preferencias.json` sigue con `false` **sin cambios** y `casos.db` sigue ahí.
5. Desinstalar y comprobar como hoy.

La parte de red (consultar, elegir, descargar y verificar) queda cubierta por los tests con el manejador falso. La primera actualización real la prueba el responsable a mano (abajo).

### Prueba manual del responsable

1. Instalar la versión `vA` (la primera con este ADR) con la casilla marcada. Guardar un caso.
2. Publicar `vB` (mayor) con su etiqueta.
3. Abrir `vA`: en menos de un minuto aparece "Hay una versión nueva (vB)". Cerrar la ventana negra. Esperar unos segundos y abrir: "Configuración" dice `vB` y el caso sigue.
4. Desmarcar la casilla en "Configuración", publicar `vC` con sufijo (`-rc.1`): no aparece ningún aviso.
5. Desactivado y sin internet: el programa abre igual que siempre.

## Plan de implementación (PR chicos)

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, y revisión del agente `revisor-de-codigo`.

**PR 1 — Piezas puras** (tamaño S)
- `VersionPublicada`, `HuellasPublicadas`, `DecisionDeActualizacion`, `ModoDeEjecucion` y sus tests. Sin red, sin pantalla.
- Criterios: (1) todos los tests de esas cuatro piezas en verde; (2) el test de piezas puras de `Actualizaciones/` en verde; (3) el motor no cambia.

**PR 2 — Preferencia y pantalla "Configuración"** (tamaño S)
- `Guardado/PreferenciasDelPrograma`, `Configuracion.razor` con la casilla y la versión actual, enlace en el menú. Todavía sin red: la pantalla dice "Se usará a partir de la próxima versión".
- Criterios: (1) cambiar la casilla y reabrir el programa conserva el valor; (2) archivo dañado → desactivadas y el archivo no cambia; (3) en la versión zip la pantalla explica que no consulta.

**PR 3 — Consulta, descarga y verificación** (tamaño M)
- `ClienteDeGitHub`, `Actualizador` (sin instalar todavía), `EstadoDeLaActualizacion`, aviso arriba, tests de arquitectura de red, casilla del instalador con sus reglas, `InstaladorTests`, **texto nuevo de privacidad en la guía**, `CLAUDE.md` (estructura) y `docs/arquitectura.md`.
- Criterios: (1) tests de `ClienteDeGitHub` y `Actualizador` en verde sin internet; (2) el único archivo con `HttpClient` es `ClienteDeGitHub.cs` (test); (3) con la preferencia desactivada o en zip no se crea ningún `HttpClient` (test); (4) la guía tiene el texto de la decisión 6 aprobado por el responsable.

**PR 4 — Instalar al cerrar y "Instalar ahora"** (tamaño M)
- Lanzamiento al cerrar y en el arranque siguiente, `/ABRIRALTERMINAR` en el `.iss`, prueba nueva en `release.yml`.
- Criterios: (1) la ejecución manual de `release.yml` en un PR termina en verde con la prueba de actualización silenciosa sobre el programa abierto; (2) tests del lanzamiento con delegado falso; (3) prueba manual del responsable (arriba) con dos versiones reales.

**PR 5 — Firma de las huellas: descartado por el responsable.**
- Paso en la guía del responsable para firmar con `openssl`, clave pública en el código, verificación con `ECDsa`, tests con una clave de prueba generada en el test.
- Criterios: (1) firma válida → instala; firma ausente, de otra clave o de otro archivo → no instala; (2) ningún paquete nuevo.

**PR opcional — Copia antes de migrar: descartado por el responsable.** Cambia `BaseDeCasos.Preparar()` (ADR 0012).

## Notas de implementación

- Los PR 3 y 4 se hicieron juntos (PR del #67): así el aviso "Se instalará cuando cierre el programa" nunca aparece en una versión que todavía no instala.
- La instalación silenciosa agrega `/CLOSEAPPLICATIONS`, para que Inno Setup cierre el programa si sigue abierto en vez de preguntar (el "detalle a confirmar" de la decisión 4). Lo prueba `release.yml` en Windows con el programa abierto.
- Reintento (decisión 8): si al arrancar sigue pendiente un instalador que ya se intentó lanzar desde un arranque, se borra y se anota `omitir-X.Y.Z` en la carpeta `actualizacion`: esa versión no se vuelve a descargar. La próxima versión mayor sí llega.
- Las piezas que cuentan como datos están en `Actualizaciones/` (puras), `ClienteDeGitHub.cs` (red) y `Actualizador.cs` (disco y proceso). El delegado real que inicia el instalador es `Actualizador.LanzarInstalador`; los tests le pasan uno falso.
- Una sola copia (decisión 4): solo la primera copia abierta del programa consulta, instala al arrancar e instala al cerrar (`Mutex` en `Program.cs`). Así un segundo doble clic, o una copia en otro puerto, no lanza un instalador que cierre el programa que el abogado está usando. El instalador tampoco corre dos veces a la vez (`SetupMutex`). Este control de arranque no tiene test automático: lo cubre la prueba manual.
- El instalador se marca como lanzado solo si arrancó bien; si falla, el aviso lo dice y se reintenta al cerrar. La preferencia se relee antes de descargar y antes de instalar.

## Consecuencias

- Las correcciones llegan a los abogados en horas, sin que hagan nada, cuando el responsable publica una versión. El ciclo queda: reporte (ADR 0016) → issue → test → arreglo → CI → etiqueta del responsable → PC del abogado.
- **Cambia la promesa de privacidad:** el programa sale a internet, solo a GitHub, solo para preguntar por versiones, y se puede apagar. La guía lo dice en el mismo PR que lo activa.
- **Primera conexión de red del programa**, encerrada en una clase y controlada por tests.
- **Riesgo nuevo:** una cuenta de GitHub comprometida podría distribuir un instalador malicioso rápido. Se mitiga con la protección de la cuenta y las etiquetas ya, y con la firma del responsable antes de ampliar la beta.
- La versión publicada pasa a ser algo serio: cada etiqueta `vX.Y.Z` llega sola a las PC. Las pruebas pueden publicarse con sufijo (`-rc.1`) sin distribuirse.
- La primera versión que trae este ADR se instala a mano; desde ahí, las siguientes llegan solas.
- No hay vuelta atrás automática: los errores se corrigen publicando una versión mayor.
- La versión `.zip` sigue sin salir a internet y se actualiza a mano.

## Decisiones del responsable (05/12/2026)

1. Mecanismo: GitHub Releases de `Vartencito/PrevisionAR`, instalador de Inno Setup existente, huella contra `SHA256SUMS.txt`, instalación silenciosa, sin Docker ni administrador.
2. Solo versiones con etiqueta `v*` subida por el responsable; nunca cada cambio de `main`.
3. Casilla "Actualizaciones automáticas" marcada por defecto, con explicación en el instalador y la guía, y se puede desactivar dentro del programa.

## Respuestas del responsable (05/12/2026)

1. Texto de privacidad: **aprobado**, con un agregado: la casilla tiene que aclarar que el programa funciona sin internet y que internet se usa **solo** para esto (texto de la decisión 6 ya ajustado). Incluye la instalación silenciosa con `true` por defecto.
2. Versión `.zip`: **no consulta nunca**.
3. Firma de las huellas: **no**; queda como está (huella en la misma versión).
4. Protección de la cuenta y de las etiquetas: **ya hecha** por el responsable.
5. Copia de la base antes de migrar: **no**.
6. Preferencia faltante o dañada: **desactivadas**.

## Preguntas que se le hicieron (historia)

1. **Texto de privacidad** (decisión 6): aprobar o corregir el texto nuevo de la guía y el de la casilla del instalador. Es la promesa que cambia. Incluye que la instalación silenciosa sin archivo (un técnico instalando en varias PC) deje las actualizaciones activadas salvo `/ACTUALIZACIONES=no`.
2. **Versión `.zip`:** confirmar que **no** consulta nunca (recomendado). La alternativa sería que avise "hay una versión nueva" sin instalar, lo que también la haría salir a internet.
3. **Firma de las huellas** (decisión 5): ¿acepta guardar una clave privada propia (con copia de respaldo) y correr un comando de firma por cada versión? Recomendado antes de ampliar la beta. Sin paquete nuevo (ECDSA de .NET y `openssl`).
4. **Proteger la cuenta y las etiquetas** (acción suya en GitHub, antes de publicar la primera versión con actualizaciones): verificación en dos pasos con llave o *passkey* y una regla para que solo él pueda crear etiquetas `v*`.
5. **Copia de la base antes de migrar** (decisión 7): ¿se guarda una copia `casos-antes-de-actualizar-…db` antes de cada cambio de esquema? Ayuda a recuperar, pero deja una copia más de los casos en la PC (se borra con la pregunta de la desinstalación).
6. **Preferencia sin elección registrada** (decisión 1): confirmar que, si el archivo de preferencias falta o está dañado, las actualizaciones quedan **desactivadas** hasta que el abogado las active (recomendado), aunque la casilla del instalador venga marcada por defecto.
