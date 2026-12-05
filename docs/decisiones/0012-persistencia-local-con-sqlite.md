# 0012 — Guardar los casos en la PC del abogado con SQLite

- **Estado:** Aceptada por el responsable el 05/12/2026 ("hagamos un instalador de windows y base ligera con sqlite para que todo se guarde en la computadora de la persona"). Ese mismo día aceptó las recomendaciones de este ADR y eligió la **papelera de 30 días** para el borrado (ver "Decisiones del responsable")
- **Fecha:** 2026-12-05
- **Issue:** #36 (versión v0.4) · relacionado con #37 (instalador, ADR 0013)
- **Reemplaza en parte:** ADR 0007 (el archivo `.previsionar.json` sigue, pero pasa a ser importar/exportar, no la única forma de guardar)

## Contexto

Hoy el abogado guarda un caso descargando un archivo `.previsionar.json` (ADR 0007) y lo vuelve a abrir eligiéndolo. La app no "recuerda" nada: no hay lista de casos, y los archivos quedan sueltos en "Descargas". El responsable pidió que **todo se guarde en la computadora de la persona**, con una base liviana SQLite.

Condiciones que ya están fijadas y no cambian:

- **El motor no cambia ni depende de nada** (regla 3). La base es un detalle de la Web.
- **Dependencias:** `Web → Motor`, `Motor.Tests → Motor`, `Web.Tests → Web` (regla 7).
- **Se guardan los datos cargados, nunca resultados.** El motor es determinístico: al abrir un caso se vuelve a calcular (ADR 0007, decisión 2).
- **Privacidad:** los datos no salen de la PC. Nunca hay datos reales en el repo, tampoco en tests.
- **El archivo `.previsionar.json` sigue funcionando:** los casos ya guardados por los abogados tienen que poder abrirse.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| Capa de datos (guardar casos en la PC con SQLite) | **Sí** | Es exactamente este pedido. La tabla prevé un proyecto `PrevisionAR.Datos`; la decisión 1 analiza si hace falta ese proyecto o alcanza con menos. |
| Capa de aplicación (casos de uso con varios pasos o una segunda interfaz) | No | Guardar, abrir y borrar siguen siendo un paso cada uno, desde la misma Web. No hay segunda interfaz. |
| Value object de `PeriodoDeServicio` (segundo lugar de entrada de datos) | No | Igual que el archivo (ADR 0007): lo que sale de la base se carga **en el formulario** (`CasoEnEdicion`) y llega al motor por el mismo camino que la carga a mano, con la misma validación. Si algún día la base alimenta al motor directamente, sí se cumple. |
| App local segura | Ya está hecho | Solo `127.0.0.1`, sin HTTPS (ADR 0009). La base no lo cambia. |

## Decisión 1 — Dónde vive el código de la base

### Opción A: carpeta `src/PrevisionAR.Web/Guardado/` dentro de la Web (recomendada)

Una clase `BaseDeCasos` que abre el archivo SQLite, crea o actualiza el esquema y guarda, lista, abre y borra casos. La pantalla la usa directamente.

| Pros | Contras |
|------|---------|
| Ningún proyecto nuevo: la regla 7 y el mapa casi no cambian. | El paquete de SQLite queda referenciado por la Web (no aislado en un proyecto). |
| Un solo lugar obvio ("¿dónde se guarda?" → `Guardado/`), controlado por tests de arquitectura (abajo). | Se aparta de lo que decía `docs/arquitectura.md` (proyecto `PrevisionAR.Datos`): hay que actualizar la tabla. |
| Se prueba en `PrevisionAR.Web.Tests`, que ya existe. | Si algún día hay una segunda interfaz, hay que mover la carpeta a un proyecto (mover una carpeta con sus tests es un cambio chico). |

**Costo:** bajo.

### Opción B: proyecto nuevo `src/PrevisionAR.Datos` (lo previsto en la tabla de disparadores)

`Web → Datos`, `Web → Motor`. Datos no conoce `CasoEnEdicion` (vive en la Web), así que guardaría texto JSON y metadatos.

| Pros | Contras |
|------|---------|
| El paquete SQLite queda encerrado en un proyecto. | Dos proyectos nuevos (`Datos` y `Datos.Tests`, o cambiar la regla 7 para que `Web.Tests` pruebe `Datos`). |
| Listo para una segunda interfaz. | No hay segunda interfaz hoy (YAGNI). El proyecto tendría una sola clase. |
| | Más dependencias que cuidar en `CLAUDE.md`, el `.slnx`, el CI y la cobertura. |

