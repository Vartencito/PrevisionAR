namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Un archivo de una versión en GitHub Releases ("assets"), con lo que anuncia GitHub.</summary>
public sealed record ArchivoPublicado(string Nombre, Uri Descarga, long Tamanio);

/// <summary>Una versión de GitHub Releases. La marca "preliminar" no se lee: se ignora a propósito (ADR 0015, decisión 3).</summary>
public sealed record VersionEnGitHub(string Etiqueta, IReadOnlyList<ArchivoPublicado> Archivos);

/// <summary>
/// Qué hacer con las actualizaciones (ADR 0015, decisiones 2 y 3). Código puro: no consulta nada, solo decide.
/// </summary>
public abstract record DecisionDeActualizacion
{
    private DecisionDeActualizacion()
    {
    }

    /// <summary>No se sale a internet.</summary>
    public sealed record NoConsultar(string Motivo) : DecisionDeActualizacion;

    /// <summary>Se puede consultar GitHub: el programa instalado tiene una versión publicada y las actualizaciones activadas.</summary>
    public sealed record Consultar(VersionPublicada Actual) : DecisionDeActualizacion;

    public sealed record SinNovedades : DecisionDeActualizacion;

    public sealed record Descargar(VersionPublicada Version, ArchivoPublicado Instalador, ArchivoPublicado Huellas) : DecisionDeActualizacion;

    /// <summary>Nombre del instalador que publica release.yml (OutputBaseFilename del .iss; lo controla InstaladorTests).</summary>
    public static string NombreDelInstalador(VersionPublicada version) => $"PrevisionAR-{version.Etiqueta}-instalador-windows.exe";

    public static DecisionDeActualizacion AntesDeConsultar(ModoDeEjecucion modo, string versionActual, bool activadas)
    {
        if (modo == ModoDeEjecucion.Desarrollo)
        {
            return new NoConsultar("Es la versión de desarrollo.");
        }

        if (modo == ModoDeEjecucion.Zip)
        {
            return new NoConsultar("La versión sin instalar (.zip) no busca versiones nuevas: se actualiza a mano.");
        }

        if (!VersionPublicada.TryLeer(versionActual, out var actual))
        {
            return new NoConsultar("Es una versión de prueba, no una versión publicada.");
        }

        return activadas
            ? new Consultar(actual)
            : new NoConsultar("Las actualizaciones automáticas están desactivadas.");
    }

    /// <summary>
    /// Entre las versiones de GitHub, la mayor estrictamente más nueva que la actual, con forma "vX.Y.Z" y con su
    /// instalador y SHA256SUMS.txt. Nunca vuelve atrás (una versión vieja no abre una base nueva).
    /// </summary>
    public static DecisionDeActualizacion ConVersiones(VersionPublicada actual, IReadOnlyList<VersionEnGitHub> versiones)
    {
        Descargar? mejor = null;
        foreach (var version in versiones)
        {
            if (!EsEtiquetaPublicada(version.Etiqueta, out var numero) || numero <= actual || (mejor is not null && numero <= mejor.Version))
            {
                continue;
            }

            var instalador = Unico(version, NombreDelInstalador(numero));
            var huellas = Unico(version, HuellasPublicadas.NombreDelArchivo);
            if (instalador is not null && huellas is not null)
            {
                mejor = new Descargar(numero, instalador, huellas);
            }
        }

        return mejor ?? (DecisionDeActualizacion)new SinNovedades();
    }

    // En GitHub, las etiquetas de versión llevan la "v" adelante ("v0.4.1").
    private static bool EsEtiquetaPublicada(string etiqueta, out VersionPublicada version) =>
        VersionPublicada.TryLeer(etiqueta, out version) && etiqueta.StartsWith('v');

    private static ArchivoPublicado? Unico(VersionEnGitHub version, string nombre)
    {
        var archivos = version.Archivos.Where(a => a.Nombre == nombre).Take(2).ToList();
        return archivos.Count == 1 ? archivos[0] : null;
    }
}
