# 0019 — Carga del PRPA y de la historia laboral desde PDF escaneados (tres lectores)

- **Estado:** Aceptada. El responsable eligió la dirección el 06/12/2026: las tres opciones, con la A por defecto (texto abajo). El diseño de este ADR lo propuso el agente `arquitecto-de-software`. Lo que sigue abierto está en "Pendiente del responsable" y no frena los primeros PR (por defecto rige la opción más prudente)
- **Fecha:** 2026-12-06
- **Relacionados:** issue #90, fichas R009 (#86) y R007, ADR 0011 (importación con propuesta y revisión), ADR 0012 (todo queda en la PC), ADR 0014 y 0017 (asistente de IA, proveedor local y externo, permiso de envío), ADR 0016 (detector de datos personales), ADR 0013 (instalador para Windows)

## Contexto

Pedido del responsable: que el abogado no cargue a mano las 120 remuneraciones del PRPA. Las lee el programa, el abogado las revisa y corrige, y recién ahí se calcula.

Lo que se aprendió con un PRPA real anonimizado (06/12/2026; los datos no están en el repo y se borraron después de cada prueba):

- **Llega como fotos** (escaneado con el celular y armado como PDF). No trae texto: la lectura directa del PDF (PdfPig, como el PDF de Mi ANSES) no alcanza. Las imágenes de cada página sí se pueden sacar con PdfPig (`page.GetImages()`, `TryGetPng` o los bytes JPEG tal cual).
- Cada mes es una línea con formato fijo: año, fecha desde, fecha hasta, cantidad de meses, moneda, importe original e importe actualizado. Desde la v0.3.0 el programa ya lee esas líneas pegadas como texto (R009, criterio 9).
- **Hay un control automático:** el detalle del beneficio trae la "Sumatoria de Remuneraciones". Si un número se lee mal, la suma no cierra y el programa lo avisa (R009, criterio 10). Así un error de lectura no pasa inadvertido.

### Prueba hecha (mismas 4 páginas de remuneraciones)

| Lector | Dónde corre | Líneas completas y correctas de 120 |
|---|---|---|
| Lector de texto de Windows (`Windows.Media.Ocr`, español) | En la PC, sin internet | **71** (60 %), sin rearmar renglones. Peor en la hoja más torcida; agrandar la imagen no mejoró (64 con ×2, 53 con ×3) |
| Modelo de visión grande en la nube | Fuera de la PC | **120** (100 %): la suma coincidió con la de ANSES y el promedio, al centavo |
| Modelo de visión local en Ollama | En la PC | No probado todavía (modelo de unos 6 GB) |

### Opciones que se presentaron

| Opción | Calidad | Privacidad | Costo y peso |
|---|---|---|---|
| **A. Lector de Windows** | ~60 % de las líneas; el resto se corrige a mano, marcado | Todo en la PC | Gratis, viene con Windows. El proyecto Web pasa a apuntar a Windows |
| **B. Modelo de visión local (Ollama)** | A medir | Todo en la PC | Gratis; descarga de varios GB y lento sin placa de video |
| **C. Modelo de visión en la nube** | La mejor medida (120/120) | Las imágenes salen de la PC | Pago por uso y una clave de un proveedor |

## Decisión del responsable (06/12/2026, textual)

> "implementá las 3 opciones, teniendo por defecto la opción A, la idea es que el abogado pueda subir las 120 remuneraciones en el pdf del prpa, además del historial laboral de la persona y, dependiendo de la calidad del modelo de IA o herramienta, se automatiza lo mas posible el calculo"

Precisiones dadas junto con la decisión:

- Si el PDF ya trae texto (PRPA digital), se lee con PdfPig, sin OCR.
- El resultado siempre es **texto** que va al cuadro de texto actual de R009; el abogado lo revisa; la IA nunca calcula (regla 5).
- Automatizar: completar también, desde la página "Detalle del beneficio" del mismo PDF, el Haber Rel. Dep., la Sumatoria de Remuneraciones y lo que se pueda del control del detalle (R007), y **calcular solo al terminar**.
- Lo mismo para la historia laboral: si su PDF no trae texto, se lee con el lector elegido y el texto pasa al importador existente (ADR 0011).
- Para C, el envío externo se habilita **solo con consentimiento explícito del abogado en cada envío, mostrando qué se manda**.

### Disparadores de `docs/arquitectura.md`

| Disparador | ¿Se cumple? | Por qué |
|---|---|---|
| IA | **Sí** (B y C) | Se usa el proyecto `PrevisionAR.Asistente` que ya existe (ADR 0014). No hace falta otro proyecto |
| Acceso a internet | **Sí** (C) | Se habilita la "fase externa" del proveedor del ADR 0014/0017, pero **por la misma clase con red** (`ProveedorCompatibleConOpenAI`). La Web no suma código de red |
| Privacidad y manejo de datos | **Sí** (C) | Las imágenes salen de la PC. Rige lo aprobado en el ADR 0014 (aviso al habilitar, confirmación en cada envío, tapado, registro con huella, clave cifrada) |
| Dependencias nuevas | **Sí, una de plataforma** (A) | La Web pasa a compilar para Windows (`net10.0-windows10.0.19041.0`). No es un `PackageReference`: el SDK de .NET trae la proyección de Windows (ver decisión 1). La clave de C se cifra con `DataProtectionProvider` de Windows (DPAPI, ya incluida en la proyección; no suma paquetes). El ADR 0014 había aprobado `ProtectedData`; el responsable aprobó el cambio el 06/12/2026 (ver Avance, PR 6) |
| Validación que junte todos los errores, value object, capa de aplicación | No | Lo leído entra por el mismo cuadro de texto y el mismo importador que hoy. El flujo "subir → leer → completar → calcular" es de una pantalla; no justifica un proyecto `Aplicacion` |
| Motor | **No** | El motor no cambia: recibe exactamente lo mismo que con el texto pegado |

## Regla central de este diseño

**Leer produce texto; el texto entra por el mismo camino que lo pegado a mano.** Ningún lector (A, B o C) llena el motor, la base ni los períodos: devuelve renglones de texto. El cuadro de remuneraciones (R009), los campos del detalle (R007) y el importador de la historia laboral (ADR 0011) son los únicos que traducen texto a datos, con su código determinístico y probado de siempre. Así la IA solo transcribe (regla 5) y lo que haya leído mal lo marca el lector de líneas o lo detecta la sumatoria de ANSES.

