using System.Text;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Importacion;

/// <summary>
/// Pasa a texto los bytes de un .txt o .html abierto para importar. Un archivo guardado en Windows puede venir en
/// Latin-1 en vez de UTF-8; si se leyera mal, se romperían los acentos (y con ellos "Autónomo" y los nombres).
/// Código puro: sin disco.
/// </summary>
public static partial class TextoDelArchivo
{
    private static readonly UTF8Encoding Utf8Estricto = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Decodifica: UTF-8 si tiene la marca inicial o si los bytes son UTF-8 válido y el HTML no declara otra cosa;
    /// Latin-1 si el HTML declara un charset latino o si los bytes no son UTF-8 válido.
    /// </summary>
    public static string Decodificar(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ReadOnlySpan<byte> marcaUtf8 = [0xEF, 0xBB, 0xBF];
        if (bytes.AsSpan().StartsWith(marcaUtf8))
        {
            return Encoding.UTF8.GetString(bytes, marcaUtf8.Length, bytes.Length - marcaUtf8.Length);
        }

        // UTF-16 con marca: el "Unicode" del Bloc de notas.
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }

        // El charset se busca en los primeros bytes, que son ASCII en las dos codificaciones.
        var inicio = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 2048));
        if (CharsetLatino().IsMatch(inicio))
        {
            return Encoding.Latin1.GetString(bytes);
        }

        try
        {
            return Utf8Estricto.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }

    [GeneratedRegex(@"charset\s*=\s*[""']?\s*(iso-8859-1|iso-8859-15|latin-?1|windows-1252|cp1252)\b", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex CharsetLatino();
}
