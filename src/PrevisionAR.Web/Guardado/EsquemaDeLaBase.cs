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
    public const int VersionActual = 1;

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
    /// Pasos para llevar una base de la versión <c>n</c> a la <c>n + 1</c>, indexados por <c>n</c>. Vacío mientras
    /// exista solo la versión 1. Al sumar la versión 2: agregar <c>[1] = "ALTER TABLE ...; PRAGMA user_version = 2;"</c>,
    /// subir <see cref="VersionActual"/> y crear el test que parte del SQL fijo de la versión 1.
    /// </summary>
    public static readonly FrozenDictionary<int, string> Pasos = new Dictionary<int, string>().ToFrozenDictionary();
}