## Decisión 1 — Dónde vive el lector de Windows (A)

`Windows.Media.Ocr` solo existe si el proyecto compila para Windows (`net10.0-windows10.0.x`). El CI corre en Linux y el instalador se arma con un programa publicado desde Linux (`release.yml`, trabajo `publicar`).

| Opción | Pros | Contras | Costo |
|---|---|---|---|
| **1. Web y Web.Tests compilan siempre para Windows; el código de Windows vive en una sola carpeta** (recomendada) | Un solo sabor del programa: lo que prueba el CI es lo que se instala. Cambia una línea en dos `.csproj`. Ninguna compilación condicional | El programa queda atado a Windows (hoy ya solo se publica para Windows, ADR 0013). Hay que confirmar en el PR 1 que los tests de un ensamblado "para Windows" corren en Linux (no se usa WinForms ni WPF, así que deberían; si no, se pasa a la opción 2 sin otro ADR). El ejecutable crece unos MB (la proyección de Windows) | Bajo |
| 2. Compilación condicional: Windows solo si se pide (`-p:ConLectorDeWindows=true`) o si se compila en Windows | El programa sigue siendo portable | Dos sabores: el que se instala no es el que prueba el CI (hace falta un paso extra para compilarlo). La propiedad tiene que ir en Web y en Web.Tests a la vez, `#if` en `Program.cs`. Más difícil de entender para una sesión sin memoria | Medio |
| 3. Proyecto aparte `PrevisionAR.LectorDeWindows` | Aísla el código de Windows en un ensamblado | **No resuelve nada:** un proyecto `net10.0` no puede referenciar uno para Windows, así que la Web igual tendría que compilar para Windows. Un proyecto más sin beneficio | Medio |

**Recomendación y decisión: opción 1.**

- `src/PrevisionAR.Web/PrevisionAR.Web.csproj` y `tests/PrevisionAR.Web.Tests/PrevisionAR.Web.Tests.csproj`: `TargetFramework` = `net10.0-windows10.0.19041.0`, `SupportedOSPlatformVersion` = `10.0.17763.0` (corre en Windows 10 1809 o posterior) y `EnableWindowsTargeting` = `true` (para compilar en Linux). Motor, Asistente y sus tests **siguen en `net10.0`** (test de arquitectura).
- **Paquetes NuGet nuevos: ninguno.** El SDK de .NET descarga solo, al restaurar, el paquete de referencia `Microsoft.Windows.SDK.NET.Ref` (de Microsoft, parte del SDK, igual que los paquetes de referencia de ASP.NET); no aparece en el `.csproj` ni lo ve Dependabot. El programa publicado incluye `Microsoft.Windows.SDK.NET.dll` y `WinRT.Runtime.dll`: el PR 1 mide cuánto crece el instalador y lo anota.
- **Todo el código que toca Windows** vive en `src/PrevisionAR.Web/Lectura/Windows/OcrDeWindows.cs`. Antes de usar una API de Windows comprueba `OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)`; en Linux (CI) devuelve "no disponible" sin cargar nada de Windows.
- **Idioma:** usa el reconocedor de español si está instalado (`es-ES`, `es-AR` o cualquier `es-*`); si no, informa "Falta el idioma español del lector de Windows" con los pasos (Configuración de Windows → Hora e idioma → Idioma → Agregar español). Para ubicar renglones y fechas (decisión 5, recorte) sirve cualquier idioma instalado.

**Medido en el PR 1 (06/12/2026):** el zip del programa pasa de 48,6 MB (v0.3.0) a 56,9 MB (+8,3 MB, la proyección de Windows). En esta PC, con el español instalado, el lector leyó la imagen ficticia de prueba (`tests/PrevisionAR.Web.Tests/Lectura/Muestras/prpa-ficticio.png`) en unos 140 ms.

## Decisión 2 — Piezas y contratos

### Mapa

```
PDF (bytes) ──► Importacion/LectorDePdf ──► páginas con texto ─────────────────────────┐
                (PdfPig, puro)          └─► páginas sin texto: sus imágenes            │
                                                   │                                   │
                                                   ▼                                   │
                            Lectura/LecturaDeDocumento  (Preparar → [confirmación C] → Leer)
                                                   │ usa ILectorDeImagenes (el elegido en Configuración)
                         ┌─────────────────────────┼──────────────────────────────┐
                         ▼                         ▼                              ▼
          A: Lectura/LectorConOcrLocal   B y C: Lectura/LectorConModeloDeVision  (falso en tests)
             IOcrLocal ─► Lectura/Windows/    Asistente/Extraccion/TranscripcionDeImagenes
                OcrDeWindows                    └─► IProveedorDeIA (ProveedorCompatibleConOpenAI)
             Importacion/RenglonesDePalabras         B: Ollama en 127.0.0.1 · C: externo con permiso
                         │                         │
                         └──────────► renglones de texto por página ◄──────────────────┘
                                                   │
             ┌─────────────────────────────────────┴────────────────────────────┐
             ▼                                                                  ▼
  PRPA: Detalle/PaginasDelPrpa  (separa renglones de meses y página del detalle)  Historia laboral:
        Detalle/LecturaDelDetalle (Haber Rel. Dep., sumatoria, tiempos, PC, PAP)   el texto va al cuadro
             │                                                                  de Home.razor y a
             ▼                                                                  ImportadorDeHistoriaLaboral
  ControlDelDetalle.razor: cuadro de R009 + campos de R007 (todo editable) → calcula al terminar
```

### Contratos (firmas de ejemplo; los nombres finales pueden ajustarse en el PR)

```csharp
namespace PrevisionAR.Web.Importacion;

public enum FormatoDeImagen { Png, Jpeg }

/// <summary>La imagen de una página sin texto, tal como venía en el PDF (o pasada a PNG por PdfPig).</summary>
public sealed record ImagenDePagina(int NumeroDePagina, byte[] Bytes, FormatoDeImagen Formato);

/// <summary>PaginaDePdf suma sus imágenes: vacías si la página tiene texto.</summary>
public sealed record PaginaDePdf(int Numero, IReadOnlyList<string> Lineas, IReadOnlyList<ImagenDePagina> Imagenes);

/// <summary>Arma renglones con palabras ubicadas en la página. Puro. Lo usan LectorDePdf y el lector de Windows.</summary>
/// <param name="AnguloDelTexto">Grados que está girada la hoja (Windows lo informa); se endereza antes de agrupar.</param>
public static class RenglonesDePalabras
{
    public static IReadOnlyList<string> Armar(IReadOnlyList<PalabraUbicada> palabras, double anguloDelTexto);
}

/// <summary>Coordenadas con el eje vertical hacia abajo (como en una imagen). LectorDePdf invierte el del PDF.</summary>
public sealed record PalabraUbicada(string Texto, double Izquierda, double Arriba, double Ancho, double Alto);
```