**Costo:** medio.

### Opción C: Entity Framework Core en lugar de SQL directo

(Se puede combinar con A o con B.) **Descartada**, ver decisión 2.

**Recomendación: opción A.** La tabla de disparadores se escribió antes de saber que el caso se iba a guardar como el mismo JSON del archivo (decisión 3): con eso, la capa de datos es una tabla y cinco consultas. El proyecto `PrevisionAR.Datos` vuelve a evaluarse si llega una segunda interfaz o la capa de aplicación.

**Sin interfaz (puerto) `IRepositorioDeCasos`:** hay una sola forma de guardar y los tests usan SQLite de verdad sobre un archivo temporal (es rápido y prueba lo que va a pasar en la PC del abogado). El archivo `.previsionar.json` no es un "repositorio": es importar y exportar.

## Decisión 2 — Cómo se habla con SQLite

| Opción | Pros | Contras |
|--------|------|---------|
| **`Microsoft.Data.Sqlite`** (recomendada) | Paquete oficial de Microsoft, chico. SQL escrito a mano y visible: una IA o persona sin contexto ve exactamente qué se guarda. Sin magia ni migraciones generadas. | Hay que escribir el SQL (son cinco consultas) y la conversión de filas (dos columnas). Trae una biblioteca nativa (`e_sqlite3.dll`) que queda al lado del `.exe`. |
| Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`) | Migraciones automáticas, consultas con LINQ. | Muchos paquetes más y más peso. Las migraciones generadas son código que nadie lee. Pensado para modelos con muchas tablas y relaciones: acá hay una tabla. Pide un `DbContext` y modelos que repiten el JSON. |
| Dapper sobre `Microsoft.Data.Sqlite` | Menos código para leer filas. | Un paquete más para ahorrar unas veinte líneas. |

**Recomendación: `Microsoft.Data.Sqlite`**, en la misma versión mayor que .NET (10.x), con Dependabot como el resto. Licencia MIT, compatible con distribuir bajo Unlicense.

Reglas del código:

- **Todas las consultas con parámetros** (`$id`, `$contenido`), nunca armadas concatenando texto.
- Una conexión por operación, con `Pooling=False` (para que el archivo no quede tomado y los tests puedan borrarlo en Windows).
- Modo de diario por defecto de SQLite (no WAL): la base es **un solo archivo**, más fácil de entender y de respaldar.
- `PRAGMA foreign_keys` no hace falta (una tabla).

## Decisión 3 — Qué se guarda y con qué esquema

**Cada caso se guarda como el mismo JSON del archivo `.previsionar.json`** (salida de `ArchivoDeCasos.Guardar`), más unas pocas columnas para listar y ordenar.

```sql
-- Esquema versión 1 (PRAGMA user_version = 1)
CREATE TABLE casos (
    id                  INTEGER PRIMARY KEY,
    referencia          TEXT NOT NULL,      -- copia de la referencia, para listar sin abrir el JSON
    contenido           TEXT NOT NULL,      -- JSON del formato PrevisionAR.Caso (ADR 0007), con su versionDelFormato
    creado_el           TEXT NOT NULL,      -- fecha y hora UTC, ISO 8601
    modificado_el       TEXT NOT NULL,
    borrado_el          TEXT NULL           -- en la papelera desde esta fecha (UTC); NULL = activo
);
```

Por qué así:

- **Un solo formato de caso** para el archivo y la base. La migración de versiones del formato (`De1A2`, `De2A3`, ADR 0007) se escribe una vez y sirve para los dos. Importar y exportar es copiar el texto.
- **Solo datos de entrada:** referencia, fecha de nacimiento, sexo, fecha de cálculo, casilla de régimen diferencial y períodos. **No** se guardan resultados, ni el texto pegado en la importación, ni la pantalla del control del detalle (R007), igual que hoy.
- Se guarda el caso **tal cual**, aunque esté incompleto o tenga errores (ADR 0007).
- Las columnas `referencia` y fechas son copias para la lista; la verdad está en `contenido`. Al guardar se escriben juntas, en una transacción.

### Versiones del esquema de la base

Dos versiones independientes, cada una con su regla:

| Versión | Dónde | Cuándo sube |
|---------|-------|-------------|
| `versionDelFormato` del caso | Dentro de `contenido` (JSON) | Igual que hoy (ADR 0007): cuando un caso viejo no se puede leer igual |
| `PRAGMA user_version` de la base | En el archivo SQLite | Cuando cambian tablas o columnas |

Al abrir la base, `BaseDeCasos.Preparar()`:

| Situación | Qué hace |
|-----------|----------|
| No existe el archivo | Crea la carpeta y la base con el esquema actual |
| `user_version` igual al actual | Nada |
| Versión anterior | Aplica los pasos en orden (`De1A2`, ...) **en una transacción**: o se aplican todos o ninguno. Cada paso es un SQL fijo con su test |
| Versión posterior (base de una app más nueva) | **No toca nada.** Mensaje: "Los casos se guardaron con una versión más nueva de Previsión AR. Actualice el programa." La app sigue funcionando sin guardar en la base (se puede exportar a archivo) |
| Archivo que no es una base de Previsión AR o está dañado | No lo modifica ni lo borra. Mensaje claro con la ruta, para que el abogado restaure un respaldo |

### Guardado explícito

"Guardar" guarda en la base (crea el caso la primera vez y lo actualiza las siguientes). No hay autoguardado: es lo que el abogado ya conoce y evita guardar por error datos a medio escribir. Se puede sumar más adelante si lo piden.

**Dos pestañas con el mismo caso:** al guardar se compara `modificado_el` con el que tenía el caso al abrirlo. Si cambió, no se pisa: "Este caso se modificó en otra ventana. Ábralo de nuevo antes de guardar." Es una línea de SQL (`WHERE id = $id AND modificado_el = $modificadoAlAbrir`) y evita perder datos sin aviso.

## Decisión 4 — Dónde se guarda la base

**Propuesta: `%LOCALAPPDATA%\PrevisionAR\casos.db`** (por ejemplo `C:\Users\Ana\AppData\Local\PrevisionAR\casos.db`), con `Environment.SpecialFolder.LocalApplicationData`.

| Opción | Pros | Contras |
|--------|------|---------|
| **`%LOCALAPPDATA%\PrevisionAR`** (recomendada) | Es la carpeta de Windows para datos de programas de cada usuario. No pide permisos de administrador. Cada usuario de la PC ve solo sus casos. **No se sincroniza** con OneDrive ni con perfiles de red. Sobrevive a actualizar o reinstalar el programa (no está en la carpeta del `.exe`). | Es una carpeta oculta: el abogado no la encuentra solo. Se compensa con la pantalla de respaldo (decisión 6), que muestra la ruta. |
| `Documentos\PrevisionAR` | Visible para el abogado. | En muchas PC, "Documentos" se sube solo a OneDrive: los datos de clientes saldrían de la PC sin que el abogado lo decida. |
| Junto al `.exe` | "Portátil". | Al actualizar (zip nuevo o instalador) se pierde o se duplica. En `Archivos de programa` no se puede escribir sin administrador. |

Detalles:

- Se puede cambiar con la opción `--CarpetaDeDatos=<ruta>` (configuración de ASP.NET, sin código extra). La usan los tests y sirve para un uso "portátil" si algún abogado lo pide.
- En desarrollo (`dotnet run`) el archivo se llama `casos-desarrollo.db`, para no mezclar pruebas de un desarrollador con casos reales en la misma PC.
- **La carpeta de datos nunca está dentro de la carpeta del programa.** El instalador (ADR 0013) instala en `%LOCALAPPDATA%\Programs\PrevisionAR`, que es otra carpeta. Un test lo controla.
- La versión en `.zip` usa la misma carpeta: un abogado que pasa del zip al instalador sigue viendo sus casos.

## Decisión 5 — Cifrado (privacidad: lo decide el responsable)

| Opción | Pros | Contras |
|--------|------|---------|
| **Sin cifrar** (recomendada, igual que lo aprobado para el archivo en ADR 0007) | Sin paquetes extra. El respaldo se restaura en cualquier PC. Nada que se pueda "perder". El abogado o un técnico pueden revisar la base con cualquier visor de SQLite (auditable). | Quien tenga acceso a la cuenta de Windows o al disco puede leer los casos. Se mitiga con contraseña en la cuenta de Windows y BitLocker, que la guía va a recomendar. |
| Cifrado con contraseña (SQLCipher) | Protege si roban el archivo. | Otro paquete nativo (reemplaza el de SQLite). Si el abogado olvida la contraseña, **pierde todos los casos**: no hay forma de recuperarlos. Hay que pedirla al abrir y guardarla en memoria. |
| Cifrado atado a la cuenta de Windows (DPAPI) | Sin contraseña que recordar. | Paquete extra y solo Windows. El respaldo **no abre en otra PC** ni tras reinstalar Windows: el respaldo deja de servir justo cuando hace falta. |

**Recomendación: sin cifrar en v0.4**, con el texto de privacidad de la guía actualizado (decisión 8). Si los abogados piden cifrado, va a un ADR aparte. **Pregunta para el responsable:** confirmar que la base queda sin cifrar, como el archivo.

## Decisión 6 — Borrado y respaldo

### Borrado de un caso

| Opción | Pros | Contras |
|--------|------|---------|
| Borrado definitivo con confirmación | Lo que se borra desaparece. Se activa `PRAGMA secure_delete = ON`, que **sobrescribe** el espacio liberado: el caso borrado no queda escondido dentro del archivo. | Un borrado por error no se deshace (salvo con un respaldo). Se mitiga con la confirmación, que muestra la referencia del caso. |
| **Papelera (marcar como borrado y eliminar a los 30 días)** (elegida por el responsable) | Se puede deshacer. | Los datos siguen en la PC después de "borrar". Más código (columna, limpieza, pantalla de papelera). |

**Decisión del responsable (05/12/2026): papelera de 30 días.** Cómo funciona:

- "Borrar" marca el caso con `borrado_el` (fecha y hora en UTC; la pantalla la muestra en hora local) y lo saca de la lista. La pantalla "Papelera" lo muestra con la fecha en que se eliminará y deja **recuperarlo**.
- Al abrir la app se eliminan de verdad los casos que cumplieron 30 días en la papelera (a los 30 días exactos, sí; un instante antes, no). La fecha la da el reloj del sistema **en la Web** (el motor sigue sin reloj, regla 3), inyectado como parámetro para poder probarlo.
- "Vaciar papelera" y "Eliminar ahora" (un caso) eliminan sin esperar, con confirmación.
- La eliminación definitiva usa `PRAGMA secure_delete = ON`, que **sobrescribe** el espacio liberado: el caso no queda escondido dentro del archivo.
- **Límite que la guía tiene que decir:** mientras se guarda, SQLite escribe una copia temporal de lo que cambia (el archivo `-journal`, que borra al terminar). Como pasa con cualquier archivo borrado, el disco puede conservar esos bytes hasta que se sobrescriben. Contra eso protege el cifrado del disco (BitLocker), que la guía recomienda.
- **Guardado cortado a mitad** (corte de luz): al abrir la app, SQLite deshace el guardado incompleto con ese `-journal` y la base queda como antes de guardar. Esa recuperación es la de SQLite y se aplica antes de mirar si la base es de Previsión AR: un `-journal` que sobre al lado de `casos.db` se usa o se descarta. Es la única excepción a "un archivo ajeno no se toca", y solo pasaría si otro programa dejara su base con ese nombre en la carpeta de datos.
- Los respaldos descargados antes siguen teniendo el caso; la guía lo aclara.

### Respaldo

| Opción | Pros | Contras |
|--------|------|---------|
| R1. Solo explicar en la guía cómo copiar la carpeta | Cero código. | El abogado no encuentra la carpeta oculta. Copiar con el programa abierto puede llevarse una base a medio escribir. |
| **R2. "Descargar copia de seguridad" y "Restaurar copia"** (recomendada) | Un botón arma una copia coherente con `VACUUM INTO` y la descarga (mismo mecanismo que "Guardar caso" hoy). El abogado la guarda donde quiera: pendrive, disco externo o la carpeta del estudio. | Un poco de código y una pantalla. Restaurar reemplaza todos los casos: hay que confirmarlo. |
| R3. Copias automáticas periódicas en la misma PC | Sin acción del abogado. | No protegen si se rompe el disco (están en el mismo disco). Guardan casos que el abogado ya borró (alargan la vida de lo que se elimina de la papelera). |

**Recomendación: R2.**

- **Descargar copia:** `VACUUM INTO` a un archivo temporal dentro de la carpeta de datos, descarga como `PrevisionAR-respaldo-AAAA-MM-DD.db` y borrado del temporal en un `finally`.
- **Restaurar:** el abogado elige un `.db`. Se comprueba antes de tocar nada: que sea SQLite, que tenga la tabla `casos` y que su `user_version` no sea más nuevo. Se pide confirmación ("Se reemplazarán los N casos actuales por los M del respaldo"). La base actual se renombra a `casos-antes-de-restaurar-AAAA-MM-DD-HHmm.db` en la misma carpeta (para deshacer) y la copia ocupa su lugar. Si es de un esquema anterior, `Preparar()` la actualiza.
- La pantalla muestra la **ruta de la base**, para que un técnico la encuentre.

## Decisión 7 — Compatibilidad con `.previsionar.json`

- **"Abrir archivo"** (hoy "Abrir caso guardado") sigue igual: carga el archivo en el formulario como un caso **nuevo, todavía no guardado** en la base. Al tocar "Guardar", entra a la base. Así se migran los casos viejos, uno por uno, sin pasos especiales.
- **"Exportar a archivo"** (hoy "Guardar caso") sigue descargando el `.previsionar.json`: sirve para mandar un caso a otra PC o archivarlo en la carpeta del cliente.
- **Sin migración automática** de archivos viejos: la app no sabe dónde los dejó el abogado y no debe revisar sus carpetas.
- Importar varios archivos de una vez **no** entra ahora; se suma si los abogados lo piden.

## Decisión 8 — Pantallas y textos

- **Página nueva "Mis casos"** (`/casos`): lista con referencia, creado y modificado (el más reciente primero). Un cuadro de texto filtra por referencia en memoria (sin SQL extra). Por fila: **Abrir**, **Exportar** y **Borrar** (con confirmación). Abajo: **Descargar copia de seguridad**, **Restaurar copia** y la ruta de la base.
- **Pantalla de carga (`Home.razor`):** botones **Guardar**, **Nuevo caso**, **Exportar a archivo** y **Abrir archivo**. Arriba se ve si el caso está guardado o tiene cambios sin guardar.
- Un caso sin referencia se lista como "(sin referencia) – creado el dd/mm/aaaa".
- **Guía de uso, sección Privacidad:** cambia "El programa no guarda nada por su cuenta" por: "Los casos que guarde quedan en esta PC, en la carpeta de datos del programa de su usuario de Windows. No se envían a ningún lado y no están cifrados: proteja su cuenta de Windows con contraseña (y, si puede, active BitLocker). Haga copias de seguridad desde 'Mis casos'."
- `.gitignore`: se suma `*.db`.

## Dónde vive cada cosa

```
src/PrevisionAR.Web/
  Casos/                    Sin cambios de fondo: ArchivoDeCasos sigue siendo puro y es el único que conoce el JSON.
  Guardado/                 NUEVO. Lo único de la app que toca disco y SQLite.
    BaseDeCasos.cs          Preparar, Listar, Abrir, Guardar, Borrar, CopiarA, Restaurar.
    EsquemaDeLaBase.cs      Versión actual y pasos de migración (SQL fijo).
    CasoGuardado.cs         Fila de la lista (Id, Referencia, CreadoEl, ModificadoEl).
  Components/Pages/
    Home.razor              Guardar en la base / exportar / importar.
    MisCasos.razor          NUEVO. Lista, borrar, respaldo.
  Program.cs                Calcula la ruta (CarpetaDeDatos) y registra BaseDeCasos como singleton.
