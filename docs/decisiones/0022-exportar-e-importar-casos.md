# 0022 — Exportar e importar casos (sin encierro)

- **Estado:** Aceptada por el responsable el 2026-12-07 ("Sí perfecto, continuá"), con las ocho recomendaciones: S1
  (Excel y CSV) y S2, sin paquetes nuevos, E1 y E2 (E2' y E3 quedan para después), duplicados marcados "ya existe",
  resultados recalculados en la planilla, aviso fijo, papelera fuera, referencia incluida y sin cifrar, pedido de
  archivos de ejemplo de Jáuregui y BlueCorp, y el orden PR 1 → PR 2 → PR 3
- **Fecha:** 2026-12-07
- **Relacionados:** ADR 0007 (archivo `.previsionar.json`), ADR 0011 (importación de la historia laboral), ADR 0012 (base "Mis casos"), ADR 0020 (registro de actividad) · issue #87 (exportar el cálculo del haber: hecho el 12/12/2026)
- **Modifica en parte:** ADR 0012, decisión 7 ("importar varios archivos de una vez no entra ahora": el responsable ahora lo pide)

## Contexto

Pedido del responsable: *"Quiero que agregues una herramienta para exportar todos los casos guardados del usuario a un
Excel o CSV en el caso de que prefieran cambiar de herramienta. Proponé herramientas para darle flexibilidad al usuario
para venir de otros programas y para irse a otros programas, que tengan facilidad para hacerlo."*

El valor de fondo es **sin encierro**: un abogado tiene que poder irse de Previsión AR con todos sus casos en un formato
que abra cualquier programa, y tiene que poder llegar desde sus planillas o desde otro programa sin volver a tipear todo.

Lo que ya existe:

| Pieza | Qué hace hoy | Límite |
|-------|--------------|--------|
| Archivo `.previsionar.json` (ADR 0007, `Web/Casos/ArchivoDeCasos.cs`, puro) | Formato versionado con los datos de entrada de un caso (referencia, nacimiento, sexo, fecha de cálculo, régimen diferencial, períodos). Nunca resultados | Se exporta y se abre **de a uno** |
| Base "Mis casos" (ADR 0012, `Web/Guardado/BaseDeCasos.cs`) | Cada caso guardado como ese mismo JSON. Papelera de 30 días. Copia de seguridad `.db` | La copia `.db` es un formato abierto (SQLite), pero un abogado no la abre con Excel |
| Importación de la historia laboral (ADR 0011, `Web/Importacion/`, puro) | Texto o PDF de Mi ANSES → períodos propuestos que el abogado revisa y acepta | Un caso por vez, solo desde ANSES |
| Motor (`EvaluacionDeDerecho.Evaluar`) | R001 cómputo, R002 requisitos de la PBU, R008 aviso de régimen diferencial | Puede lanzar excepción si los datos del caso son inválidos |

Condiciones fijas que no cambian: el motor no se toca (reglas 3 y 4); los archivos con datos de clientes nunca van al
repo (regla 6); **nunca se guardan resultados**, solo datos de entrada (ADR 0007, decisión 2); lo que entra de afuera lo
revisa el abogado antes de usarse (ADR 0011).

**Jáuregui y BlueCorp** (los dos programas previsionales conocidos del mercado): no hay documentación pública de sus
formatos de exportación (solo menciones en foros). **No se inventa un formato**: se pide un archivo de ejemplo
anonimizado (decisión 5) y mientras tanto la plantilla genérica cubre ese camino.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| Capa de aplicación (casos de uso con varios pasos o una segunda interfaz) | **No, pero queda cerca** | Exportar es "leer la base → calcular cada caso → armar tablas → descargar": varios pasos, pero en una sola pantalla y sin segunda interfaz. Se resuelve con una clase pura, igual que `Chat/CasosParaElChat.cs`. **Señal a vigilar:** ya serían dos lugares que recalculan todos los casos guardados (chat y exportación). Si aparece un tercero (por ejemplo, el informe en lote), se extrae una pieza común antes de copiar el código otra vez |
| Value object de `PeriodoDeServicio` (segundo lugar de entrada de datos) | No | Todo lo importado (archivos o planilla) se convierte en `CasoEnEdicion`, se guarda en la base como JSON y llega al motor por el mismo camino de siempre (`ADatosDelCaso`), con la misma validación. Ningún archivo alimenta al motor directo |
| Validación que junte todos los errores | No | La importación de planillas junta sus propios problemas fila por fila, como ADR 0011. El motor no cambia |
| Formato de números con cultura fija | Ya está hecho | Las fechas de los CSV salen con formato fijo `dd/mm/aaaa`; no dependen de la configuración de Windows |
| Acceso a internet | No | Todo pasa en la PC. Nada sale a la red |
| Dependencia nueva | **Solo si se elige la opción C** de la decisión 2 | Con la recomendación (A + B) no se agrega ningún paquete |

Conclusión: **no hace falta ningún proyecto ni paquete nuevo.** Alcanza con una carpeta pura en la Web y dos métodos
nuevos en `BaseDeCasos`. Igual necesita el "sí" del responsable porque toca **privacidad y manejo de datos** (archivos
con datos de todos los clientes juntos).

## Decisión 1 — Qué salidas se ofrecen

Tres salidas, cada una para un uso distinto. Ninguna reemplaza a otra.

| Salida | Para qué sirve | Quién la lee |
|--------|----------------|--------------|
| **S1. "Exportar todos a Excel"** (y a CSV) | Llevarse los casos a una planilla, a otro programa o a un sistema de gestión del estudio. Ver todos los casos de un vistazo con su resultado | Una persona con Excel, LibreOffice o Google Sheets; otro programa que importe planillas |
| **S2. "Exportar todos en formato Previsión AR"** (un `.zip` con un `.previsionar.json` por caso) | Pasar todos los casos a otra PC con Previsión AR, o a otro programa que quiera leerlos con todo detalle | Previsión AR u otro programa (el formato está documentado en ADR 0007) |
| **S3. Copia de seguridad `.db`** (ya existe) | Restaurar todo, incluida la papelera | Previsión AR o cualquier visor de SQLite |

Por qué S1 y S2 a la vez: la planilla es lo más fácil de abrir, pero pierde detalle (por ejemplo, no sabe distinguir
"sin fecha hasta" de "vacío por error" con la misma precisión que el JSON). El paquete JSON es el formato **fiel**:
copia el contenido de la base **tal cual**, sin volver a escribirlo, así que incluye también los casos que esta versión
no puede abrir (por ejemplo, guardados con una versión más nueva). S2 es casi gratis: la base ya guarda ese JSON.

**Recomendación: S1 y S2**, y mencionar S3 en la misma sección de "Mis casos" con un texto que explique la diferencia.

## Decisión 2 — Cómo se escribe la planilla

| Opción | Pros | Contras | Costo |
|--------|------|---------|-------|
| **A. Solo CSV** (texto separado por punto y coma) | Lo más simple: unas 40 líneas. Lo lee cualquier programa del mundo. Es el mismo formato que la importación (decisión 4), así que la ida y vuelta es natural | Un archivo CSV tiene **una sola tabla**: para casos y períodos hacen falta dos archivos (van en un `.zip`). Sin formato: Excel adivina qué es fecha y qué es texto, y con otra configuración regional puede abrirlo todo en una columna. Para un abogado se ve "crudo" | Bajo |
| **B. Excel `.xlsx` escrito por el programa, sin paquetes** | Un solo archivo con dos hojas ("Casos" y "Períodos"), fechas como fechas de verdad (se pueden ordenar y filtrar), encabezado en negrita y columnas con ancho razonable. Un `.xlsx` es un `.zip` con unos pocos archivos de texto XML; .NET ya trae lo necesario. Ningún paquete nuevo ni peso extra en el instalador. El mismo escritor le sirve a #87 | Unas 200 líneas propias que hay que mantener. Si se escribe algo mal, Excel muestra "encontramos un problema con el contenido" (se mitiga con tests y con una prueba manual en Excel, LibreOffice y Google Sheets en el PR). Solo escribe: **leer** `.xlsx` es bastante más difícil y no entra | Medio-bajo |
| C. Excel con el paquete ClosedXML (licencia MIT) | Menos código propio; maneja todos los detalles del formato. Leería `.xlsx` sin esfuerzo extra | **Dependencia nueva** (arquitectura central): ClosedXML trae otros paquetes (DocumentFormat.OpenXml y más), unos megas más en el instalador y actualizaciones que vigilar. Para escribir dos tablas simples es mucho | Bajo en código, alto en mantenimiento |

**Recomendación: B y A juntas, sin paquetes nuevos.** Una sola pieza arma las tablas (qué columnas y qué valores) y dos
escritores las convierten: uno a `.xlsx` y otro a `.csv`. La pantalla ofrece "Exportar todos a Excel" como botón
principal y "a CSV" como alternativa. Si algún día hace falta **leer** `.xlsx` (decisión 4) o el escritor propio da
problemas reales, se reevalúa C con su propio pedido de aprobación.

### Detalles que importan

- **Escritor genérico, sin dominio.** El escritor de `.xlsx` y el de `.csv` reciben una `Planilla` (hojas, columnas y
  celdas con tipo: texto, número entero, número con decimales, fecha, sí/no). No conocen casos ni el motor. Así #87
  (cálculo del haber) los reutiliza armando su propia `Planilla` en `Detalle/CalculoEnPlanilla.cs` (hecho el 12/12/2026).
- **En el `.xlsx`:** los textos van como texto dentro de cada celda (sin tabla de textos compartidos) y **nunca se
  escriben fórmulas**. Las fechas son fechas de Excel con formato `dd/mm/aaaa`. Los caracteres que el XML no admite
  (caracteres de control que a veces vienen de un texto pegado desde un PDF) se quitan, porque uno solo basta para que
  Excel diga que el archivo está dañado. Un texto de más de 32.767 caracteres (límite de Excel) se corta con un aviso.
- **En el `.csv`, pensado para Excel en español de Argentina:** UTF-8 con BOM (si no, Excel muestra mal las tildes y
  la ñ), separador punto y coma (la coma es el separador decimal), fechas `dd/mm/aaaa`, comillas cuando el texto tiene
  `;`, comillas o saltos de línea.
- **Inyección de fórmulas en el CSV.** Si un texto empieza con `=`, `+`, `-`, `@`, tabulación o retorno de carro, Excel
  puede tratarlo como fórmula al abrir el CSV (un "empleador" malicioso podría ejecutar algo). Se le antepone un
  apóstrofo (`'`), que Excel no muestra. La importación (decisión 4) lo quita al leer. En el `.xlsx` no hace falta:
  una celda de texto nunca se evalúa.

## Decisión 3 — Qué contiene la planilla

### Hoja "Casos" (una fila por caso, informativa)

N.º · Referencia · Fecha de nacimiento · Sexo · Fecha de cálculo · Régimen diferencial (Sí/No) · Servicios: años ·
meses · días (R001) · Hasta 06/1994 y desde 07/1994 (años, meses, días) · Superposiciones (cantidad) · Períodos no
computados (cantidad) · Servicios acreditados (meses) · Servicios requeridos (meses) · Edad cumplida (años y meses) ·
Edad requerida · ¿Cumple edad? · ¿Cumple servicios? · Meses compensados (2 a 1) · Meses de servicio faltantes ·
¿Cumple los requisitos de la PBU? (R002) · Aviso de régimen diferencial (R008) · Reglas aplicadas · Observación ·
Creado el · Modificado el.

- **Los resultados se recalculan al exportar** con la versión actual. No se guardan en la base (ADR 0007). Una primera
  fila (o una hoja "Acerca de") dice: *"Resultados calculados con Previsión AR versión X el dd/mm/aaaa. Son orientativos
  y dependen del estado de cada regla; no reemplazan el análisis del abogado. Al importar este archivo, las columnas de
  resultados se ignoran y se vuelve a calcular."*
- **Observación:** si un caso no se puede calcular (datos incompletos o inválidos), su fila sale igual, con los datos
  cargados, las columnas de resultados vacías y el motivo (el mismo mensaje que ve en pantalla). Si no se puede ni abrir
  (por ejemplo, guardado con una versión más nueva), sale la referencia y "No se pudo abrir: …". Ningún caso se pierde
  en silencio.
- "Creado el" necesita que `BaseDeCasos.AbrirActivos()` devuelva también `creado_el` (hoy devuelve solo
  `modificado_el`): un campo más en `CasoActivo`.

### Hoja "Períodos" (una fila por período) = la plantilla de importación

N.º de caso · Referencia · Fecha de nacimiento · Sexo · Fecha de cálculo · Régimen diferencial · Empleador · Desde ·
Hasta · Tipo (Relación de dependencia / Autónomo) · Con aportes (Sí/No).

**Cambio respecto de la idea inicial:** los datos de la persona se repiten en cada fila de período. Parece redundante,
pero así esta hoja tiene **exactamente las columnas de la plantilla de importación** (decisión 4): el abogado se para en
"Períodos", hace "Guardar como CSV" y la puede volver a importar en Previsión AR o en otro programa. Una sola tabla
plana es además lo que mejor importa cualquier otro programa. Un caso sin períodos sale en una fila con las columnas del
período vacías.

**Fuera de alcance hoy:** las remuneraciones (los 120 meses, #32) todavía no son parte del caso. Cuando lo sean, se
suman como hoja nueva ("Remuneraciones") sin cambiar las otras dos.

**Recomendación:** estas columnas. Los valores salen con palabras ("Hombre", "Autónomo", "Sí"), nunca con códigos.

## Decisión 4 — Qué entradas se ofrecen

| Entrada | Qué hace | Pros | Contras | Costo |
|---------|----------|------|---------|-------|
| **E1. Abrir varios `.previsionar.json` a la vez, o el `.zip` de S2** | Cada archivo válido se agrega a "Mis casos" como caso **nuevo**. Antes de guardar se muestra un resumen por archivo: "se agrega" o "no se puede abrir: motivo" | Reutiliza `ArchivoDeCasos.Abrir` (misma validación y migración de versiones). Completa la ida y vuelta de S2: cambiar de PC con todos los casos en dos clics | Hay que poner límites al `.zip` (abajo). Puede duplicar casos si se importa dos veces (abajo) | Bajo |
| **E2. Plantilla de planilla (CSV)** | Botón "Descargar plantilla" (un CSV con solo los títulos de la hoja "Períodos"). El abogado la completa en Excel, la guarda (sigue siendo CSV) y la importa. Vista previa por caso con sus períodos y problemas fila por fila; el abogado confirma antes de guardar | Sirve para venir **de cualquier lado**: planillas propias del estudio, otros programas que exporten a Excel, y lo exportado por S1 (ida y vuelta). Leer CSV es simple y sin paquetes | El abogado tiene que acomodar sus columnas a las de la plantilla. Hay que tolerar las variantes de Excel (abajo) | Medio |
| E2'. Leer `.xlsx` directo | Igual que E2 sin "Guardar como CSV" | Un paso menos para el abogado | Leer `.xlsx` a mano es bastante más difícil (las fechas vienen como números, los textos en una tabla aparte, los estilos deciden qué es fecha). Probablemente pediría ClosedXML | Alto |
| E3. Formatos de Jáuregui o BlueCorp | Importar directo lo que exportan esos programas | Sería la forma más cómoda de migrar para quien los usa | **No hay formato público.** Programarlo sin un archivo real sería inventar. Depende de un ejemplo anonimizado | Desconocido |

**Recomendación: E1 y E2 ahora; E2' solo si los abogados lo piden; E3 cuando haya un archivo de ejemplo.**

### Reglas de la importación (E1 y E2)

- **Siempre con vista previa y confirmación**, como ADR 0011: nada entra a "Mis casos" sin que el abogado lo vea.
- **Nunca pisa nada:** cada caso entra como caso nuevo. No se modifica ni se borra ninguno existente.
- **Duplicados:** si un caso importado es idéntico a uno que ya está (mismos datos y mismos períodos), la vista previa
  lo marca "ya existe" y por defecto no se agrega (el abogado puede agregarlo igual). Se compara el JSON que generaría
  `ArchivoDeCasos.Guardar`, así que es exacto y no adivina parecidos.
- **Los resultados nunca se importan.** Lo importado termina siempre en un `CasoEnEdicion`, que no tiene lugar para
  resultados. Las columnas de resultados (si vienen de la hoja "Casos") se ignoran.
- **Se guarda aunque esté incompleto** (ADR 0007), pero la vista previa muestra los problemas. Un valor que no se
  entiende (por ejemplo, sexo "X" o una fecha "31/02/1990") **no se reemplaza por otro**: esa fila queda marcada y el
  abogado decide si importa el caso sin ese período o corrige la planilla.
- **Variantes de Excel que se aceptan en el CSV:** separador `;` o `,` (se detecta en la fila de títulos); UTF-8 con o
  sin BOM, y si el texto no es UTF-8 válido, la codificación que usa Excel en Windows al "Guardar como CSV" (Windows-1252,
  incluida en .NET); fechas `d/m/aaaa`, `dd/mm/aaaa` o `aaaa-mm-dd`; mayúsculas o minúsculas y con o sin tilde en
  "Sí/No", "Hombre/Mujer", "Relación de dependencia/Autónomo"; columnas en cualquier orden (se buscan por título) y
  columnas extra que se ignoran. Una columna obligatoria que falta es un error claro antes de mirar las filas.
- **Agrupación:** las filas con el mismo "N.º de caso" forman un caso. Si dentro de un mismo caso los datos de la
  persona no coinciden entre filas, el caso queda marcado con el problema (no se elige uno al azar).
- **Límites** (contra archivos enormes o "bombas zip"): CSV de hasta 5 MB; `.zip` de hasta 20 MB, 2.000 archivos
  como máximo y 1 MB por archivo descomprimido (el mismo límite que "Abrir archivo" hoy), comprobado mientras se lee.
- **Registro de actividad (ADR 0020):** solo cantidades ("se exportaron 34 casos a Excel", "se importaron 12, 2 con
  problemas"), nunca referencias ni empleadores.

## Decisión 5 — Privacidad (lo decide el responsable)

Los archivos exportados juntan en un solo lugar los datos de **todos** los clientes: referencia (suele ser el nombre),
fecha de nacimiento y empleadores.

- **La app no guarda copia:** el archivo se arma en memoria y se descarga como hoy se descarga un caso (sin archivos
  temporales; la carpeta `Guardado/` sigue siendo la única que escribe en disco).
- **Nombre del archivo sin datos del cliente:** `casos-AAAA-MM-DD.xlsx`, `casos-AAAA-MM-DD.zip`,
  `casos-previsionar-AAAA-MM-DD.zip`. Dentro del paquete S2: `caso-0001.previsionar.json`, `caso-0002…`.
- **Sin cifrar**, igual que el `.previsionar.json` y la copia de seguridad (ADR 0007 y 0012).
- **Aviso:** un texto fijo y visible en la sección, igual que el de la copia de seguridad: *"Los archivos exportados
  tienen los datos de todos sus casos y no están cifrados. Guárdelos en un lugar seguro."* Sin ventana de confirmación
  extra (la copia de seguridad, que tiene aún más datos, no la tiene).
- **La papelera no se exporta** en S1 ni S2: lo que el abogado borró no debería salir en un archivo nuevo. Quien quiera
  todo, incluida la papelera, tiene la copia de seguridad.
- **Se incluye la referencia:** sin ella los casos no se reconocen y la exportación no sirve para irse a otro programa.
- **Nada sale a internet.**

**Archivos de Jáuregui y BlueCorp:** se le pide al responsable que consiga, de un abogado que los use, un archivo
exportado con un **caso ficticio** (o anonimizado con el procedimiento de `docs/conocimiento/casos-dorados.md`), y
cualquier documentación del formato que tenga ese programa. Ese archivo **no entra al repo** salvo que el responsable lo
apruebe; si entra, solo con datos ficticios. Con eso se escribe un ADR corto o una ampliación de E2.

## Dónde vive cada cosa

```
src/PrevisionAR.Web/
  Planillas/                     NUEVO. Puro: sin disco, sin base, sin Blazor, sin red.
    Planilla.cs                  Hojas, columnas y celdas con tipo (texto, entero, fecha, sí/no). Sin dominio.
    EscritorDeXlsx.cs            Planilla → bytes de un .xlsx (ZipArchive sobre un MemoryStream). Sin dominio. Lo reutiliza #87.
    EscritorDeCsv.cs             Una hoja → texto CSV (BOM, ";", fechas dd/mm/aaaa, neutraliza fórmulas). Sin dominio.
    LectorDeCsv.cs               Texto CSV → filas por título de columna (separador, codificación, comillas). Sin dominio.
    TablasDeCasos.cs             Casos guardados → Planilla "Casos" + "Períodos". Llama a EvaluacionDeDerecho.Evaluar.
    ImportacionDePlanilla.cs     Filas de la plantilla → casos propuestos (CasoEnEdicion) con problemas por fila.
  Casos/
    PaqueteDeCasos.cs            NUEVO. Varios .previsionar.json ↔ un .zip (con los límites). Usa ArchivoDeCasos.Abrir.
  Guardado/
    BaseDeCasos.cs               + ContenidosActivos() (JSON tal cual, para S2) y creado_el en CasoActivo.
  Components/Pages/
    MisCasos.razor               Sección "Exportar e importar": botones, plantilla, vista previa y confirmación.
```

**Por qué `Planillas/` y no `Portabilidad/`:** el nombre dice qué hay adentro (planillas de entrada y salida), es el
lugar obvio para el escritor de Excel que va a pedir #87, y no se confunde con `Importacion/` (que es lo de ANSES).
El paquete de `.previsionar.json` va en `Casos/`, junto al único que conoce ese formato.

**Sin interfaces (puertos) nuevas:** no hay nada que reemplazar. Los escritores son dos clases concretas que reciben la
misma `Planilla`; no hace falta un `IExportador`. La base sigue siendo la de siempre y la descarga usa el mecanismo
existente (`descargas.js`).

Firmas de ejemplo (orientativas, no son código definitivo):

```csharp
/// <summary>Tabla genérica para exportar. No conoce casos ni el motor: la reutiliza #87.</summary>
public sealed record Planilla(IReadOnlyList<HojaDePlanilla> Hojas);
public sealed record HojaDePlanilla(string Nombre, IReadOnlyList<string> Columnas, IReadOnlyList<IReadOnlyList<Celda>> Filas);
public abstract record Celda;   // Texto, Entero, Fecha (DateOnly), SiNo, Vacia

public static class EscritorDeXlsx
{
    public static byte[] Escribir(Planilla planilla);
}

public static class EscritorDeCsv
{
    /// <summary>UTF-8 con BOM, ";" y fechas dd/mm/aaaa. Antepone ' a los textos que Excel tomaría como fórmula.</summary>
    public static string Escribir(HojaDePlanilla hoja);
}

public static class TablasDeCasos
{
    /// <summary>Recalcula cada caso con el motor. Un caso que no se puede abrir o calcular sale con su Observación.</summary>
    public static Planilla Armar(IReadOnlyList<CasoActivo> casos, string versionDeLaApp, DateOnly fechaDeExportacion);
}

public static class ImportacionDePlanilla
{
    public const string TitulosDeLaPlantilla = "N.º de caso;Referencia;Fecha de nacimiento;Sexo;...";

    /// <summary>Nunca lanza por el contenido del archivo. Devuelve casos propuestos y problemas por fila.</summary>
    public static PlanillaLeida Leer(byte[] contenido);
}

public static class PaqueteDeCasos
{
    public static byte[] Armar(IReadOnlyList<string> contenidosJson);
    public static IReadOnlyList<ArchivoDelPaquete> Abrir(Stream zip);   // cada uno con su AperturaDeCaso o su error
}
```

## Cómo se prueba

En `tests/PrevisionAR.Web.Tests/Planillas/` y `Casos/`, todo con datos ficticios escritos en el test y sin disco
(salvo los tests de `BaseDeCasos`, que ya usan un archivo temporal).

- **Excel:** se abre el `.xlsx` generado como `.zip` y se lee su XML con lo que trae .NET: están las partes que exige
  el formato, las dos hojas con sus títulos, las fechas como números con formato de fecha, ningún elemento de fórmula,
  `&`, `<`, comillas y tildes bien escapados, caracteres de control quitados. Un archivo de referencia fijo (ficticio)
  generado una vez y **abierto a mano en Excel, LibreOffice y Google Sheets** en el PR 1; el test compara contra él
  para que un cambio accidental se note.
- **CSV:** BOM presente, separador, comillas, saltos de línea dentro de una celda, neutralización de `= + - @`.
- **Ida y vuelta:** exportar la hoja "Períodos" a CSV y leerla con `ImportacionDePlanilla` da los mismos casos
  (mismo JSON de `ArchivoDeCasos.Guardar`). Exportar S2 y abrirlo con `PaqueteDeCasos` da los mismos contenidos, byte
  a byte.
- **Resultados:** la fila de un caso de ejemplo tiene los mismos números que muestra la pantalla para ese caso; un caso
  con fechas invertidas sale con Observación y sin resultados; un caso de una versión más nueva sale con "No se pudo
  abrir".
- **Importación:** separador `,` y `;`; archivo en Windows-1252; fechas en los tres formatos; columnas desordenadas y
  extra; columna obligatoria faltante; valor desconocido (no se reemplaza); datos de la persona distintos en un mismo
  caso; columnas de resultados presentes y que **no cambian nada**; duplicado marcado como "ya existe".
- **Límites del `.zip`:** demasiados archivos, archivo descomprimido de más de 1 MB, archivo que no es zip: mensaje
  claro y nada guardado.
- **Determinismo:** exportar dos veces los mismos casos con la misma fecha da los mismos bytes.

### Tests de arquitectura que cambian o se agregan

| Test | Dónde | Cambio | Qué protege |
|------|-------|--------|-------------|
| `EvaluacionDeDerecho_SoloEnHomeYEnCasosParaElChat` | `WebUsaElOrquestadorTests` | Se suma `TablasDeCasos.cs` a los permitidos (y se renombra, por ejemplo `EvaluacionDeDerecho_SoloEnLugaresConocidos`), con el porqué en el comentario: recalcula casos guardados, nunca texto del modelo | Que el motor siga llamándose en pocos lugares conocidos |
| `Planillas/` es puro | `CodigoPuroDeLaWebTests` | Se suman los patrones prohibidos `File.`, `Directory.`, `IJSRuntime`, `Microsoft.AspNetCore`, `Sqlite`, `HttpClient`, `Process` y `BaseDeCasos` para `Planillas` (`File.` también impide `ZipFile.`, que toca disco: se usa `ZipArchive` sobre memoria) | Que exportar e importar se prueben sin pantalla, sin disco y sin base |
| Escritores sin dominio | `CodigoPuroDeLaWebTests` (nuevo caso) | `Planilla.cs`, `EscritorDeXlsx.cs`, `EscritorDeCsv.cs` y `LectorDeCsv.cs` no contienen `PrevisionAR.Motor`, `CasoEnEdicion` ni `PrevisionAR.Web.Casos` | Que #87 pueda reutilizarlos sin arrastrar casos |
| `Casos/` sigue puro | Ya existe | Sin cambio: `PaqueteDeCasos` lo cumple | — |
| Solo `Guardado/` escribe en disco | Ya existe | Sin cambio: la exportación no escribe archivos | Que la app no deje copias de lo exportado |
| Lo importado no trae resultados | Revisión + firma | `ImportacionDePlanilla` devuelve `CasoEnEdicion`; se guarda con `BaseDeCasos.Guardar`, que solo acepta eso | Regla de ADR 0007: solo datos de entrada |

## Plan de implementación (PR chicos)

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, revisión del agente `revisor-de-codigo`,
diseño de la sección con el agente `disenador-ux-ui`, y `docs/guia-de-uso.md`, `docs/arquitectura.md`,
`docs/roadmap-tecnico.md` y `CLAUDE.md` (estructura) al día.

**PR 1 — Exportar todos a Excel** (tamaño M): `Planilla`, `EscritorDeXlsx`, `TablasDeCasos`, `creado_el` en
`CasoActivo`, botón en "Mis casos" con el aviso, tests de arquitectura de `Planillas/`.
Criterios: (1) con tres casos ficticios (uno incompleto), el archivo abre sin mensajes de reparación en Excel,
LibreOffice y Google Sheets; (2) la hoja "Casos" tiene una fila por caso activo y los mismos resultados que la pantalla;
el incompleto tiene su Observación; (3) la hoja "Períodos" tiene una fila por período; (4) los casos de la papelera no
salen; (5) el nombre del archivo no tiene datos del cliente; (6) no queda ningún archivo nuevo en la carpeta de datos.

**PR 2 — Todos en formato Previsión AR, ida y vuelta** (tamaño S): `PaqueteDeCasos`, `BaseDeCasos.ContenidosActivos`,
botón "Exportar todos en formato Previsión AR", "Abrir archivos" con selección múltiple (`.previsionar.json` o `.zip`),
resumen por archivo y confirmación, detección de duplicados.
Criterios: (1) exportar en una PC e importar en otra (o en una base vacía con `--CarpetaDeDatos`) deja los mismos casos
con los mismos resultados; (2) importar dos veces no duplica salvo que el abogado lo pida; (3) un archivo dañado dentro
del zip se informa y no impide los demás.

**PR 3 — CSV y plantilla** (tamaño M): `EscritorDeCsv`, `LectorDeCsv`, `ImportacionDePlanilla`, botones "Exportar a
CSV" (zip con `casos.csv` y `periodos.csv`) y "Descargar plantilla", importación con vista previa.
Por qué el CSV va acá y no en el PR 1: el CSV de períodos **es** la plantilla; escribirlo y leerlo en el mismo PR
garantiza que la ida y vuelta funcione desde el primer día.
Criterios: (1) descargar la plantilla, completarla en Excel con dos casos ficticios, guardar e importar: aparecen los dos
casos y calculan; (2) exportar a CSV, abrir `periodos.csv` en Excel y reimportarlo en una base vacía da los mismos casos;
(3) un empleador que empieza con `=` se ve igual en Excel y no se ejecuta como fórmula; (4) una fecha imposible se marca
en la vista previa y no se reemplaza.

**Prueba manual sugerida para el responsable (al terminar el PR 3):** cargar dos casos de ejemplo y guardarlos.
"Exportar todos a Excel", abrirlo y mirar las dos hojas. Después "Exportar todos en formato Previsión AR", vaciar los
casos (o usar otra PC) e importar ese `.zip`: los casos vuelven. Por último, descargar la plantilla, cargar un caso
inventado en Excel, guardar e importarlo.

## Consecuencias

- Un abogado puede irse con todos sus casos a una planilla o a otro programa, y volver o llegar desde una planilla, sin
  tipear de nuevo. "Sin encierro" pasa a ser una función visible del programa.
- Ningún paquete ni proyecto nuevo. La Web suma una carpeta pura (`Planillas/`) con un escritor de Excel propio que hay
  que mantener, y que #87 puede reutilizar.
- El motor se llama en un tercer lugar conocido (`TablasDeCasos.cs`). Si aparece un cuarto que recalcule casos
  guardados, se extrae una pieza común.
- Los archivos exportados juntan datos de todos los clientes, sin cifrar, bajo resguardo del abogado (como la copia de
  seguridad). La guía de uso lo explica.
- Queda abierto el camino para Jáuregui y BlueCorp, sujeto a conseguir un archivo de ejemplo.

## Notas de la implementación (2026-12-07)

- **Los tres PR del plan se hicieron en uno solo** (tres commits, uno por PR), para que el responsable pruebe todo junto.
- **`CasoActivo` no cambió:** en su lugar, `BaseDeCasos.ContenidosActivos()` devuelve `CasoParaExportar` (id, referencia,
  JSON tal cual, creado y modificado), del creado primero al último. Sirve a S1 (se abre y calcula en `TablasDeCasos`) y
  a S2 (se copia tal cual), y conserva la referencia de un caso que no se puede abrir.
- **`RevisionDeImportacion` vive en `Casos/`** y la usan E1 y E2. Un caso de la planilla con avisos (un período que no
  se pudo leer) aparece **sin marcar**: el abogado decide.
- **El apóstrofo del CSV sí se ve en Excel** (`'=Empresa…`): Excel no ejecuta la fórmula, pero muestra el apóstrofo. Es
  el precio de la protección; la importación lo quita. La guía lo explica.
- **Hoja "Acerca de"** (tercera hoja) en lugar de una primera fila de aviso: así la primera fila de "Casos" y "Períodos"
  son siempre los títulos y la hoja "Períodos" se guarda como CSV sin tocarla.
- **CSV exportado:** `casos-AAAA-MM-DD-csv.zip` con `casos.csv` y `periodos.csv`. Si se elige ese `.zip` en "Traer
  casos", el programa explica que hay que descomprimirlo y elegir `periodos.csv`.
- **Cambios por la revisión del agente `revisor-de-codigo`:**
  - Un caso con una fecha extrema (año 9999) ya no tira abajo la exportación: sale con su Observación. La plantilla
    rechaza fechas fuera de 1900–2100 como "no válidas".
  - `ContenidosActivos()` devuelve el error de la base junto con la lista (`ContenidosDeLaBase`): si la base no se puede
    leer, la pantalla lo dice y no descarga un archivo vacío ni importa sin detectar repetidos.
  - Un archivo dañado dentro del `.zip` falla solo; los demás se abren. Tope de 50 MB descomprimidos en total por
    paquete y de 50 MB entre todos los archivos elegidos juntos.
  - CSV: las comillas abren solo al principio de una celda (RFC 4180), y lo que no es UTF-8 se lee como Windows-1252
    (lo que usa Excel; `CodePagesEncodingProvider`, que viene con .NET), no Latin-1.
  - La plantilla acepta "N° de caso", "Nro. de caso" y "Número de caso", y avisa si "hasta" es anterior a "desde" (sin
    cambiar el dato).
  - El `.xlsx` escribe como texto las fechas anteriores al 01/03/1900 (Excel las corre un día o no las muestra).
  - Nombres dentro del paquete con cuatro cifras (`caso-0001`), para que el orden no se mezcle con más de 999 casos.
- **Diferencias con la decisión 3 que quedan así:** la edad sale en meses ("Edad cumplida (meses)", "Edad requerida
  (meses)"), igual que la usa el motor y el chat, para poder filtrar y comparar; "Creado el" y "Modificado el" salen como
  texto `dd/mm/aaaa hh:mm` en la hora de la PC (la planilla no tiene tipo fecha y hora; se suma si alguien lo pide).
- `TablasDeCasos` usa `Components/Formato.cs` (textos fijos, sin Blazor; ya tiene su test de pureza por el chat).
- **Prueba en Excel:** el `.xlsx` y el `periodos.csv` generados se abrieron en Excel de Microsoft 365 en Windows (hojas,
  fechas como fechas, tildes, textos con `&` y `<`, el `=` como texto). Falta probar LibreOffice y Google Sheets.

## Ampliación del 2026-12-20: plantilla para BlueCorp (issue #194)

Pedido del responsable: exportar las remuneraciones del PRPA en la plantilla con la que BlueCorp las importa, y darla
vacía. `Detalle/PlantillaParaBlueCorp` arma la planilla y el mismo `EscritorDeXlsx` la escribe. Para copiar la posición
fija de las celdas (títulos en B12 y C12, datos desde la fila 13, todo como texto), `HojaDePlanilla` suma dos opciones
con valor por defecto que no cambian las exportaciones existentes: `FilasDeArriba` (título e instrucciones) y
`ColumnaInicial`. Sin dependencias nuevas, sin logo ni textos de BlueCorp. El formato se dedujo de un ejemplo del
responsable que no se sube al repositorio; si BlueCorp cambia su importador, se ajusta la plantilla.

## Qué necesito que decida el responsable

1. **Formatos de salida:** ¿"Exportar todos a Excel" (`.xlsx`) como botón principal, "a CSV" como alternativa y
   "en formato Previsión AR" (`.zip` de `.previsionar.json`) para pasar a otra PC? *Recomendado: sí, los tres.*
2. **Sin paquetes nuevos:** ¿confirma escribir el Excel con lo que trae .NET (opción B) y no sumar ClosedXML? *Recomendado:
   sí; ClosedXML solo si un día hace falta leer `.xlsx`, con nueva consulta.*
3. **Importaciones:** ¿abrir varios archivos o el `.zip` (E1) y la plantilla en CSV (E2) ahora, y leer `.xlsx` directo
   solo si los abogados lo piden? *Recomendado: sí.*
4. **Duplicados al importar:** ¿marcarlos como "ya existe" y no agregarlos salvo que el abogado lo pida? *Recomendado: sí.*
5. **Resultados en la planilla:** ¿incluir los resultados recalculados (con versión, fecha y la aclaración de que son
   orientativos)? *Recomendado: sí; sin ellos, irse a otro programa obliga a recalcular todo a mano.*
6. **Privacidad:** ¿aviso fijo y visible en la sección (sin ventana extra), papelera fuera de la exportación, referencia
   incluida y archivos sin cifrar? *Recomendado: sí a las cuatro.*
7. **Jáuregui y BlueCorp:** ¿puede pedirle a un abogado que use alguno de esos programas un archivo exportado con un caso
   ficticio (y cualquier ayuda del programa que explique el formato)? *Recomendado: sí; hasta tenerlo, no se programa
   nada específico.*
8. **Orden:** ¿PR 1 (Excel), PR 2 (formato Previsión AR e importar varios) y PR 3 (CSV y plantilla), en ese orden?
   *Recomendado: sí; el PR 1 ya responde al pedido original.*