```csharp
namespace PrevisionAR.Web.Lectura;

/// <summary>Lee el texto de imágenes de páginas. A, B o C según Configuración; uno falso en los tests.</summary>
public interface ILectorDeImagenes
{
    /// <summary>"Lector de texto de Windows (español)", "Modelo local: http://127.0.0.1:11434/v1 (modelo)".</summary>
    string Descripcion { get; }

    /// <summary>Verdadero si las imágenes salen de la PC (C). Lo calcula DireccionesLocales, nunca el usuario.</summary>
    bool EsExterno { get; }

    /// <summary>Si se puede usar ahora (idioma de Windows instalado, Ollama abierto, modelo descargado). No manda imágenes.</summary>
    Task<EstadoDelLector> Comprobar(CancellationToken cancelacion);

    /// <summary>Una página por vez, para mostrar el avance y poder cancelar. Nunca lanza por el contenido:
    /// los problemas vuelven en PaginaLeida.Problema. Externo sin permiso de esa imagen: no envía.</summary>
    Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

/// <param name="Lineas">Renglones tal cual se leyeron. Sin interpretar: eso lo hacen el cuadro de R009 y el importador.</param>
/// <param name="Problema">Si no es null, la página no se leyó y esto dice por qué, en palabras para el abogado.</param>
public sealed record PaginaLeida(int NumeroDePagina, IReadOnlyList<string> Lineas, string? Problema);

public abstract record EstadoDelLector
{
    public sealed record Listo : EstadoDelLector;
    public sealed record NoDisponible(string Motivo, IReadOnlyList<string> Pasos) : EstadoDelLector;
}

/// <summary>Lo que da el sistema operativo. Hoy solo Windows.Media.Ocr (OcrDeWindows); SinOcrLocal fuera de Windows.</summary>
public interface IOcrLocal
{
    EstadoDelLector Estado { get; }
    Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion);
    /// <summary>Recorta una zona y la devuelve como PNG (decisión 5: lo que se manda afuera).</summary>
    Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeLaImagen zona, CancellationToken cancelacion);
}

public sealed record PalabrasDeLaImagen(IReadOnlyList<PalabraUbicada> Palabras, double AnguloDelTexto, int Ancho, int Alto);

public sealed record ZonaDeLaImagen(int Izquierda, int Arriba, int Ancho, int Alto);

/// <summary>Arma el lector que eligió el abogado. Pura: recibe la configuración y las piezas.</summary>
public static class FabricaDeLectores
{
    public static ILectorDeImagenes Crear(ConfiguracionDeLectura configuracion, IOcrLocal ocr,
        Func<ConfiguracionDelProveedor, IProveedorDeIA> crearProveedor);
}

/// <summary>Orquesta un documento: qué páginas tienen texto, qué imágenes hay que leer y qué se mandaría afuera.</summary>
public static class LecturaDeDocumento
{
    /// <summary>Lee el PDF con PdfPig. Si el lector es externo, recorta y controla cada imagen (decisión 5).</summary>
    public static Task<DocumentoPreparado> Preparar(byte[] pdf, ILectorDeImagenes lector, IOcrLocal ocr, CancellationToken cancelacion);

    /// <summary>Lee las imágenes pendientes, una por una, informando el avance. Devuelve las páginas en orden,
    /// mezclando las que traían texto con las leídas.</summary>
    public static Task<DocumentoLeido> Leer(DocumentoPreparado documento, ILectorDeImagenes lector, PermisoDeEnvio? permiso,
        IProgress<int>? avance, CancellationToken cancelacion);
}

/// <param name="ParaEnviar">Solo para un lector externo: las imágenes exactas que irían afuera (ya recortadas).</param>
/// <param name="NoSeMandan">Páginas que no se pueden mandar afuera y por qué ("no se pudo recortar", "tiene un CUIL").</param>
public sealed record DocumentoPreparado(IReadOnlyList<PaginaDePdf> Paginas, IReadOnlyList<ImagenDePagina> ParaLeer,
    IReadOnlyList<ImagenDePagina> ParaEnviar, IReadOnlyList<string> NoSeMandan);

/// <param name="Lector">Descripción del lector y, si es un modelo, su nombre y la versión de las instrucciones: va al informe.</param>
public sealed record DocumentoLeido(IReadOnlyList<PaginaLeida> Paginas, string Lector, bool Cancelado)
{
    public string Texto { get; }            // todos los renglones, página tras página
    public IReadOnlyList<string> Problemas { get; }
}
```

```csharp
namespace PrevisionAR.Web.Detalle;

/// <summary>Del texto de un PRPA, separa los renglones de los meses y el texto de la página del detalle. Puro.</summary>
public static class PaginasDelPrpa
{
    /// <summary>Renglones que empiezan con un año o tienen una fecha dd.mm.aaaa: van al cuadro de R009 aunque estén
    /// incompletos (así RemuneracionesPegadas los marca). El resto (títulos, encabezados) se omite y se cuenta.</summary>
    public static PrpaSeparado Separar(IReadOnlyList<PaginaLeida> paginas);
}

public sealed record PrpaSeparado(string RenglonesDeMeses, int RenglonesOmitidos, IReadOnlyList<string> PaginaDelDetalle, int? NumeroDePaginaDelDetalle);

/// <summary>Busca en el texto del "Detalle del beneficio" los datos que pide R007 y R009. Puro y determinístico:
/// por rótulo ("Haber Rel. Dep.", "Sumatoria de Remuneraciones", ...). Lo que no encuentra queda vacío.</summary>
public static class LecturaDelDetalle
{
    public static DetalleLeido Leer(IReadOnlyList<string> renglones, int numeroDePagina);
}

/// <summary>Cada dato con el renglón de donde salió ("pág. 7: «Haber Rel. Dep. ...»"), para que el abogado lo compare.</summary>
public sealed record DetalleLeido(DatoLeido<decimal>? PromedioDependencia, DatoLeido<decimal>? SumatoriaDeRemuneraciones,
    DatoLeido<DateOnly>? FechaDeSolicitud, DatoLeido<decimal>? PcLiquidada, DatoLeido<decimal>? PapLiquidada,
    TiemposLeidos? Tiempos, IReadOnlyList<string> NoEncontrados);

public sealed record DatoLeido<T>(T Valor, string Origen);
```

