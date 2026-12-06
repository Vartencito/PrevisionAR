using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que se pudo leer del texto pegado: los meses y las líneas que no se entendieron.</summary>
public sealed record RemuneracionesLeidas(IReadOnlyList<RemuneracionMensual> Meses, IReadOnlyList<string> NoLeidas);

/// <summary>
/// Lee las remuneraciones que el abogado pega (del PRPA, de una planilla o escritas a mano) para R009.
/// Una línea por mes: "MM/AAAA remuneración coeficiente", separados por espacios, tabulaciones o punto y coma
/// (así quedan al copiar de Excel). Solo traduce texto a datos: no calcula nada.
/// </summary>
public static partial class RemuneracionesPegadas
{
    private static readonly CultureInfo Argentina = CultureInfo.GetCultureInfo("es-AR");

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

            if (LeerLinea(linea) is { } mes)
            {
                meses.Add(mes);
            }
            else
            {
                noLeidas.Add($"Línea {i + 1}: \"{linea}\". Tiene que ser mes/año, remuneración y coeficiente (por ejemplo: 03/2020 125.000,50 1,234567).");
            }
        }

        return new RemuneracionesLeidas(meses, noLeidas);
    }

    private static RemuneracionMensual? LeerLinea(string linea)
    {
        var partes = Separadores().Split(linea);
        if (partes.Length != 3)
        {
            return null;
        }

        var mes = MesYAnio().Match(partes[0]);
        if (!mes.Success || Importe(partes[1]) is not { } remuneracion || Importe(partes[2]) is not { } coeficiente)
        {
            return null;
        }

        return new RemuneracionMensual(
            int.Parse(mes.Groups["anio"].Value, CultureInfo.InvariantCulture),
            int.Parse(mes.Groups["mes"].Value, CultureInfo.InvariantCulture),
            remuneracion,
            coeficiente);
    }

    /// <summary>
    /// Formato argentino: coma decimal y punto de miles ("125.000,50"). Sin coma, un punto entre grupos de tres cifras
    /// se toma como miles ("125.000" = 125000) y cualquier otro punto como decimal ("1.234567"). Así se leen bien las
    /// remuneraciones de ANSES y los coeficientes copiados de una planilla en inglés.
    /// </summary>
    internal static decimal? Importe(string texto)
    {
        texto = texto.Replace("$", string.Empty, StringComparison.Ordinal).Trim();
        if (texto.Contains(',', StringComparison.Ordinal) || MilesSinDecimales().IsMatch(texto))
        {
            return decimal.TryParse(texto, NumberStyles.Number, Argentina, out var argentino) ? argentino : null;
        }

        return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var conPunto) ? conPunto : null;
    }

    [GeneratedRegex(@"[\s;]+")]
    private static partial Regex Separadores();

    [GeneratedRegex(@"^(?<mes>\d{1,2})/(?<anio>\d{4})$")]
    private static partial Regex MesYAnio();

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex MilesSinDecimales();
}
