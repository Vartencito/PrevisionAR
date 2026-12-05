using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PrevisionAR.Asistente.Evidencia;

/// <summary>Resultado del control: si la respuesta se puede mostrar y, si no, qué no se encontró ("Ver por qué").</summary>
public sealed record ControlDeRespuesta(bool Aprobada, IReadOnlyList<string> NoEncontrados);

/// <summary>
/// Control determinístico de cada respuesta del modelo (ADR 0017, decisión 1). Puro.
///
/// Cada número y cada norma o regla de la respuesta tiene que figurar en lo que se le mandó al modelo (los hechos que
/// armó el programa y la pregunta). Así un cálculo propio de la IA, o una ley que el programa no usó, nunca llega a
/// los ojos del abogado. No detecta un razonamiento equivocado con números correctos: por eso el aviso fijo.
/// </summary>
public static partial class ControlDeLaRespuesta
{
    public static ControlDeRespuesta Controlar(string respuesta, string textoEnviado)
    {
        ArgumentNullException.ThrowIfNull(respuesta);
        ArgumentNullException.ThrowIfNull(textoEnviado);

        var enviado = Analizar(textoEnviado);
        var recibido = Analizar(SinNumerosDeLista(respuesta));

        var noEncontrados = new List<string>();
        foreach (var (original, norma) in recibido.Normas)
        {
            if (!enviado.Normas.Any(n => n.Normalizada == norma))
            {
                noEncontrados.Add(original);
            }
        }

        foreach (var (original, numero) in recibido.Numeros)
        {
            var esAnioDeUnaFecha = numero.Length == 4 && enviado.AniosDeFechas.Contains(numero);
            if (!enviado.Numeros.Any(n => n.Normalizado == numero) && !esAnioDeUnaFecha)
            {
                noEncontrados.Add(original);
            }
        }

        var distintos = noEncontrados.Distinct(StringComparer.Ordinal).ToList();
        return new ControlDeRespuesta(distintos.Count == 0, distintos);
    }

    /// <summary>Lo que se compara de un texto: normas, números (fechas incluidas) y los años de sus fechas.</summary>
    private sealed record Analisis(
        List<(string Original, string Normalizada)> Normas,
        List<(string Original, string Normalizado)> Numeros,
        HashSet<string> AniosDeFechas);

    /// <summary>
    /// Se sacan del texto, en este orden, las normas, las fechas, los meses con año y los números en palabras con
    /// unidad; lo que queda se lee como números sueltos. Así "Ley 27.705" no se controla dos veces y el día de una
    /// fecha no cuenta como número suelto.
    /// </summary>
    private static Analisis Analizar(string texto)
    {
        var normas = new List<(string, string)>();
        var numeros = new List<(string, string)>();
        var anios = new HashSet<string>(StringComparer.Ordinal);

        var resto = Norma().Replace(texto, m =>
        {
            normas.Add((m.Value, NormalizarNorma(m)));
            return " ";
        });
        resto = Fecha().Replace(resto, m =>
        {
            var anio = m.Groups["anio"].Value;
            numeros.Add((m.Value, $"{Entero(m.Groups["dia"].Value)}/{Entero(m.Groups["mes"].Value)}/{anio}"));
            anios.Add(anio);
            return " ";
        });
        resto = MesYAnio().Replace(resto, m =>
        {
            var anio = m.Groups["anio"].Value;
            numeros.Add((m.Value, $"{Entero(m.Groups["mes"].Value)}/{anio}"));
            anios.Add(anio);
            return " ";
        });
        resto = NumeroEnPalabras().Replace(resto, m =>
        {
            var valor = NumerosEnPalabras.Valor(m.Groups["numero"].Value);
            if (valor is null)
            {
                return m.Value;
            }

            numeros.Add((m.Value, valor.Value.ToString(CultureInfo.InvariantCulture)));
            return " ";
        });
        foreach (Match m in Numero().Matches(resto))
        {
            numeros.Add((m.Value, NormalizarNumero(m.Value)));
        }

        return new Analisis(normas, numeros, anios);
    }

    /// <summary>"1. Primero..." o "2) Después...": el número de la lista no es un dato.</summary>
    private static string SinNumerosDeLista(string texto) => NumeroDeLista().Replace(texto, "${sangria}");

