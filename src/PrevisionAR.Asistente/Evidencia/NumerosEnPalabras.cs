using System.Globalization;
using System.Text;

namespace PrevisionAR.Asistente.Evidencia;

/// <summary>
/// Pasa a cifras un número escrito en palabras ("treinta y cinco" → 35, "diez mil" → 10000), para que
/// <see cref="ControlDeLaRespuesta"/> lo controle igual que uno en cifras. Puro.
/// </summary>
internal static class NumerosEnPalabras
{
    private static readonly Dictionary<string, long> Valores = new(StringComparer.Ordinal)
    {
        ["un"] = 1, ["uno"] = 1, ["una"] = 1, ["dos"] = 2, ["tres"] = 3, ["cuatro"] = 4, ["cinco"] = 5,
        ["seis"] = 6, ["siete"] = 7, ["ocho"] = 8, ["nueve"] = 9, ["diez"] = 10, ["once"] = 11, ["doce"] = 12,
        ["trece"] = 13, ["catorce"] = 14, ["quince"] = 15, ["dieciseis"] = 16, ["diecisiete"] = 17,
        ["dieciocho"] = 18, ["diecinueve"] = 19, ["veinte"] = 20, ["veintiun"] = 21, ["veintiuno"] = 21,
        ["veintiuna"] = 21, ["veintidos"] = 22, ["veintitres"] = 23, ["veinticuatro"] = 24, ["veinticinco"] = 25,
        ["veintiseis"] = 26, ["veintisiete"] = 27, ["veintiocho"] = 28, ["veintinueve"] = 29, ["treinta"] = 30,
        ["cuarenta"] = 40, ["cincuenta"] = 50, ["sesenta"] = 60, ["setenta"] = 70, ["ochenta"] = 80,
        ["noventa"] = 90, ["cien"] = 100, ["ciento"] = 100, ["doscientos"] = 200, ["trescientos"] = 300,
        ["cuatrocientos"] = 400, ["quinientos"] = 500, ["seiscientos"] = 600, ["setecientos"] = 700,
        ["ochocientos"] = 800, ["novecientos"] = 900,
    };

    /// <summary>Null si alguna palabra no es un número.</summary>
    public static long? Valor(string palabras)
    {
        long total = 0;
        long actual = 0;
        foreach (var palabra in SinAcentos(palabras).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (palabra)
            {
                case "y":
                    break;
                case "mil":
                    total += (actual == 0 ? 1 : actual) * 1_000;
                    actual = 0;
                    break;
                case "millon" or "millones":
                    // "un millón" → 1.000.000; "mil millones" → 1.000.000.000; "dos mil tres millones" → 2.003.000.000.
                    total = (total + actual == 0 ? 1 : total + actual) * 1_000_000;
                    actual = 0;
                    break;
                default:
                    if (!Valores.TryGetValue(palabra, out var valor))
                    {
                        return null;
                    }

                    actual += valor;
                    break;
            }
        }

        return total + actual;
    }

    private static string SinAcentos(string texto)
    {
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        foreach (var letra in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(char.IsWhiteSpace(letra) ? ' ' : letra);
            }
        }

        return resultado.ToString();
    }
}