```

Firmas de ejemplo (orientativas, no son código definitivo):

```csharp
/// <summary>Casos guardados en la PC del abogado (ADR 0012). Lo único de la app que escribe en disco.</summary>
public sealed class BaseDeCasos(string rutaDelArchivo, TimeProvider reloj)
{
    public const int VersionDelEsquema = 1;

    /// <summary>Crea o actualiza el esquema. Si la base es más nueva o no es de Previsión AR, no la toca.</summary>
    public PreparacionDeLaBase Preparar();

    public IReadOnlyList<CasoGuardado> Listar();

    /// <summary>Usa ArchivoDeCasos.Abrir: misma validación y misma migración que un archivo.</summary>
    public AperturaDeCaso Abrir(long id);

    /// <summary>id null = caso nuevo. Falla sin pisar si otro lo modificó después de modificadoAlAbrir.</summary>
    public GuardadoDeCaso Guardar(long? id, CasoEnEdicion caso, string versionDeLaApp, DateTimeOffset? modificadoAlAbrir);

    /// <summary>Lo pasa a la papelera (borrado_el = ahora).</summary>
    public void Borrar(long id, DateTimeOffset ahora);

    public void Recuperar(long id);

    public IReadOnlyList<CasoGuardado> ListarPapelera();

    /// <summary>Elimina de verdad (secure_delete) los casos con más de 30 días en la papelera. Se llama al abrir la app.</summary>
    public int EliminarVencidos(DateTimeOffset ahora);