    /// <summary>"Ley N° 24.241" → "ley 24241"; "art. 19" → "articulo 19"; "R002" → "R002".</summary>
    private static string NormalizarNorma(Match norma)
    {
        if (norma.Groups["regla"].Success)
        {
            return norma.Groups["regla"].Value.ToUpperInvariant();
        }

        var tipo = SinAcentos(norma.Groups["tipo"].Value).ToLowerInvariant() switch
        {
            "art." or "art" or "articulo" => "articulo",
            var otro => otro,
        };
        return $"{tipo} {norma.Groups["numero"].Value.Replace(".", string.Empty, StringComparison.Ordinal)}";
    }

    /// <summary>"24.241" → "24241"; "005" → "5"; "3,50" → "3,5". Una coma decimal se conserva.</summary>
    private static string NormalizarNumero(string numero)
    {
        var partes = numero.Replace(".", string.Empty, StringComparison.Ordinal).Split(',');
        var entero = Entero(partes[0]);
        if (partes.Length == 1)
        {
            return entero;
        }

        var decimales = partes[1].TrimEnd('0');
        return decimales.Length == 0 ? entero : $"{entero},{decimales}";
    }

    private static string Entero(string digitos)
    {
        var sinCeros = digitos.TrimStart('0');
        return sinCeros.Length == 0 ? "0" : sinCeros;
    }

    private static string SinAcentos(string texto)
    {
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        foreach (var letra in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(letra);
            }
        }

        return resultado.ToString();
    }

    // Una regla del programa (R002) o una norma con su número (Ley 24.241, Decreto N° 460/99, art. 19, artículo 19).
    [GeneratedRegex(@"(?<![\p{L}\d])(?:(?<regla>[Rr]\d{3})|(?<tipo>[Ll]ey|[Dd]ecreto|[Aa]rt[ií]culo|[Aa]rt\.?)\s*(?:[Nn][°º.]?\s*)?(?<numero>\d[\d.]*\d|\d)(?:/\d+)?)(?![\p{L}\d])")]
    private static partial Regex Norma();

    [GeneratedRegex(@"(?<![\p{L}\d/])(?<dia>\d{1,2})/(?<mes>\d{1,2})/(?<anio>\d{4})(?![\d/])")]
    private static partial Regex Fecha();

    [GeneratedRegex(@"(?<![\p{L}\d/])(?<mes>\d{1,2})/(?<anio>\d{4})(?![\d/])")]
    private static partial Regex MesYAnio();

    // Un número suelto: con puntos de miles (24.241) o sin ellos, con coma decimal opcional. No toma los dígitos
    // pegados a letras, como los alias de casos (C12) o de empleadores (E3).
    [GeneratedRegex(@"(?<![\p{L}\d])\d{1,3}(?:\.\d{3})+(?:,\d+)?(?![\p{L}\d])|(?<![\p{L}\d])\d+(?:,\d+)?(?![\p{L}\d])")]
    private static partial Regex Numero();

    // Números en palabras solo cuando van con una unidad de tiempo o de dinero: "dos años", "treinta y cinco meses",
    // "diez mil pesos". "Dos casos" no se controla. El vocabulario está en NumerosEnPalabras.
    [GeneratedRegex(@"(?<![\p{L}])(?<numero>(?:un|uno|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|trece|catorce|quince|diecis[eé]is|diecisiete|dieciocho|diecinueve|veinte|veinti[uú]n|veintiuno|veintiuna|veintid[oó]s|veintitr[eé]s|veinticuatro|veinticinco|veintis[eé]is|veintisiete|veintiocho|veintinueve|treinta|cuarenta|cincuenta|sesenta|setenta|ochenta|noventa|cien|ciento|doscientos|trescientos|cuatrocientos|quinientos|seiscientos|setecientos|ochocientos|novecientos|mil|mill[oó]n|millones)(?:\s+(?:y\s+)?(?:un|uno|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|trece|catorce|quince|diecis[eé]is|diecisiete|dieciocho|diecinueve|veinte|veinti[uú]n|veintiuno|veintiuna|veintid[oó]s|veintitr[eé]s|veinticuatro|veinticinco|veintis[eé]is|veintisiete|veintiocho|veintinueve|treinta|cuarenta|cincuenta|sesenta|setenta|ochenta|noventa|cien|ciento|doscientos|trescientos|cuatrocientos|quinientos|seiscientos|setecientos|ochocientos|novecientos|mil|mill[oó]n|millones))*)\s+(?:años?|mes(?:es)?|d[ií]as?|pesos)(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex NumeroEnPalabras();

    [GeneratedRegex(@"^(?<sangria>[ \t]*)\d{1,2}[.)](?=\s)", RegexOptions.Multiline)]
    private static partial Regex NumeroDeLista();
}
