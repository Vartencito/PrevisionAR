using System.Collections.Frozen;

namespace PrevisionAR.Web.Guardado;

/// <summary>
/// Esquema de la base (ADR 0012) y sus pasos de actualización. Cada versión es un SQL fijo: un paso ya publicado
/// nunca se modifica, porque las bases de los abogados ya lo tienen aplicado. La versión se guarda en
/// <c>PRAGMA user_version</c>.
/// </summary>
public static class EsquemaDeLaBase
{
    /// <summary>Versión del esquema que escribe esta versión de la app.</summary>
    public const int VersionActual = 2;

    /// <summary>
    /// Crea la versión 1. El caso se guarda como el mismo JSON del archivo <c>.previsionar.json</c> (ADR 0007):
    /// un solo formato y una sola migración. Las demás columnas son copias para listar y ordenar.
    /// </summary>
    public const string CrearVersion1 = """
        CREATE TABLE casos (
            id            INTEGER PRIMARY KEY,
            referencia    TEXT NOT NULL,
            contenido     TEXT NOT NULL,
            creado_el     TEXT NOT NULL,
            modificado_el TEXT NOT NULL,
            borrado_el    TEXT NULL
        );
        PRAGMA user_version = 1;
        """;

    /// <summary>
    /// De la versión 1 a la 2 (ADR 0019, decisión 4): registro de lo que salió de la PC con la opción C. Una fila por
    /// documento enviado, con las huellas de cada imagen. Sin imágenes, sin nombre de archivo y sin caso.
    /// </summary>
    public const string PasarAVersion2 = """
        CREATE TABLE envios_externos (
            id                INTEGER PRIMARY KEY,
            enviado_el        TEXT NOT NULL,
            destino           TEXT NOT NULL,
            modelo            TEXT NOT NULL,
            tipo_de_documento TEXT NOT NULL,
            cantidad          INTEGER NOT NULL,
            huellas           TEXT NOT NULL
        );
        PRAGMA user_version = 2;
        """;

    /// <summary>
    /// Pasos para llevar una base de la versión <c>n</c> a la <c>n + 1</c>, indexados por <c>n</c>. Un paso publicado
    /// no se cambia nunca; cada uno tiene su test que parte del SQL fijo de la versión anterior.
    /// </summary>
    public static readonly FrozenDictionary<int, string> Pasos = new Dictionary<int, string>
    {
        [1] = PasarAVersion2,
    }.ToFrozenDictionary();
}
