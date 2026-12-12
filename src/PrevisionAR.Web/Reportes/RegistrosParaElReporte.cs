using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Reportes;

/// <summary>Un archivo de registro listo para adjuntar: ya tapado y recortado. Es lo que ve el abogado y lo que viaja.</summary>
public sealed record RegistroAdjunto(string Nombre, string Contenido);

/// <summary>
/// Prepara los registros de actividad para adjuntarlos a "Reportar un problema" (ADR 0020, decisión 4): tapa CUIL, DNI,
/// correos y teléfonos (el detector del ADR 0016) y el usuario de Windows dentro de las rutas, y deja de cada archivo
/// solo el final. Código puro: recibe los textos ya leídos (los lee Guardado/), no toca el disco.
/// </summary>
public static partial class RegistrosParaElReporte
{
    /// <summary>Cuántos archivos se adjuntan como máximo (los más recientes). Igual en Codigo.gs.</summary>
    public const int MaximoDeArchivos = 4;

    /// <summary>Letras que se dejan de cada archivo (las últimas). Codigo.gs acepta un poco más, por el aviso de recorte.</summary>
    public const int LargoMaximoPorArchivo = 150_000;

    public const string ReemplazoDelUsuario = "[usuario]";

    public const string ReemplazoDeNumero = "[número quitado]";

    public const string AvisoDeRecorte = "[Se recortó el principio del archivo: se adjuntan solo las últimas líneas.]";

    /// <summary>Tapa, recorta y descarta los nombres que no son de un archivo de registro. Respeta el orden recibido.</summary>
    public static IReadOnlyList<RegistroAdjunto> Preparar(IEnumerable<(string Nombre, string Texto)> archivos)
    {
        ArgumentNullException.ThrowIfNull(archivos);
        return [.. archivos
            .Where(a => EsNombreDeRegistro(a.Nombre))
            .Take(MaximoDeArchivos)
            .Select(a => new RegistroAdjunto(a.Nombre, Recortar(Tapar(a.Texto))))];
    }

    /// <summary>"previsionar-2026-12-06.log". El buzón acepta solo nombres así.</summary>
    public static bool EsNombreDeRegistro(string nombre) => NombreDeRegistro().IsMatch(nombre);

    /// <summary>
    /// Datos personales y el usuario de Windows en las rutas, reemplazados. Además, toda tira de 7 dígitos o más
    /// (un DNI sin puntos que se coló en un error técnico): en el registro no hace falta ningún número tan largo.
    /// </summary>
    public static string Tapar(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        var sinUsuario = TaparCarpetasDeUsuario(texto);
        var sinDatos = DetectorDeDatosPersonales.Tapar(sinUsuario, DetectorDeDatosPersonales.Buscar(sinUsuario));
        return NumeroLargo().Replace(sinDatos, ReemplazoDeNumero);
    }

    // Se queda con el final (lo más reciente), cortando en un salto de línea para no dejar una línea a medias.
    private static string Recortar(string texto)
    {
        if (texto.Length <= LargoMaximoPorArchivo)
        {
            return texto;
        }

        var final = texto[^LargoMaximoPorArchivo..];
        var salto = final.IndexOf('\n', StringComparison.Ordinal);
        if (salto >= 0 && salto < final.Length - 1)
        {
            final = final[(salto + 1)..];
        }

        return AvisoDeRecorte + Environment.NewLine + final;
    }

    // Renglón por renglón: una ruta nunca cruza un salto de línea, y así el límite de tiempo de la expresión corre sobre
    // textos cortos. Sobre un registro entero de 150.000 caracteres, un servidor lento llegó a pasarse del segundo.
    private static string TaparCarpetasDeUsuario(string texto) =>
        string.Join('\n', texto.Split('\n').Select(renglon => renglon.IndexOfAny(['\\', '/']) < 0
            ? renglon // sin barras no puede haber una ruta
            : CarpetaDeUsuario().Replace(renglon, m => m.Groups["inicio"].Value + ReemplazoDelUsuario)));

    [GeneratedRegex(@"\d{7,}", RegexOptions.None, 1000)]
    private static partial Regex NumeroLargo();

    [GeneratedRegex(@"^previsionar-\d{4}-\d{2}-\d{2}\.log$", RegexOptions.None, 1000)]
    private static partial Regex NombreDeRegistro();

    // C:\Users\nombre\..., C:/Users/nombre/..., \\servidor\Users\nombre y /home/nombre/ (desarrollo en Linux).
    // El nombre llega hasta la próxima barra, con espacios ("Juan Pérez"): tapar de más no molesta, de menos sí.
    [GeneratedRegex(@"(?<inicio>(?:\b[A-Za-z]:|\\\\[^\\/\s]+)?[\\/](?:Users|Usuarios|Documents and Settings)[\\/]|/home/)(?<usuario>[^\\/\r\n""'<>|:*?]+)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex CarpetaDeUsuario();
}