Cambios en el Asistente (sigue sin referencias, ADR 0014):

```csharp
namespace PrevisionAR.Asistente.Proveedores;

/// <summary>Imagen para un modelo con visión. Va como "image_url" con una dirección data: en base64 (la API de OpenAI y
/// la de Ollama lo aceptan así).</summary>
public sealed record ImagenParaElModelo(byte[] Bytes, string TipoDeContenido);   // "image/png" o "image/jpeg"

/// <summary>Sin imágenes, el cuerpo del pedido queda idéntico byte a byte al de hoy (el chat no cambia).</summary>
public sealed record MensajeAlModelo(RolDelMensaje Rol, string Texto)
{
    public IReadOnlyList<ImagenParaElModelo> Imagenes { get; init; } = [];
}

/// <param name="ExternoAceptado">Verdadero solo si el abogado aceptó el aviso del ADR 0014 para esta dirección.
/// Falso por defecto: el chat (que no lo pone) sigue sin poder enviar afuera.</param>
public sealed record ConfiguracionDelProveedor(Uri Direccion, string Modelo, string? Clave, int VentanaEnTokens,
    TimeSpan TiempoMaximo, bool ExternoAceptado = false);
```

```csharp
namespace PrevisionAR.Asistente.Envios;

/// <summary>Permiso del abogado para mandar afuera pedidos concretos (ADR 0014, decisión 3b, punto 3). Guarda el
/// destino y la huella SHA-256 de cada pedido confirmado; no guarda el contenido.</summary>
public sealed class PermisoDeEnvio
{
    /// <summary>Solo lo llama la pantalla de confirmación (test de arquitectura).</summary>
    public static PermisoDeEnvio Conceder(Uri destino, IReadOnlyList<PedidoAlModelo> pedidosConfirmados);

    public bool Permite(Uri destino, PedidoAlModelo pedido);

    public IReadOnlyList<string> Huellas { get; }   // para el registro de envíos
}

/// <summary>Huella SHA-256 de un pedido: instrucciones, mensajes e imágenes, en un orden fijo. Pura.</summary>
public static class HuellaDelPedido
{
    public static string Calcular(PedidoAlModelo pedido);
}
```

```csharp
namespace PrevisionAR.Asistente.Extraccion;

/// <summary>Pide a un modelo con visión que transcriba una imagen renglón por renglón, sin calcular ni completar.
/// Instrucciones fijas y versionadas ("transcripcion-1"), con test que falla si cambian sin subir la versión.</summary>
public static class TranscripcionDeImagenes
{
    /// <summary>Puro: mismo contenido → mismo pedido (la huella del permiso depende de eso).</summary>
    public static PedidoAlModelo ArmarPedido(ImagenParaElModelo imagen);

    public static Task<Transcripcion> Transcribir(IProveedorDeIA proveedor, PedidoAlModelo pedido,
        PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

/// <param name="Lineas">Renglones de la respuesta, sin bloques de código ni líneas vacías. Nada más se "arregla".</param>
public sealed record Transcripcion(IReadOnlyList<string> Lineas, string Modelo, string VersionDeLasInstrucciones, ProblemaDelPedido? Problema);
```

Instrucciones al modelo (resumen): "Transcriba el texto de la imagen tal cual, un renglón por línea, en el mismo orden. Copie los números exactamente como se ven, con sus puntos y comas. No calcule, no sume, no complete datos que no se lean, no agregue explicaciones. Si un número no se lee, escriba [ilegible] en su lugar." Una respuesta cortada por largo, o con más de 200 renglones por página, es un problema y la página queda sin leer.

### Dónde vive cada responsabilidad

| Responsabilidad | Lugar | Puro (sin disco, red ni Blazor) |
|---|---|---|
| Texto e imágenes de cada página del PDF | `Web/Importacion/LectorDePdf.cs` (PdfPig, el único lugar con PdfPig) | Sí |
| Rearmar renglones con palabras ubicadas (enderezando la hoja) | `Web/Importacion/RenglonesDePalabras.cs` (lo usan el PDF digital y el lector de Windows) | Sí |
| Hablar con `Windows.Media.Ocr` y recortar imágenes | `Web/Lectura/Windows/OcrDeWindows.cs` (único archivo con APIs de Windows) | No (sistema operativo; sin disco ni red) |
| Elegir lector, orquestar, decidir qué se manda afuera | `Web/Lectura/` (`FabricaDeLectores`, `LecturaDeDocumento`, `RecorteParaEnvio`, los dos lectores, `SinOcrLocal`) | Sí, salvo que esperan a las interfaces |
| Transcribir con un modelo (instrucciones, lectura de la respuesta) | `Asistente/Extraccion/TranscripcionDeImagenes.cs` | Sí |
| Mandar el pedido (local o externo) | `Asistente/Proveedores/ProveedorCompatibleConOpenAI.cs` (sigue siendo la única clase con red del Asistente) | No (red) |
| Permiso y huella | `Asistente/Envios/` | Sí |
| Separar meses y página del detalle; leer los rótulos del detalle | `Web/Detalle/PaginasDelPrpa.cs`, `Web/Detalle/LecturaDelDetalle.cs` | Sí |
| Traducir texto a datos | Los de siempre: `Detalle/RemuneracionesPegadas`, `Detalle/DetalleEnEdicion`, `Importacion/ImportadorDeHistoriaLaboral` | Sí |
| Configuración del lector y clave cifrada | `Web/Guardado/ConfiguracionDeLectura.cs` (archivo `lectura.json`, aparte de `preferencias.json` y de `asistente.json`) y `Web/Lectura/CifradoDeLaClave.cs` (contrato) y `Web/Lectura/Windows/CifradoDeWindows.cs` (`DataProtectionProvider`, solo esa clase) | No (disco) |
| Registro de envíos externos | `Web/Guardado/BaseDeCasos.cs`, tabla `envios_externos` (esquema versión 2, ADR 0014 decisión 4) | No (disco) |
| Pantallas | `Components/Lectura/LecturaDePaginas.razor` (avance, cancelar, problemas), `Components/Lectura/ConfirmacionDeEnvio.razor`, `ControlDelDetalle.razor`, `Home.razor`, `Configuracion.razor` | — |

