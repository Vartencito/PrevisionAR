using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que se pudo leer del texto pegado: los meses y las líneas que no se entendieron.</summary>
public sealed record RemuneracionesLeidas(IReadOnlyList<RemuneracionMensual> Meses, IReadOnlyList<string> NoLeidas);

/// <summary>
/// Lee las remuneraciones que el abogado pega (del PRPA, de una planilla o escritas a mano) para R009.
/// Una línea por mes, en uno de dos formatos:
/// - la línea del "Detalle de remuneraciones" del PRPA, tal cual: "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000"
///   (año, desde, hasta, cantidad de meses, moneda, importe original e importe actualizado);
/// - "MM/AAAA remuneración coeficiente", separados por espacios, tabulaciones o punto y coma (así quedan al copiar de Excel).
/// Solo traduce texto a datos: no calcula nada.
/// </summary>
public static partial class RemuneracionesPegadas
{
    private const string Ejemplo = "03/2020 125.000,50 1,234567";

    public static RemuneracionesLeidas Leer(string? texto)
    {
        var meses = new List<RemuneracionMensual>();
        var noLeidas = new List<string>();
        var lineas = (texto ?? string.Empty).Split('\n');
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (linea.Length == 0)
            {
                continue;
            }

            var (mes, problema) = LeerLinea(linea);
            if (mes is not null)
            {
                meses.Add(mes);
            }
            else
            {
                noLeidas.Add($"Línea {i + 1}: \"{linea}\". {problema}");
            }
        }