    /// <summary>Elimina de verdad uno (id) o todos los de la papelera (id null), con secure_delete.</summary>
    public void EliminarDeLaPapelera(long? id);

    /// <summary>Copia coherente de toda la base (VACUUM INTO), para el respaldo.</summary>
    public void CopiarA(string rutaDeDestino);

    public RestauracionDeLaBase Restaurar(string rutaDelRespaldo);
}

public sealed record CasoGuardado(long Id, string Referencia, DateTimeOffset CreadoEl, DateTimeOffset ModificadoEl);
```

- La hora de `creado_el` y `modificado_el` llega por `TimeProvider` (viene con .NET, sin paquete). En los tests se usa una subclase de diez líneas con la hora fija.
- `Guardar` recibe `CasoEnEdicion` y llama a `ArchivoDeCasos.Guardar`: es imposible pasarle un resultado del motor.
- Ningún método lanza por el contenido de la base: los errores esperables vuelven como mensaje (igual que `AperturaDeCaso`).

## Cómo se prueba

En `tests/PrevisionAR.Web.Tests/Guardado/`, con SQLite de verdad sobre un archivo en una carpeta temporal única por test (se borra al terminar). Corre igual en Linux (CI) y en Windows.

- **Ida y vuelta:** guardar y abrir devuelve el mismo caso (con y sin `hasta`, sin referencia, con períodos inválidos, a medio cargar).
- **Actualizar:** guardar dos veces el mismo id actualiza y cambia `modificado_el`, sin crear otro caso.
- **Dos ventanas:** guardar con un `modificadoAlAbrir` viejo falla con el mensaje y no cambia la base.
- **Listar:** ordena por modificado, el más reciente primero.
- **Papelera:** borrar saca el caso de la lista y lo pasa a la papelera; recuperarlo lo devuelve igual. Con un reloj fijo, a los 30 días se elimina y a los 29 no.
- **Eliminar de verdad:** después de vaciar la papelera, el texto de su referencia (ficticia y única) **no aparece en los bytes del archivo** (prueba de `secure_delete`).
- **Esquema:** una base nueva queda con `user_version = 1`. Un script SQL fijo de la **versión 1**, escrito en el test y que nunca se modifica, crea una base vieja; cuando exista la versión 2, ese test garantiza que se actualiza sin perder casos.
- **Base más nueva o ajena:** `user_version` mayor, archivo de texto con extensión `.db`, base sin tabla `casos`: devuelve el mensaje y **el archivo queda idéntico** (mismo hash).
- **Compatibilidad con el archivo:** el JSON de referencia v1 de los tests de `ArchivoDeCasos` guardado en la base abre igual; exportar un caso de la base y abrirlo con `ArchivoDeCasos.Abrir` da el mismo caso.
- **Respaldo:** `CopiarA` y luego `Restaurar` sobre otra base deja los mismos casos; restaurar un archivo inválido no toca la base actual; la base reemplazada queda como `casos-antes-de-restaurar-…`.
- **Carpeta de datos:** la ruta por defecto termina en `PrevisionAR\casos.db` dentro de la carpeta local de la aplicación y `--CarpetaDeDatos` la reemplaza.

### Tests de arquitectura que se agregan

| Test | Dónde | Qué protege |
|------|-------|-------------|
| El motor sigue sin referencias externas | `Motor_Referencias_SoloUsaEnsambladosDelFramework` (ya existe) | Regla 3: si alguien agrega SQLite al motor, falla |
| `Sqlite` y `System.Data` prohibidos en el código del motor | `CodigoDelMotorTests` (sumar patrones) | Que el acceso a datos no se cuele en el dominio |
| SQLite solo en `Guardado/` | `CodigoPuroDeLaWebTests` (o uno nuevo al lado) | Ningún `.cs` ni `.razor` de la Web fuera de `Guardado/` contiene `Microsoft.Data.Sqlite` ni `SqliteConnection`: un lugar obvio para la base |
| `Guardado/` no usa Blazor ni JavaScript | Mismo archivo | `Microsoft.AspNetCore` e `IJSRuntime` prohibidos en `Guardado/`: se prueba sin pantalla |
| `Casos/`, `Detalle/` e `Importacion/` siguen puros | Ya existe | Se suman `Microsoft.Data.Sqlite` a los patrones prohibidos de esas carpetas |
| La base no guarda resultados | Revisión + firma | `BaseDeCasos.Guardar` solo acepta `CasoEnEdicion`; el revisor lo controla |

## Plan de implementación (PR chicos)

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, y revisión del agente `revisor-de-codigo`.

**PR 1 — `BaseDeCasos` sin pantalla** (tamaño M)
- Agrega `Microsoft.Data.Sqlite` a la Web, la carpeta `Guardado/`, los tests de `Guardado/` y los de arquitectura.
- Criterios: (1) todos los tests de "Cómo se prueba" salvo respaldo en verde; (2) el motor no cambia (diff vacío en `src/PrevisionAR.Motor`); (3) `*.db` en `.gitignore`; (4) `docs/arquitectura.md`, `docs/roadmap-tecnico.md` y `CLAUDE.md` (estructura) actualizados.

**PR 2 — Guardar y abrir desde la base** (tamaño M)
- `Program.cs` (ruta y registro), botones de `Home.razor`, página "Mis casos" con abrir, exportar, borrar y filtro; página "Papelera" con recuperar, eliminar ahora y vaciar; limpieza de vencidos al abrir la app. Guía de uso actualizada (privacidad y uso).
- Criterios: (1) guardar un caso, cerrar la ventana negra, volver a abrir el programa: el caso está en "Mis casos" y "Calcular" da lo mismo; (2) un `.previsionar.json` de v0.1 se abre con "Abrir archivo" y, al guardar, aparece en la lista; (3) "Exportar a archivo" baja un archivo que abre igual en la v0.1; (4) borrar pide confirmación y el caso pasa a la papelera, de donde se puede recuperar; vaciar la papelera lo elimina; (5) con una base de versión posterior, la app arranca, avisa y permite exportar; (6) en la carpeta del programa no se crea ningún archivo de datos.

**PR 3 — Respaldo** (tamaño S)
- "Descargar copia de seguridad", "Restaurar copia" y la ruta en "Mis casos". Tests de respaldo.
- Criterios: (1) descargar, borrar un caso, restaurar: el caso vuelve; (2) restaurar un archivo cualquiera da un mensaje y no cambia nada; (3) no queda ningún archivo temporal en la carpeta de datos después de descargar.

**Prueba manual sugerida para el responsable:** cargar un ejemplo, ponerle referencia "Prueba 1", Guardar. Cerrar la ventana negra. Abrir el programa, ir a "Mis casos", abrir "Prueba 1", Calcular y comparar. Descargar copia, borrar el caso, restaurar la copia y comprobar que volvió.

## Consecuencias

- El abogado tiene una lista de casos que sobrevive a cerrar el programa y a actualizarlo, sin elegir archivos.
- Primera dependencia externa de la Web (`Microsoft.Data.Sqlite` y su biblioteca nativa). El motor sigue sin ninguna.
- **Cambia la promesa de privacidad:** el programa ahora sí guarda datos por su cuenta, siempre en la PC y sin cifrar (si se confirma). La guía se actualiza en el mismo PR.
- El archivo `.previsionar.json` pasa a ser importar/exportar. Su formato y su versión siguen siendo la única definición del caso guardado.
- La fila "Capa de datos" de `docs/arquitectura.md` queda cubierta con una carpeta, no con un proyecto; el proyecto `PrevisionAR.Datos` se reevalúa con una segunda interfaz.

## Decisiones del responsable (05/12/2026)

Aceptó todas las recomendaciones, salvo el borrado:

1. Carpeta `Guardado/` dentro de la Web (sin proyecto nuevo).
2. `Microsoft.Data.Sqlite` sin Entity Framework.
3. Base sin cifrar, como el archivo.
4. **Papelera de 30 días** (Decisión 6), en vez de borrado definitivo.
5. Ubicación `%LOCALAPPDATA%\PrevisionAR`.
6. Los criterios de este ADR (plan de implementación) son los del issue #36.
