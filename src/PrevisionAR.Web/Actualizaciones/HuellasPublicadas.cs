using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Lee el SHA256SUMS.txt que publica release.yml (formato de <c>sha256sum</c>). Código puro.</summary>
public static partial class HuellasPublicadas
{
    public const string NombreDelArchivo = "SHA256SUMS.txt";

    /// <summary>
    /// Huella (64 caracteres hexadecimales, en minúsculas) del archivo con ese nombre exacto, o null si no está, si
    /// aparece más de una vez o si su huella no tiene el largo correcto. Ante cualquier duda, null: no se instala.
    /// </summary>
    public static string? HuellaDe(string contenidoDeSha256Sums, string nombreDelArchivo)
    {
        var lineas = contenidoDeSha256Sums.ReplaceLineEndings("\n").Split('\n')
            .Select(l => Linea().Match(l.Trim()))
            .Where(m => m.Success && m.Groups["nombre"].Value == nombreDelArchivo)
            .ToList();
        if (lineas.Count != 1)
        {
            return null;
        }

        var huella = lineas[0].Groups["huella"].Value;
        return huella.Length == 64 && huella.All(char.IsAsciiHexDigit) ? huella.ToLowerInvariant() : null;
    }

    // "<huella>  <archivo>" (modo texto) o "<huella> *<archivo>" (modo binario).
    [GeneratedRegex(@"^(?<huella>\S+) [ *](?<nombre>.+)$", RegexOptions.None, 1000)]
    private static partial Regex Linea();
}