        return new RemuneracionesLeidas(meses, noLeidas);
    }

    private static (RemuneracionMensual? Mes, string? Problema) LeerLinea(string linea)
    {
        var prpa = LineaDelPrpa().Match(linea);
        if (prpa.Success)
        {
            return LeerLineaDelPrpa(prpa);
        }

        if (ComienzoDelPrpa().IsMatch(linea))
        {
            return (null, "Parece una línea del PRPA pero no se entiende. Tiene que ser año, fecha desde, fecha hasta, cantidad de meses, " +
                          "moneda, importe original e importe actualizado (por ejemplo: 2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000).");
        }

        // El "$" se quita antes de partir la línea: "$ 125.000,50" no son dos partes.
        var partes = Separadores().Split(linea.Replace("$", " ", StringComparison.Ordinal).Trim());
        var formato = $"Tiene que ser mes/año, remuneración y coeficiente (por ejemplo: {Ejemplo}).";
        if (partes.Length != 3)
        {
            return (null, formato);
        }

        var mes = MesYAnio().Match(partes[0]);
        if (!mes.Success)
        {
            return (null, formato);
        }

        foreach (var parte in partes[1..])
        {
            if (EsAmbiguo(parte))
            {
                return (null, $"\"{parte}\" puede leerse de dos maneras (miles o decimales). " +
                              "Escríbalo con coma decimal y punto de miles, por ejemplo 1.125,00 o 1,125.");
            }
        }

        if (Importe(partes[1]) is not { } remuneracion || Importe(partes[2]) is not { } coeficiente)
        {
            return (null, formato);
        }

        return (new RemuneracionMensual(
            int.Parse(mes.Groups["anio"].Value, CultureInfo.InvariantCulture),
            int.Parse(mes.Groups["mes"].Value, CultureInfo.InvariantCulture),
            remuneracion,
            coeficiente), null);
    }

    private static (RemuneracionMensual? Mes, string? Problema) LeerLineaDelPrpa(Match prpa)
    {
        var anio = int.Parse(prpa.Groups["anio"].Value, CultureInfo.InvariantCulture);
        var anioDesde = int.Parse(prpa.Groups["anioDesde"].Value, CultureInfo.InvariantCulture);
        var mes = int.Parse(prpa.Groups["mes"].Value, CultureInfo.InvariantCulture);
        if (anio != anioDesde)
        {
            return (null, $"El año {anio} no coincide con la fecha desde ({anioDesde}). Revise la línea.");
        }

        var cantidad = int.Parse(prpa.Groups["cantidad"].Value, CultureInfo.InvariantCulture);
        if (cantidad != 1)
        {
            return (null, $"La línea abarca {cantidad} meses: el promedio necesita una línea por mes.");
        }

        foreach (var importe in new[] { prpa.Groups["original"].Value, prpa.Groups["actualizado"].Value })
        {
            if (EsAmbiguo(importe))
            {
                return (null, $"\"{importe}\" puede leerse de dos maneras (miles o decimales). Revise la línea.");
            }
        }

        if (Importe(prpa.Groups["original"].Value) is not { } original || Importe(prpa.Groups["actualizado"].Value) is not { } actualizado)
        {
            return (null, "No se entienden el importe original y el actualizado. Revise la línea.");
        }

        return (RemuneracionMensual.DelPrpa(anio, mes, original, actualizado), null);
    }

    /// <summary>Si el renglón es (o empieza como) una línea del "Detalle de remuneraciones" del PRPA.</summary>
    public static bool EsLineaDelPrpa(string linea) => ComienzoDelPrpa().IsMatch(linea.Trim());

    /// <summary>
    /// Un solo punto o una sola coma seguidos de exactamente tres cifras ("1.125", "125,000") puede ser separador de miles
    /// o decimal, según venga de una planilla argentina o en inglés. No se adivina: se pide escribirlo sin ambigüedad.
    /// </summary>
    internal static bool EsAmbiguo(string texto) => UnSeparadorYTresCifras().IsMatch(Limpiar(texto));

    /// <summary>
    /// Lee un importe en formato argentino ("125.000,50") o en inglés ("125,000.50", "1.234567").
    /// Con punto y coma, el que aparece último es el decimal. Con varios del mismo, son de miles.
    /// Con uno solo, es decimal; si deja tres cifras después, es ambiguo y no se lee (ver <see cref="EsAmbiguo"/>).
    /// </summary>
    internal static decimal? Importe(string texto)
    {
        texto = Limpiar(texto);
        if (EsAmbiguo(texto))
        {
            return null;
        }

        var puntos = texto.Count(c => c == '.');
        var comas = texto.Count(c => c == ',');
        char? miles;
        char? decimales;
        if (puntos > 0 && comas > 0)
        {
            decimales = texto.LastIndexOf('.') > texto.LastIndexOf(',') ? '.' : ',';
            miles = decimales == '.' ? ',' : '.';
        }
        else if (puntos + comas == 0)
        {
            (miles, decimales) = (null, null);
        }
        else
        {
            var separador = puntos > 0 ? '.' : ',';
            (miles, decimales) = puntos + comas > 1 ? ((char?)separador, (char?)null) : ((char?)null, (char?)separador);
        }

        var cifras = miles is { } m ? $@"\d{{1,3}}(\{m}\d{{3}})*" : @"\d+";
        var parteDecimal = decimales is { } d ? $@"(\{d}\d+)?" : string.Empty;
        if (!Regex.IsMatch(texto, $"^{cifras}{parteDecimal}$"))
        {
            return null;
        }

        if (miles is { } sinMiles)
        {
            texto = texto.Replace(sinMiles.ToString(), string.Empty, StringComparison.Ordinal);
        }

        if (decimales is { } conPunto)
        {
            texto = texto.Replace(conPunto, '.');
        }

        return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor) ? valor : null;
    }

    private static string Limpiar(string texto) => texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();

    [GeneratedRegex(@"[\s;]+")]
    private static partial Regex Separadores();

    [GeneratedRegex(@"^(?<mes>\d{1,2})/(?<anio>\d{4})$")]
    private static partial Regex MesYAnio();

    [GeneratedRegex(@"^(?<anio>\d{4})\s+\d{2}\.(?<mes>\d{2})\.(?<anioDesde>\d{4})\s+\d{2}\.\d{2}\.\d{4}\s+(?<cantidad>\d+)\s+(?:[A-Za-z$]+\s+)?(?<original>[\d.,]+)\s+(?<actualizado>[\d.,]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex LineaDelPrpa();

    [GeneratedRegex(@"^\d{4}\s+\d{2}\.\d{2}\.\d{4}\s")]
    private static partial Regex ComienzoDelPrpa();

    [GeneratedRegex(@"^\d{1,3}[.,]\d{3}$")]
    private static partial Regex UnSeparadorYTresCifras();
}
