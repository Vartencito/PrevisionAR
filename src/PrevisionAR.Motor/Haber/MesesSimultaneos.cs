using PrevisionAR.Motor.Modelo;
using static PrevisionAR.Motor.FormatoDeTexto;

namespace PrevisionAR.Motor.Haber;

/// <summary>
/// Un renglón del "Detalle de aportes autónomos" del PRPA: un período con su categoría, la cantidad de meses y el
/// importe actualizado, que es la renta de UN mes de esa categoría a valores de la solicitud (Decreto 679/95, art. 24, ap. 4).
/// </summary>
/// <param name="AnioDesde">Año del primer mes del período.</param>
/// <param name="MesDesde">Primer mes del período (1 a 12).</param>
/// <param name="AnioHasta">Año del último mes del período.</param>
/// <param name="MesHasta">Último mes del período (1 a 12).</param>
/// <param name="Categoria">Categoría tal como la imprime el PRPA ("C", "01"); solo se muestra.</param>
/// <param name="Meses">Cantidad de meses que imprime el PRPA; tiene que coincidir con los meses entre desde y hasta.</param>
/// <param name="RentaMensual">Importe actualizado: la renta de un mes del período.</param>
public sealed record PeriodoDeAportesAutonomos(
    int AnioDesde, int MesDesde, int AnioHasta, int MesHasta, string Categoria, int Meses, decimal RentaMensual)
{
    public string Desde => $"{MesDesde:00}/{AnioDesde}";

    public string Hasta => $"{MesHasta:00}/{AnioHasta}";

    /// <summary>Meses calendario entre desde y hasta, los dos incluidos.</summary>
    public int MesesEntreFechas => Numero(AnioHasta, MesHasta) - Numero(AnioDesde, MesDesde) + 1;

    internal static int Numero(int anio, int mes) => (anio * 12) + mes - 1;
}

/// <summary>Lo que dio el lado de autónomos de R022: la suma de las rentas (con el recorte) y su promedio.</summary>
/// <param name="Suma">Suma de las rentas computadas de todos los meses de autónomo, sin truncar.</param>
/// <param name="Meses">Meses de autónomo (de todos los períodos).</param>
/// <param name="Promedio">Suma ÷ meses, truncado a centavos (así lo imprime el PRPA).</param>
/// <param name="MesesSimultaneos">Meses de autónomo que caen en uno de los meses de dependencia del promedio.</param>
/// <param name="MesesConRecorte">Meses simultáneos en que la suma pasó el tope y se recortó en proporción.</param>
public sealed record ResultadoDeAutonomos(decimal Suma, int Meses, decimal Promedio, int MesesSimultaneos, int MesesConRecorte)
{
    public string Regla { get; init; } = Reglas.MesesSimultaneos;

    /// <summary>Los períodos con que se calculó: el reajuste (R014) rehace el recorte con ellos.</summary>
    public IReadOnlyList<PeriodoDeAportesAutonomos> Periodos { get; init; } = [];

    /// <summary>Sumatoria de autónomos del PRPA, si se informó.</summary>
    public decimal? SumatoriaAnses { get; init; }

    /// <summary>"Haber Autónomos" del PRPA, si se informó.</summary>
    public decimal? PromedioAnses { get; init; }

    /// <summary>Suma truncada a centavos menos la sumatoria de ANSES (se compara al centavo, como en R009).</summary>
    public decimal? DiferenciaDeSuma => SumatoriaAnses is { } a ? Centavos.Truncar(Suma) - a : null;

    public decimal? DiferenciaDePromedio => PromedioAnses is { } a ? Promedio - a : null;
}

/// <summary>
/// R022 — Rentas de autónomos del PRPA y tope proporcional de los meses simultáneos (Decreto 679/95, art. 24, ap. 4 y 5 c).
/// En un mes con remuneraciones de dependencia y renta de autónomo, si la suma pasa el máximo imponible, el excedente se
/// descuenta de las dos en proporción. Lo usa <see cref="PromedioDeRemuneraciones"/> (R009) mes por mes.
/// Ficha: docs/normativa/R022-autonomos-y-meses-simultaneos.md
/// </summary>
public static class MesesSimultaneos
{
    /// <summary>Decreto 679/95, art. 24, ap. 5 c): el recorte no rige para lo devengado antes del 01/02/1994.</summary>
    public static readonly (int Anio, int Mes) PrimerMesConTope = (1994, 2);

    /// <summary>Decreto 679/95, art. 24, ap. 5 d): los meses computables no pueden pasar de 420.</summary>
    public const int MaximoDeMesesComputables = 420;

    /// <summary>Si el mes está alcanzado por el tope (ap. 3 b y 5 c): desde 02/1994.</summary>
    public static bool TieneTope(int anio, int mes) =>
        PeriodoDeAportesAutonomos.Numero(anio, mes) >= PeriodoDeAportesAutonomos.Numero(PrimerMesConTope.Anio, PrimerMesConTope.Mes);

    /// <summary>
    /// Recorte proporcional de un mes simultáneo: dependencia = T × D ÷ (D + A) y renta = T × A ÷ (D + A), sin redondear.
    /// D es la suma de las actualizadas del mes SIN el tope de la dependencia sola: es lo único que reproduce las
    /// sumatorias de un PRPA real (A VALIDAR, ficha R022).
    /// </summary>
    public static (decimal Dependencia, decimal Renta) Recortar(decimal dependencia, decimal renta, decimal tope)
    {
        var total = dependencia + renta;
        return total <= tope ? (dependencia, renta) : (tope * dependencia / total, tope * renta / total);
    }

