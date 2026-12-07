using System.Text;

namespace PrevisionAR.Web.Planillas;

/// <summary>Una fila de datos del CSV, con su número de línea en el archivo (la de títulos es la 1).</summary>
public sealed record FilaDeCsv(int Numero, IReadOnlyList<string> Valores);

/// <summary>Lo leído: títulos y filas, o el motivo por el que no se pudo leer (nunca las dos cosas).</summary>
public sealed record LecturaDeCsv(IReadOnlyList<string> Titulos, IReadOnlyList<FilaDeCsv> Filas, string? Error)
{
    public static LecturaDeCsv Fallida(string error) => new([], [], error);
}

/// <summary>
/// Lee un CSV tolerando las variantes que deja Excel al "Guardar como CSV" (ADR 0022, decisión 4): separador <c>;</c> o
/// <c>,</c> (se detecta en la fila de títulos), UTF-8 con o sin BOM y, si el texto no es UTF-8 válido, Windows-1252 (lo
/// que usa Excel en Windows); comillas al principio de la celda, comillas dobles escapadas y saltos de línea dentro de una celda. Ignora las filas
/// vacías (Excel suele dejar ";;;;" al final). Sin dominio: no conoce casos. Nunca lanza por el contenido.
/// </summary>
public static class LectorDeCsv
{
    /// <summary>Tamaño máximo que se acepta (una planilla de miles de períodos pesa bastante menos).</summary>
    public const long TamanioMaximoEnBytes = 5L * 1024 * 1024;

    public const string MensajeVacio = "El archivo está vacío: tiene que tener una fila de títulos.";

    public const string MensajeGrande = "El archivo supera 5 MB: no parece una planilla de casos.";

    public const string MensajeComillas = "El archivo tiene unas comillas sin cerrar: revise que lo guardó como CSV.";

    // Lo que usa Excel en Windows al "Guardar como CSV" sin UTF-8 (página de códigos ANSI 1252: incluye “ ” – … €).
    // Viene con .NET; solo hay que registrarla.
    private static readonly Encoding Windows1252 = CrearWindows1252();

    private static Encoding CrearWindows1252()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }

    private static readonly UTF8Encoding Utf8Estricto = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Lee el archivo.</summary>
    public static LecturaDeCsv Leer(byte[] contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        if (contenido.LongLength > TamanioMaximoEnBytes)
        {
            return LecturaDeCsv.Fallida(MensajeGrande);
        }

        var texto = Decodificar(contenido);
        if (string.IsNullOrWhiteSpace(texto))
        {
            return LecturaDeCsv.Fallida(MensajeVacio);
        }

        var separador = DetectarSeparador(texto);
        var renglones = Separar(texto, separador);
        if (renglones is null)
        {
            return LecturaDeCsv.Fallida(MensajeComillas);
        }

        var conDatos = renglones.Where(r => r.Valores.Any(v => !string.IsNullOrWhiteSpace(v))).ToList();
        if (conDatos.Count == 0)
        {
            return LecturaDeCsv.Fallida(MensajeVacio);
        }

        return new LecturaDeCsv([.. conDatos[0].Valores.Select(v => v.Trim())], conDatos.Skip(1).ToList(), null);
    }

    private static string Decodificar(byte[] contenido)
    {
        var preambulo = Encoding.UTF8.GetPreamble();
        if (contenido.AsSpan().StartsWith(preambulo))
        {
            return Encoding.UTF8.GetString(contenido, preambulo.Length, contenido.Length - preambulo.Length);
        }

        try
        {
            return Utf8Estricto.GetString(contenido);
        }
        catch (DecoderFallbackException)
        {
            return Windows1252.GetString(contenido);
        }
    }

    // Cuenta ; y , fuera de comillas en la primera línea. Si empatan, punto y coma (lo que usa Excel en Argentina).
    private static char DetectarSeparador(string texto)
    {
        int puntoYComa = 0, coma = 0;
        var entreComillas = false;
        foreach (var c in texto)
        {
            if (c == '"')
            {
                entreComillas = !entreComillas;
            }
            else if (!entreComillas && (c == '\n' || c == '\r'))
            {
                break;
            }
            else if (!entreComillas && c == ';')
            {
                puntoYComa++;
            }
            else if (!entreComillas && c == ',')
            {
                coma++;
            }
        }

        return coma > puntoYComa ? ',' : ';';
    }

    // Separa en renglones y celdas respetando las comillas. Nulo si quedan comillas sin cerrar.
    private static List<FilaDeCsv>? Separar(string texto, char separador)
    {
        var filas = new List<FilaDeCsv>();
        var valores = new List<string>();
        var celda = new StringBuilder();
        var entreComillas = false;
        var linea = 1;
        var lineaDeInicio = 1;

        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (entreComillas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    celda.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    entreComillas = false;
                }
                else
                {
                    linea += c == '\n' ? 1 : 0;
                    celda.Append(c);
                }
            }
            else if (c == '"' && celda.Length == 0)
            {
                // RFC 4180: las comillas abren solo al principio de la celda; en otro lugar son parte del texto (Local 5").
                entreComillas = true;
            }
            else if (c == separador)
            {
                valores.Add(celda.ToString());
                celda.Clear();
            }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n')
                {
                    i++;
                }

                valores.Add(celda.ToString());
                celda.Clear();
                filas.Add(new FilaDeCsv(lineaDeInicio, valores));
                valores = [];
                linea++;
                lineaDeInicio = linea;
            }
            else
            {
                celda.Append(c);
            }
        }

        if (entreComillas)
        {
            return null;
        }

        if (celda.Length > 0 || valores.Count > 0)
        {
            valores.Add(celda.ToString());
            filas.Add(new FilaDeCsv(lineaDeInicio, valores));
        }

        return filas;
    }
}