Por qué una interfaz `ILectorDeImagenes`: hay tres lectores reales hoy (A, B y C; B y C son la misma clase con distinta configuración, como el chat) y uno falso para probar el flujo sin Windows ni modelo. Por qué `IOcrLocal`: el código de Windows no corre en el CI; con la interfaz, todo lo que lo rodea (renglones, recorte, orquestación) se prueba en Linux con un OCR falso.

## Decisión 3 — Cómo se elige A, B o C (Configuración)

En "Configuración", una sección nueva **"Lectura de documentos escaneados"**, guardada en `lectura.json`:

| Opción | Qué se ve | Por defecto |
|---|---|---|
| **A. Lector de texto de Windows** (en esta PC, sin internet) | Estado: "Listo (español)" o "Falta el idioma español" con los pasos | **Elegida** |
| **B. Modelo de visión en esta PC** (Ollama) | Dirección (solo local: si no es de esta PC, se pide usar C), modelo, tiempo máximo por página, "Probar conexión" (lista de modelos, sin imágenes) | Dirección `http://127.0.0.1:11434/v1`; el modelo se elige al medir (PR 5), con licencia verificada en su ficha oficial |
| **C. Modelo de visión en internet** (las imágenes salen de la PC) | Dirección (`https://` y externa: se rechaza `http://` porque la clave viajaría sin cifrar), modelo, clave, la casilla del aviso del ADR 0014 y "Probar conexión" (solo al tocarla; pide la lista de modelos, sin imágenes) | Apagada. No se puede guardar sin marcar el aviso |

Aviso de C (ADR 0014, decisión 3b, punto 1, adaptado): "Las imágenes de los documentos que lea se van a enviar a {dirección}. Ese tercero puede guardarlas según sus condiciones. Usted es responsable de contar con autorización de su cliente. Antes de cada envío el programa le muestra exactamente qué imágenes se mandan."

- La clave se guarda cifrada con la cuenta de Windows (DPAPI con `DataProtectionProvider("LOCAL=user")`; el ADR 0014 había previsto `ProtectedData`, que exige un paquete nuevo; el responsable aprobó el cambio el 06/12/2026). Nunca se muestra entera ni va a los registros del programa.
- Si el lector elegido no está disponible al leer (por ejemplo, Ollama cerrado), la pantalla lo dice y ofrece leer con A en ese momento. **Nunca cambia sola a C.**
- La configuración del chat (`asistente.json`) no cambia: el modelo de visión puede ser otro que el del chat.

## Decisión 4 — Cómo se pide el consentimiento para C

1. El abogado sube el PDF. El programa lee con PdfPig las páginas con texto y prepara las imágenes (decisión 5). **Nada sale todavía.**
2. Aparece la confirmación (`Components/Lectura/ConfirmacionDeEnvio.razor`): destino, modelo, cantidad de imágenes y su tamaño total, y **cada imagen tal como se va a mandar** (en miniatura, ampliable), con una casilla por imagen para no mandarla. Debajo, las páginas que no se mandan y por qué. Botones "Enviar" y "Cancelar", con **Cancelar por defecto**. No existe "no volver a preguntar".
3. Al tocar "Enviar", la pantalla llama a `PermisoDeEnvio.Conceder(destino, pedidos de las imágenes marcadas)`. El proveedor externo manda **solo** pedidos cuya huella esté en el permiso y cuyo destino coincida; sin permiso devuelve "externo no habilitado" sin conectarse (así el chat, que nunca tiene permiso, sigue igual); con el permiso de otro contenido lanza (error de programación) sin conectarse.
4. Las páginas que no se mandaron se leen con A, en la PC.
5. Queda una fila en `envios_externos`: fecha y hora, destino, modelo, tipo de documento ("PRPA" o "historia laboral"), cantidad de imágenes y sus huellas. **Sin las imágenes, sin el nombre del archivo** (puede llevar el nombre del cliente) y sin caso (la pantalla del control no tiene caso).
6. El permiso vive solo mientras dura esa lectura (una variable de la pantalla) y se descarta al terminar.

## Decisión 5 — Tapado antes de mandar afuera (C)

El responsable decidió en el ADR 0014 que, antes de enviar afuera, **se tapan el CUIL, el DNI y el nombre**. En una foto no se puede tapar texto "por estructura" como en el chat; se hace así, en la PC y sin IA:

1. Con el lector de Windows (cualquier idioma instalado; solo hacen falta números y fechas) se ubican los renglones de la tabla: los que tienen una fecha `dd.mm.aaaa` (PRPA) o `dd/mm/aaaa` (historia laboral), o los rótulos del detalle del beneficio.
2. `RecorteParaEnvio` (puro) endereza las palabras con el ángulo de la hoja y arma los renglones igual que el lector (`RenglonesDePalabras`). Busca el **bloque más largo de renglones de tabla seguidos** (en el PRPA, con fecha desde y hasta; al menos 6; un renglón de otra cosa o un hueco grande corta el bloque). La zona es ese bloque con un margen chico, así una fecha suelta del encabezado o del pie no la estira. El encabezado (donde están el nombre, el CUIL y el número de beneficio) queda afuera; si alguna palabra de afuera del bloque cae dentro de la zona (hoja muy girada), la página **no se manda**.
3. Se vuelven a mirar las palabras **dentro** de la zona, renglón por renglón y de a pares de palabras vecinas (por si un CUIL quedó partido), con el detector de datos personales (ADR 0016). Si aparece algo con forma de CUIL de persona (20, 23, 24, 27) o DNI, esa página **no se manda**. Un empleador persona física también la frena: falla segura, se lee con A.
4. Una imagen recortada de más de 8 MB no se manda.
5. `IOcrLocal.Recortar` arma la imagen recortada (PNG). Esa es la que se muestra en la confirmación y la única que se manda.
6. Si no se pudo ubicar la tabla (hoja ilegible para el lector local), la página **no se manda** y se lee con A.

Límite conocido (se dice en la confirmación): un nombre escrito dentro de la tabla, o una nota al margen a la altura de un renglón, no se detecta. Por eso el abogado ve cada imagen antes de mandarla. En la historia laboral, los renglones llevan nombres y CUIT de empleadores: son datos del documento que el ADR 0014 ya aceptó enviar (lo tapado es lo de la persona).

## Decisión 6 — Automatizar al máximo sin que la IA calcule

En **"Control del detalle"** se suma, arriba, **"Abrir el PDF del PRPA"**:

1. Se lee el PDF (texto con PdfPig; imágenes con el lector elegido, con avance por página y "Cancelar").
2. `PaginasDelPrpa` separa los renglones de meses y la página del detalle. Los renglones van **al cuadro de texto de siempre**, a la vista y editables.
3. `LecturaDelDetalle` completa los campos que encuentra (Haber Rel. Dep., Sumatoria de Remuneraciones, fecha de solicitud, tiempos por tramo, PC y PAP liquidadas, Haber Autónomos si está). Cada campo completado muestra al lado "Leído del PDF, pág. N: «renglón»". Lo que no encontró queda vacío y listado ("Complete a mano: ...").
4. **Al terminar, calcula solo**: el promedio (R009) y, si hay datos suficientes, el control (R007). Es el mismo botón de siempre, apretado por el programa: si el abogado corrige algo, el resultado se borra y vuelve a calcular con su botón, como hoy.
5. El informe dice de dónde salieron los datos: "Datos leídos de un PDF con {lector} (modelo y versión de las instrucciones, si corresponde). Revíselos contra el documento." Y destaca el control de la sumatoria: si coincide, la lectura de los 120 meses quedó comprobada; si no coincide o no se encontró la sumatoria, **"La lectura no se pudo comprobar"** en lugar de un resultado limpio.

Por qué esto respeta la regla 5: el modelo solo transcribe; los números los interpreta código determinístico; el cálculo lo hace el motor con datos que el abogado ve y puede corregir; y la sumatoria de ANSES es un control independiente de cualquier error de lectura. El ADR 0014 pedía que "nada llegue al motor sin que el abogado lo acepte": acá el responsable pidió calcular solo, y se compensa con el rótulo de origen y el control de la sumatoria en el informe.

En la **pantalla de carga** (historia laboral): si el PDF tiene páginas sin texto, se leen con el lector elegido y el texto completo va al cuadro de importación de siempre; el abogado revisa la propuesta y toca "Agregar a la tabla" o "Reemplazar la tabla" como hoy (ADR 0011). **No se calcula solo**: ahí los datos pasan a ser el caso, y la aceptación del abogado sigue siendo obligatoria.

Límites de tamaño: un PDF de fotos pesa más que uno de Mi ANSES. Para documentos con imágenes, el máximo pasa a 30 MB y 30 páginas (se controla antes de abrirlo); cada imagen, hasta 10 MB.

### Ajuste del 12/12/2026: el PRPA "a la primera"

Pedido del responsable, después de probar la v0.5.0 con el PRPA de ejemplo: que alcance con subir el PRPA para tener
las remuneraciones, la PC, la PBU y la PAP, listas para exportar. Lo que se agregó:

- **B que no se puede usar → A.** Si eligió el modelo de visión y no se puede usar (Ollama cerrado, o un modelo que no
  lee imágenes, como pasó con `llama3.2:3b`), se lee con el lector de Windows, que también es local, y se avisa
  (`FabricaDeLectores.CrearParaLeer`). Con C no cambia nada: ahí rige su permiso.
- **Encabezado y liquidación** (`Detalle/EncabezadoDelPrpa.cs`): fecha inicial de pago (va a la fecha de solicitud,
  con aviso), tiempo tomado por tramo, Haber Autónomos (0,00 queda vacío) y la liquidación mensual (PBU, PC, PAP, zona
  austral). Si un importe no se leyó entero y el resto cierra con el TOTAL impreso, se completa con el total y se avisa.
- **Tope:** se carga el que aplicó ANSES según su propia sumatoria, citado así; el abogado lo puede cambiar por la base
  publicada (pregunta R009-6).
- **Calcula solo** el promedio, el control y el haber al pago del primer mes (con los valores oficiales de ese mes y la
  zona austral de la liquidación: ajuste del ADR 0023). Todo queda en los campos para corregirlo.
- **Exportar el cálculo a CSV**, además del Excel: las mismas hojas, seguidas en un archivo.

Verificado con el PRPA de CD-001 (fuera del repo): 120 meses, promedio, PC, PAP y haber de 01/2026 iguales a ANSES.

## Decisión 7 — Tests de arquitectura

| Test | Dónde | Qué protege |
|---|---|---|
| Motor, Asistente, Motor.Tests y Asistente.Tests siguen en `net10.0` (su `.csproj` no dice `windows`) | `Motor.Tests/Arquitectura` | Regla 3: el motor no depende del sistema operativo. El Asistente sigue portable |
| Las APIs de Windows (`Windows.` seguido de mayúscula, `WinRT`) solo aparecen en `Lectura/Windows/` | `Web.Tests/Arquitectura` (nuevo) | Un único lugar con código de Windows |
| `Lectura/` no menciona `PrevisionAR.Motor`, `EvaluacionDeDerecho`, `PromedioDeRemuneraciones`, `ControlDelDetalle.Controlar`, `BaseDeCasos`, `FilaPeriodo`, `CasoEnEdicion` | `CodigoPuroDeLaWebTests` (filas nuevas) | **Leer solo produce texto**: ningún lector llena el motor, la base ni el caso |
| `Lectura/` sin `File.`, `Directory.`, `IJSRuntime`, `Microsoft.AspNetCore`, `Sqlite`, `HttpClient`, `Process` | `CodigoPuroDeLaWebTests` (filas nuevas) | Sin disco ni red: la red de B y C pasa por el Asistente |
| `PermisoDeEnvio.Conceder` aparece solo en `Components/Lectura/ConfirmacionDeEnvio.razor` | `Web.Tests/Arquitectura` (nuevo) | El permiso solo lo crea la confirmación del abogado |
| `DataProtectionProvider` solo en `Lectura/Windows/` (lo cubre el test de plataforma: toda API de Windows va ahí); `lectura.json` solo en `Guardado/ConfiguracionDeLectura.cs` | `Web.Tests/Arquitectura` (nuevo; el de disco ya cubre lo segundo) | Un lugar obvio para la clave |
| `PdfPig` (`UglyToad`) solo en `Importacion/LectorDePdf.cs` | `Web.Tests/Arquitectura` (nuevo; lo pedía el ADR 0014) | Un lugar para leer PDF |
| `Red_FueraDeLasDosClasesConRed_NoAparece` (Web) y `Red_FueraDelProveedor_NoAparece` (Asistente) | Ya existen, **no cambian** | B y C no agregan clases con red |
| `RespuestaDelModelo_NoVuelveAlCasoNiAlMotor` | Ya existe, **no cambia** | El chat sigue igual. La transcripción usa `Transcripcion`, no `RespuestaDelModelo`, y la Web la recibe solo en `Lectura/LectorConModeloDeVision.cs` |

