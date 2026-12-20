using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que se pudo leer de los períodos de autónomo pegados y las líneas que no se entendieron.</summary>
public sealed record AportesAutonomosLeidos(IReadOnlyList<PeriodoDeAportesAutonomos> Periodos, IReadOnlyList<string> NoLeidas);

/// <summary>
/// Lee los renglones del "Detalle de aportes autónomos" del PRPA para la ficha R022, uno por línea, tal como vienen:
/// "03-2001 08-2004 B 42 12345,67" (período desde, período hasta, categoría, cantidad de meses e importe actualizado,
/// que es la renta de un mes). También acepta "/" en lugar de "-" en las fechas. Solo traduce texto a datos.
/// </summary>
public static partial class AportesAutonomosPegados
{
    public const string Ejemplo = "03-2001 08-2004 B 42 12345,67";

    public static AportesAutonomosLeidos Leer(string? texto)
    {
        var periodos = new List<PeriodoDeAportesAutonomos>();
        var noLeidas = new List<string>();
        var lineas = (texto ?? string.Empty).Split('\n');
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (linea.Length == 0)
            {
                continue;
            }

            if (Leer(Renglon().Match(linea)) is { } periodo)
            {
                periodos.Add(periodo);
            }
            else
            {
                noLeidas.Add($"Autónomos, línea {i + 1}: \"{linea}\". Tiene que ser desde, hasta, categoría, meses e importe actualizado (por ejemplo: {Ejemplo}).");
            }
        }

        return new AportesAutonomosLeidos(periodos, noLeidas);
    }

    /// <summary>Si la línea es un renglón del detalle de aportes autónomos (para separarlo del resto del PRPA).</summary>
    public static bool EsRenglon(string linea) => Leer(Renglon().Match(linea.Trim())) is not null;

    private static PeriodoDeAportesAutonomos? Leer(Match m)
    {
        if (!m.Success || RemuneracionesPegadas.Importe(m.Groups["importe"].Value) is not { } renta)
        {
            return null;
        }

        int Numero(string grupo) => int.Parse(m.Groups[grupo].Value, CultureInfo.InvariantCulture);
        return new PeriodoDeAportesAutonomos(
            Numero("anioDesde"), Numero("mesDesde"), Numero("anioHasta"), Numero("mesHasta"), m.Groups["categoria"].Value, Numero("meses"), renta);
    }

    // La categoría es una letra con o sin apóstrofo (C, B') o un número (01): de 1 a 3 caracteres, sin espacios.
    [GeneratedRegex(@"^(?<mesDesde>\d{2})[-/](?<anioDesde>(?:19|20)\d{2})\s+(?<mesHasta>\d{2})[-/](?<anioHasta>(?:19|20)\d{2})\s+(?<categoria>[A-Za-z0-9']{1,3})\s+(?<meses>\d{1,3})\s+(?<importe>\d[\d.]*,\d{2})$")]
    private static partial Regex Renglon();
}
