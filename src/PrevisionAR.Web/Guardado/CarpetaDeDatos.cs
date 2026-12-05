namespace PrevisionAR.Web.Guardado;

/// <summary>
/// Dónde queda la base de casos (ADR 0012, decisión 4): <c>%LOCALAPPDATA%\PrevisionAR\casos.db</c>. Es la carpeta de
/// Windows para datos de cada usuario: no pide permisos, no se sube a OneDrive y no se pierde al actualizar el programa.
/// Nunca dentro de la carpeta del programa.
/// </summary>
public static class CarpetaDeDatos
{
    public const string NombreDeLaCarpeta = "PrevisionAR";

    public const string ArchivoDeLaBase = "casos.db";

    /// <summary>En desarrollo (<c>dotnet run</c>) se usa otro archivo, para no mezclar pruebas con casos reales en la misma PC.</summary>
    public const string ArchivoDeDesarrollo = "casos-desarrollo.db";

    /// <summary>Ruta completa de la base.</summary>
    /// <param name="carpetaConfigurada">Valor de <c>--CarpetaDeDatos</c>, o nulo para usar la carpeta por defecto.</param>
    /// <param name="carpetaLocalDeAplicaciones">La carpeta de datos locales del usuario (en Windows, <c>%LOCALAPPDATA%</c>).</param>
    /// <param name="esDesarrollo">Si la app corre en modo desarrollo.</param>
    public static string RutaDeLaBase(string? carpetaConfigurada, string carpetaLocalDeAplicaciones, bool esDesarrollo)
    {
        var carpeta = string.IsNullOrWhiteSpace(carpetaConfigurada)
            ? Path.Combine(carpetaLocalDeAplicaciones, NombreDeLaCarpeta)
            : carpetaConfigurada;
        return Path.GetFullPath(Path.Combine(carpeta, esDesarrollo ? ArchivoDeDesarrollo : ArchivoDeLaBase));
    }

    /// <summary>Si la ruta queda dentro de la carpeta del programa (se perdería o duplicaría al actualizar).</summary>
    public static bool EstaDentroDe(string rutaDeLaBase, string carpetaDelPrograma)
    {
        var programa = Path.TrimEndingDirectorySeparator(Path.GetFullPath(carpetaDelPrograma)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(rutaDeLaBase).StartsWith(programa, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }
}