    /// <summary>La renta de cada mes de autónomo, o los problemas de los períodos (criterios 2 y 3).</summary>
    public static (IReadOnlyDictionary<(int Anio, int Mes), decimal> Rentas, IReadOnlyList<string> Problemas) RentasPorMes(
        IReadOnlyList<PeriodoDeAportesAutonomos> periodos)
    {
        ArgumentNullException.ThrowIfNull(periodos);
        var problemas = new List<string>();
        var rentas = new Dictionary<(int, int), decimal>();
        var repetidos = new SortedSet<int>();
        foreach (var p in periodos)
        {
            if (Problema(p) is { } problema)
            {
                problemas.Add(problema);
                continue;
            }

            for (var n = PeriodoDeAportesAutonomos.Numero(p.AnioDesde, p.MesDesde); n <= PeriodoDeAportesAutonomos.Numero(p.AnioHasta, p.MesHasta); n++)
            {
                if (!rentas.TryAdd((n / 12, (n % 12) + 1), p.RentaMensual))
                {
                    repetidos.Add(n);
                }
            }
        }

        problemas.AddRange(repetidos.Select(n => $"{(n % 12) + 1:00}/{n / 12} está en dos períodos de autónomo."));
        return (rentas, problemas);
    }

    private static string? Problema(PeriodoDeAportesAutonomos p)
    {
        var periodo = $"Período de autónomo {p.Desde} a {p.Hasta}";
        if (p.MesDesde is < 1 or > 12 || p.MesHasta is < 1 or > 12)
        {
            return $"{periodo}: el mes tiene que estar entre 1 y 12.";
        }

        if (p.AnioDesde < FechasAdmitidas.Minima.Year || p.AnioHasta > FechasAdmitidas.Maxima.Year)
        {
            return $"{periodo}: el año tiene que estar entre {FechasAdmitidas.Minima.Year} y {FechasAdmitidas.Maxima.Year}.";
        }

        if (p.MesesEntreFechas < 1)
        {
            return $"{periodo}: el mes desde es posterior al mes hasta.";
        }

        if (p.Meses <= 0)
        {
            return $"{periodo}: la cantidad de meses tiene que ser mayor que cero.";
        }

        if (p.RentaMensual <= 0m)
        {
            return $"{periodo}: la renta tiene que ser mayor que cero.";
        }

        return p.Meses != p.MesesEntreFechas
            ? $"{p.Desde} a {p.Hasta} son {p.MesesEntreFechas} meses y el período dice {p.Meses}."
            : null;
    }

    /// <summary>Los pasos del lado de autónomos, cada uno con su norma (criterios 7 a 11).</summary>
    internal static List<string> Explicar(ResultadoDeAutonomos r, decimal? tope, int mesesDeDependencia)
    {
        var lineas = new List<string>
        {
            $"Autónomos: {r.Meses} meses, cada uno con la renta actualizada de su período (Decreto 679/95, art. 24, ap. 4). " +
            $"{(r.MesesSimultaneos == 1 ? "1 cae" : $"{r.MesesSimultaneos} caen")} en meses de dependencia del promedio (simultáneos).",
            tope is { } t && r.MesesConRecorte == 0
                ? $"En ningún mes simultáneo la remuneración más la renta pasa el tope de {Pesos(t)}: no hay recorte (Decreto 679/95, art. 24, ap. 5 c)."
                : tope is { } t2
                ? $"En {(r.MesesConRecorte == 1 ? "1 mes simultáneo" : $"{r.MesesConRecorte} meses simultáneos")} la remuneración más la renta pasa el tope de {Pesos(t2)}: " +
                  "el excedente se descuenta de las dos en proporción (Decreto 679/95, art. 24, ap. 5 c). No se recortan los meses anteriores a 02/1994."
                : "No se informó el tope: no se controló el recorte de los meses simultáneos (Decreto 679/95, art. 24, ap. 5 c).",
            $"Sumatoria de autónomos: {Pesos(Centavos.Truncar(r.Suma))}. Promedio de autónomos = sumatoria ÷ {r.Meses} = {Pesos(r.Promedio)}, " +
            "truncado a centavos como lo imprime el PRPA (Ley 24.241, art. 24 inc. b).",
        };

        if (r.DiferenciaDeSuma is { } ds)
        {
            lineas.Add(ds == 0m
                ? "La sumatoria de autónomos coincide con la de ANSES."
                : $"Sumatoria de autónomos de ANSES: {Pesos(r.SumatoriaAnses!.Value)}. Diferencia: {ConSigno(ds)} (programa menos ANSES).");
        }

        if (r.DiferenciaDePromedio is { } dp)
        {
            lineas.Add(dp == 0m
                ? "El promedio de autónomos coincide al centavo con ANSES."
                : $"Promedio de autónomos de ANSES: {Pesos(r.PromedioAnses!.Value)}. Diferencia: {ConSigno(dp)} (programa menos ANSES).");
        }

        // Un mes simultáneo es un solo mes de servicios: se cuenta una vez (criterio 10).
        var total = mesesDeDependencia + r.Meses - r.MesesSimultaneos;
        if (total > MaximoDeMesesComputables)
        {
            lineas.Add($"Entre dependencia y autónomos hay {total} meses, más que los {MaximoDeMesesComputables} del Decreto 679/95 (art. 24, ap. 5 d): " +
                       "ANSES descarta los menos favorables. El programa no los descarta: revíselo.");
        }

        return lineas;
    }

    private static string ConSigno(decimal d) => $"{(d > 0m ? "+" : "−")}{Pesos(Math.Abs(d))}";
}