## Decisión 8 — Cómo se prueba sin Windows ni red

Todo en el CI (Linux), sin red, sin modelo y con el mismo resultado en cada corrida. Datos ficticios.

| Qué | Cómo |
|---|---|
| Imágenes del PDF | PDF ficticios armados en el test con PdfPig (`AddPng`, `AddJpeg`, con una imagen chica escrita como bytes en el test): página con texto → sin imágenes; página escaneada → su imagen; PDF mixto; imagen en un formato que no se puede extraer → problema informado; tamaño y páginas máximos |
| Renglones | Listas de palabras ubicadas a mano: tabla derecha, hoja girada 2° (enderezada), dos columnas, palabras partidas. Los tests actuales del PDF digital siguen pasando sin cambios al usar `RenglonesDePalabras` |
| Lector A | `LectorConOcrLocal` con un `OcrLocalFalso` que devuelve palabras fijas → renglones esperados; OCR no disponible → `NoDisponible` con pasos |
| Lectores B y C | `LectorConModeloDeVision` con el `ProveedorFalso`: transcripción → renglones; respuesta cortada, vacía o con más de 200 renglones → problema; externo sin permiso → cero pedidos |
| Proveedor | `ManejadorHttpFalso`: el cuerpo lleva la imagen como `image_url` con `data:image/png;base64,...`; **sin imágenes, el cuerpo es idéntico byte a byte al de hoy**; externo sin `ExternoAceptado` → cero pedidos; externo con `http://` → cero pedidos; externo sin permiso → cero pedidos y "no habilitado"; permiso de otro pedido u otro destino → lanza, cero pedidos; con el permiso del pedido → un pedido con `Authorization` |
| Permiso y huella | Misma imagen → misma huella; un byte distinto → otra huella; mismas instrucciones y otra imagen → otra huella |
| Recorte | Palabras ficticias con encabezado ("Apellido y nombre", un CUIL ficticio válido) y tabla: la zona excluye el encabezado; CUIL dentro de la zona → página que no se manda; sin renglones de tabla → no se manda |
| Orquestación | PDF digital → el lector no se llama nunca; mixto → se llama solo para las páginas escaneadas, en orden; cancelar a mitad → lo leído hasta ahí y "cancelado" |
| PRPA | Texto ficticio con encabezados, 120 meses (algunos incompletos) y la página del detalle: los meses van al cuadro (también los incompletos), los encabezados se omiten y se cuentan, y los campos del detalle salen con su renglón de origen. Los rótulos se copian del PRPA real (sin sus datos) |
| Configuración | `lectura.json` en una carpeta temporal: por defecto A; ida y vuelta; C sin aviso aceptado no se guarda; la clave no queda en claro (cifrador falso en el CI) |
| **Lector de Windows de verdad** | Un test en `Web.Tests` con una imagen ficticia guardada en el repo (renglones de PRPA inventados): en Windows con español, lee los renglones esperados; en Linux o sin el idioma, comprueba que devuelve `NoDisponible`. En el CI corre la segunda rama; la primera la corre la IA en su PC antes de cada PR que toque `Lectura/Windows/` |
| **Pruebas a mano** (fuera del CI, con el PRPA real, sin subir nada al repo) | A: contar renglones completos con el rearmado y el enderezado (base: 71 de 120). B: medir con uno o dos modelos de visión en Ollama (renglones correctos y minutos por página en CPU). C: un envío con confirmación, verificando que la imagen mandada no tenga el encabezado |

## Decisión 9 — Plan en PR chicos

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, revisión del agente `revisor-de-codigo` y docs al día. **Ninguno cambia `src/PrevisionAR.Motor`** (diff vacío).

| PR | Qué entrega | Tamaño | Criterios verificables |
|---|---|---|---|
| **1. Plataforma Windows y OCR local, sin pantalla** | TFM de Windows en Web y Web.Tests; `IOcrLocal`, `Lectura/Windows/OcrDeWindows` (palabras, ángulo y recorte), `SinOcrLocal`; tests de arquitectura de plataforma | M | El CI en Linux compila y corre todos los tests; el trabajo `instalador` de `release.yml` instala y abre el programa; con la imagen ficticia, en esta PC se leen los renglones esperados y en Linux da `NoDisponible`; se anota cuánto crece el instalador. Si los tests no corren en Linux, se aplica la opción 2 de la decisión 1 en este mismo PR |
| **2. Imágenes del PDF, renglones y lector A, sin pantalla** | `LectorDePdf` con imágenes y nuevos máximos; `RenglonesDePalabras` (compartido, con enderezado); `ILectorDeImagenes`, `LectorConOcrLocal`, `LecturaDeDocumento` (solo local), `FabricaDeLectores` (solo A) | M | Los tests actuales del PDF siguen iguales; PDF mixto → lector llamado solo en las escaneadas; hoja girada → renglones correctos |
| **3. PRPA en "Control del detalle" con A** (primera entrega útil) | "Abrir el PDF del PRPA", `PaginasDelPrpa`, `LecturaDelDetalle`, campos con origen, cálculo al terminar, rótulo de origen en el informe; "Configuración" con la sección y solo la opción A (estado del idioma) | M | Con el PRPA real (a mano): los renglones van al cuadro y los no leídos quedan marcados; el Haber Rel. Dep. y la sumatoria se completan con su renglón; al terminar se ve el promedio y la comparación; con la sumatoria distinta se ve "La lectura no se pudo comprobar". Guía de uso actualizada |
| **4. Historia laboral escaneada con A** | En la pantalla de carga, las páginas sin texto se leen con el lector elegido y van al cuadro de importación | S | PDF escaneado ficticio (en esta PC) → propuesta en la tabla de siempre, sin calcular; PDF digital → igual que hoy (el lector no se llama) |
| **5. Lector B (modelo de visión local)** | Imágenes en `MensajeAlModelo`; `Extraccion/TranscripcionDeImagenes` con instrucciones versionadas; `LectorConModeloDeVision`; opción B en "Configuración" con "Probar conexión" | M | Tests del cuerpo con imagen y del chat sin cambios; medición a mano con el PRPA real y uno o dos modelos (licencia y tamaño verificados en su ficha oficial); se propone el modelo por defecto con esos números |
| **6. Lector C sin pantalla** | `PermisoDeEnvio.Conceder` y `HuellaDelPedido`; proveedor externo (`ExternoAceptado`, solo `https`, permiso); `RecorteParaEnvio`; `Preparar` para externo; `CifradoDeLaClave` con `DataProtectionProvider` | M | Todos los casos de la guardia con cero pedidos donde corresponde; recorte sin encabezado; CUIL en la zona → no se manda; el chat sigue sin poder enviar afuera (test) |
| **7. Lector C con pantalla y registro** | Opción C en "Configuración" (aviso, clave), `ConfirmacionDeEnvio.razor`, tabla `envios_externos` (esquema versión 2), textos de privacidad (guía, "Configuración", instalador) | M | Cancelar → ningún pedido; enviar → una fila por documento con huellas y sin imágenes ni nombre de archivo; páginas no enviadas leídas con A; la guía dice la excepción a "no usa internet" |

