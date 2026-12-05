namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Cómo corre el programa (ADR 0015, decisión 2): solo la versión instalada consulta si hay versiones nuevas.</summary>
public enum ModoDeEjecucion
{
    /// <summary><c>dotnet run</c>: nunca consulta.</summary>
    Desarrollo,

    /// <summary>Versión .zip "sin instalar", o cualquier carpeta que no sea la del instalador: nunca consulta.</summary>
    Zip,

    /// <summary>Instalado con el instalador en <c>%LOCALAPPDATA%\Programs\PrevisionAR</c>.</summary>
    Instalado,
}

/// <summary>
/// Decide el modo comparando rutas como texto, sin leer el disco. Una ruta equivalente escrita de otra forma (nombre
/// corto 8.3, enlace simbólico) se toma como zip: en la duda, no se consulta.
/// </summary>
public static class ModosDeEjecucion
{
    /// <summary>Carpeta del programa instalado, relativa a <c>%LOCALAPPDATA%</c>. Fija en el .iss (DefaultDirName, DisableDirPage).</summary>
    public static readonly string[] CarpetaDelInstalador = ["Programs", "PrevisionAR"];

    public static ModoDeEjecucion Detectar(bool esDesarrollo, string carpetaDelPrograma, string carpetaLocalDeAplicaciones)
    {
        if (esDesarrollo)
        {
            return ModoDeEjecucion.Desarrollo;
        }

        var instalada = string.Join('\\', [Normalizar(carpetaLocalDeAplicaciones), .. CarpetaDelInstalador]);
        return string.Equals(Normalizar(carpetaDelPrograma), Normalizar(instalada), StringComparison.OrdinalIgnoreCase)
            ? ModoDeEjecucion.Instalado
            : ModoDeEjecucion.Zip;
    }

    // Comparación de texto, igual en Windows y en Linux (los tests corren en Linux): barras unificadas y sin la final.
    private static string Normalizar(string carpeta) => carpeta.Trim().Replace('/', '\\').TrimEnd('\\');
}