**Avance (06/12/2026):**
- **PR 2 y 3 mezclados.** "Abrir el PDF del PRPA" completa los meses, el Haber Rel. Dep. y la sumatoria (si encuentra sus rótulos, en el mismo renglón o el siguiente), avisa los renglones mal leídos y los meses que faltan, y calcula R009. El rótulo de origen en el informe, el mensaje "La lectura no se pudo comprobar" y los tiempos, la fecha y la PC y PAP liquidadas quedan para cuando se pruebe con el PRPA real.
- **PR 4 y 5 juntos** (comparten la configuración): historia laboral escaneada con el lector elegido; lector B (`LectorConModeloDeVision`, instrucciones "transcripcion-1") y la sección "Lectura de PDF escaneados" en "Configuración" con A y B (`lectura.json`). B no tiene modelo por defecto: falta medirlo con el PRPA real, y eso requiere descargar un modelo de visión (permiso del responsable). El lector de Windows marca las columnas con cuatro espacios, como el lector de PDF con texto, para que el importador las separe.
- **PR 6 (lector C sin pantalla):** `PermisoDeEnvio.Conceder` con `HuellaDelPedido` (SHA-256 de versión, instrucciones, mensajes e imágenes); el proveedor manda a una dirección externa solo con `ExternoAceptado`, `https` y un permiso que cubra ese pedido y ese destino (si no, no se conecta); `RecorteParaEnvio` (bloque más largo de renglones de tabla seguidos, enderezado; un CUIL de persona o un DNI dentro frena la página; el CUIT de una empresa, 30/33/34, no); `IOcrLocal.Recortar` en Windows; `LecturaEnLaNube` (preparar sin red, tope de 8 MB por imagen, enviar con permiso para la dirección configurada, el resto con A); test de arquitectura: `PermisoDeEnvio.Conceder` solo en la confirmación del abogado. **Cambio respecto de este ADR:** la clave se cifra con `DataProtectionProvider` de Windows ("LOCAL=user", la misma protección DPAPI) en lugar de `ProtectedData`, porque `ProtectedData` exige un paquete NuGet nuevo y la proyección de Windows ya está en el programa. **Aprobado por el responsable el 06/12/2026.**
- **PR 7 (pantalla de C):** sección C en "Configuración" (dirección https, modelo, clave en campo de contraseña cifrada al guardar, aviso con la dirección, "Probar el lector" que solo pide la lista de modelos y revisa que esté el lector de Windows); componente `LectorDePaginasEscaneadas` en la carga y en el control del detalle, con la confirmación (cada imagen recortada, casillas, "Cancelar" por defecto; "Cancelar la lectura" con la confirmación abierta cuenta como cancelar); `LectorDeDocumentos.LeerConLaNube` concede el permiso solo con las páginas marcadas y anota el envío **antes** de mandarlo; registro `envios_externos` en `casos.db` (versión 2 del esquema: fecha, dirección, modelo, documento y huellas, sin imágenes). Si la clave guardada no se puede descifrar, no se lee y se avisa: nunca se cambia solo de lector. Textos de privacidad en la guía, "Configuración" y el instalador.

**Cómo lo prueba el responsable a mano (después del PR 3):** abrir "Control del detalle", tocar "Abrir el PDF del PRPA" y elegir el PRPA de prueba. Ver que el cuadro se llena con los meses, que los renglones mal leídos aparecen marcados para corregir, que el Haber Rel. Dep. y la sumatoria se completaron con el renglón de donde salieron, y que al final aparece el promedio con la comparación. Corregir los renglones marcados, tocar "Calcular el promedio" y ver que la suma coincide con la de ANSES.

## Consecuencias

- El abogado sube el PDF del PRPA (o de la historia laboral) y el programa completa todo lo que puede; lo que no se leyó bien queda marcado y la sumatoria de ANSES controla el resultado.
- **El programa pasa a ser solo para Windows** (ya se publicaba solo para Windows) y el ejecutable crece unos MB.
- La red sigue en las mismas tres clases. Con C, la promesa "no usa internet" suma una excepción explícita: solo con C elegida, con aviso aceptado, imágenes recortadas y confirmación en cada envío, registrada con huella.
- La fase externa del proveedor (ADR 0014 fase 4 y ADR 0017 PR 6 y 7) se construye acá; el chat la podrá usar después con su propio tapado y confirmación, sin cambiar el permiso.
- `CLAUDE.md` (estructura: carpeta `Lectura/`; TFM de Windows; alcance del MVP, que dejaba fuera el OCR) y `docs/roadmap-tecnico.md` se actualizan en los PR que correspondan, con el visto bueno del responsable para `CLAUDE.md`.
- Límites: la calidad de A depende de la foto (hojas torcidas o con sombra); B es lento en una PC sin placa de video; C cuesta por uso y depende del proveedor.

## Pendiente del responsable

El diseño no depende de estas respuestas: mientras no lleguen, rige lo que dice "Por defecto".

| # | Pregunta | Por qué es suya | Por defecto |
|---|---|---|---|
| 1 | En C, si una página no se pudo recortar (o tiene un CUIL dentro de la tabla), ¿se ofrece mandarla entera si el abogado la confirma viéndola? | Privacidad: el ADR 0014 pide tapar CUIL, DNI y nombre antes de enviar | **No**: esa página se lee con A, en la PC |
| 2 | ¿Qué proveedor y modelo en la nube se recomiendan en la guía para C? | Costo, condiciones de uso y privacidad de un tercero | La guía no recomienda ninguno: explica qué datos pide la pantalla |
