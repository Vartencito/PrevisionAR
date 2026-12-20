using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que se encontró en el texto del PRPA para el control del detalle (R009 y R007).</summary>
/// <param name="Remuneraciones">Los renglones del "Detalle de remuneraciones", para el cuadro de R009 (también los que no se entienden, para corregirlos).</param>
/// <param name="MesesQueFaltan">Meses (MM/AAAA) que no aparecen entre el primero y el último leído.</param>
/// <param name="HaberRelDep">"Haber Rel. Dep.", si se encontró.</param>
/// <param name="Sumatoria">"Sumatoria de Remuneraciones", si se encontró.</param>
/// <param name="Control">Control de los renglones con la serie de índices (ADR 0024), si había renglones.</param>
/// <param name="Avisos">Lo que el abogado tiene que mirar: el control, los arreglos de renglones no verificados y la suma.</param>
public sealed record DatosDelPrpa(
    string Remuneraciones,
    int MesesLeidos,
    IReadOnlyList<string> MesesQueFaltan,
    decimal? HaberRelDep,
    decimal? Sumatoria,
    ControlDeLaLecturaHecho? Control = null,
    IReadOnlyList<string>? Avisos = null)
{
    public IReadOnlyList<string> Avisos { get; init; } = Avisos ?? [];

    /// <summary>Fecha inicial de pago, tiempo tomado, Haber Autónomos y liquidación mensual (<see cref="EncabezadoDelPrpa"/>).</summary>
    public EncabezadoLeido? Encabezado { get; init; }

    /// <summary>
    /// El tope con el que la suma de los 120 actualizados da la "Sumatoria de Remuneraciones" impresa: el que aplicó
    /// ANSES (puede no ser la base publicada, pregunta R009-6). Null si la suma da sin tope o no da con ninguno.
    /// </summary>
    public decimal? TopeDeAnses { get; init; }

    /// <summary>Renglones completos leídos: más que <see cref="MesesLeidos"/> cuando hay meses con más de una remuneración.</summary>
    public int RenglonesLeidos { get; init; }

    /// <summary>Cuántos renglones del "Detalle de aportes autónomos" se leyeron.</summary>
    public int PeriodosDeAutonomos { get; init; }

    /// <summary>Renglones del "Detalle de aportes autónomos", uno por línea, para el cuadro de autónomos (ficha R022). Vacío si no hay.</summary>
    public string Autonomos { get; init; } = string.Empty;
}

/// <summary>
/// Separa, del texto del PRPA (copiado del PDF o leído de sus fotos), los renglones de remuneraciones y los importes
/// con rótulo. Solo encuentra datos: el abogado los ve en los campos y los corrige antes de calcular (ADR 0019).
/// Los renglones se leen con tolerancia a los errores del lector (<see cref="RenglonesDelPrpa"/>) y, si hay serie de
/// índices, se controlan uno por uno (<see cref="ControlDeLaLectura"/>, ADR 0024).
/// </summary>
public static partial class LecturaDelPrpa
{
    public static DatosDelPrpa Extraer(IEnumerable<string> lineas, SerieDeIndices? serie = null)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        var todas = lineas.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var renglones = RenglonesDelPrpa.Leer(todas);
        var control = renglones.Count > 0 ? ControlDeLaLectura.Controlar(renglones, serie) : null;
        var finales = control?.Renglones.Select(c => c.Renglon).ToList() ?? [];
        var completos = finales.Where(r => r.Original is not null && r.Actualizado is not null).ToList();

        // Al cuadro va cada renglón completo en el formato normal. El que quedó sin un importe va con una marca delante,
        // para que el cuadro no lo lea a medias y aparezca entre las líneas a corregir.
        var cuadro = finales.Select(r => r is { Original: { } original, Actualizado: { } actualizado }
            ? RenglonesDelPrpa.LineaNormal(r.Anio, r.Mes, original, actualizado)
            : $"Falta un importe en {r.MesYAnio}: {r.Texto}").ToList();

        // Las líneas que parecen del PRPA pero no se entendieron tampoco se pierden: van tal cual, para corregirlas.
        var entendidas = finales.Select(r => r.Texto).ToHashSet(StringComparer.Ordinal);
        cuadro.AddRange(todas.Where(l => RenglonesDelPrpa.PareceRenglon(l) && !entendidas.Contains(l)));

        var haber = ImporteConRotulo(todas, HaberRelDep());
        var sumatoria = ImporteConRotulo(todas, Sumatoria()) ?? SumatoriaSinRotulo(todas, haber);
        var avisos = new List<string>(control?.Avisos ?? []);
        avisos.AddRange(control?.Renglones
            .Where(c => c.Estado != EstadoDelRenglon.Verificado && c.Renglon.Arreglos.Count > 0)
            .Select(c => $"{c.Renglon.MesYAnio}, leído con arreglos (revíselo contra el PDF): {string.Join("; ", c.Renglon.Arreglos)}.") ?? []);
        var autonomos = todas.Where(AportesAutonomosPegados.EsRenglon).ToList();
        var (suma, tope) = ControlDeLaSuma(completos, sumatoria, hayAutonomos: autonomos.Count > 0);
        if (suma is not null)
        {
            avisos.Add(suma);
        }

        return new DatosDelPrpa(
            string.Join('\n', cuadro),
            completos.Select(r => (r.Anio, r.Mes)).Distinct().Count(),
            MesesQueFaltan(finales.Select(r => (r.Anio, r.Mes))),
            haber,
            sumatoria,
            control,
            avisos)
        {
            Encabezado = EncabezadoDelPrpa.Extraer(todas),
            TopeDeAnses = tope,
            Autonomos = string.Join('\n', autonomos),
            RenglonesLeidos = completos.Count,
            PeriodosDeAutonomos = autonomos.Count,
        };
    }

    // Control barato y fuerte: la "Sumatoria de Remuneraciones" es la suma de los actualizados de cada mes, con los meses
    // que pasan el tope limitados al tope (R009; con pluriempleo, el tope va sobre la suma del mes: Decreto 679/95,
    // art. 24, ap. 3). Se busca el tope, en centavos, con el que la suma da exacta; si no hay ninguno, algo se leyó mal o
    // falta un mes, salvo que haya autónomos simultáneos, que ANSES recorta en proporción (R022). El tope encontrado se
    // devuelve para completar el campo del tope (el abogado lo puede cambiar por la base publicada; pregunta R009-6).
    private static (string? Aviso, decimal? Tope) ControlDeLaSuma(List<RenglonDelPrpa> completos, decimal? sumatoria, bool hayAutonomos)
    {
        if (sumatoria is not { } objetivo || completos.Count == 0)
        {
            return (null, null);
        }

        var cultura = CultureInfo.GetCultureInfo("es-AR");
        // Como el promedio (R009, criterio 5): si el PRPA lista más de 120 meses, la sumatoria es la de los 120 más recientes.
        var meses = completos.GroupBy(r => (r.Anio, r.Mes)).OrderByDescending(g => g.Key.Anio).ThenByDescending(g => g.Key.Mes).ToList();
        var usados = meses.Take(PromedioDeRemuneraciones.MesesDelPromedio).ToList();
        var importes = usados.Select(g => g.Sum(r => r.Actualizado!.Value)).Order().ToList();
        var renglones = usados.Sum(g => g.Count());
        var cuales = (renglones == usados.Count
                ? $"los {importes.Count} importes actualizados"
                : $"los importes actualizados de los {importes.Count} meses ({renglones} renglones: hay meses con más de una remuneración, que se suman)")
            + (meses.Count > usados.Count
                ? $" más recientes (el PRPA lista {meses.Count} meses; {string.Join(", ", meses.Skip(usados.Count).Select(g => $"{g.Key.Mes:00}/{g.Key.Anio}"))} no entra al promedio)"
                : string.Empty);
        if (Centavos(importes.Sum()) == Centavos(objetivo))
        {
            return ($"La suma de {cuales} da la Sumatoria de Remuneraciones del PRPA ({objetivo.ToString("N4", cultura)}).", null);
        }

        if (TopeQueCierra(importes, objetivo) is { } tope)
        {
            return ($"La suma de {cuales} da la Sumatoria de Remuneraciones del PRPA ({objetivo.ToString("N4", cultura)}) " +
                    $"si los meses que pasan {tope.ToString("N2", cultura)} se toman por ese importe: es el tope que aplicó ANSES.", tope);
        }

        return hayAutonomos
            ? ($"La suma de {cuales} no da la Sumatoria de Remuneraciones del PRPA ({objetivo.ToString("N4", cultura)}) con un tope solo. " +
               "Hay aportes autónomos: en los meses simultáneos ANSES recorta la remuneración y la renta en proporción (ficha R022). " +
               "Cargue el tope y calcule el promedio: el control se hace ahí.", null)
            : ($"La suma de {cuales} no da la Sumatoria de Remuneraciones del PRPA " +
               $"({objetivo.ToString("N4", cultura)}) con ningún tope: falta un mes o hay un importe mal leído.", null);
    }

    // El PRPA imprime la sumatoria cortada en centavos ("[dato privado]" para una suma de …612,6447).
    private static decimal Centavos(decimal importe) => Math.Truncate(importe * 100m) / 100m;

    // Con los importes ordenados, prueba cada tramo: si el tope queda entre importes[k-1] e importes[k], la suma es la de
    // los k primeros más el tope por los que quedan.
    private static decimal? TopeQueCierra(List<decimal> ordenados, decimal objetivo)
    {
        var acumulado = 0m;
        for (var k = 0; k < ordenados.Count; k++)
        {
            var restantes = ordenados.Count - k;
            var desde = k == 0 ? 0m : ordenados[k - 1];
            var aproximado = Centavos((objetivo - acumulado) / restantes);
            foreach (var tope in new[] { aproximado, aproximado + 0.01m })
            {
                if (tope >= desde && tope < ordenados[k] && Centavos(acumulado + (tope * restantes)) == Centavos(objetivo))
                {
                    return tope;
                }
            }

            acumulado += ordenados[k];
        }

        return null;
    }

    // El lector de fotos a veces separa el rótulo "Sumatoria de Remuneraciones" de su importe. Se acepta el único importe
    // con 4 decimales del encabezado (antes del detalle de remuneraciones) cuyo ÷ 120, truncado, da el Haber Rel. Dep.
    // Es la relación que imprime el propio PRPA (promedio de 120 meses, ficha R009); acá solo sirve para reconocer el
    // número, no para calcular nada.
    private static decimal? SumatoriaSinRotulo(List<string> lineas, decimal? haber)
    {
        if (haber is null)
        {
            return null;
        }

        var candidatos = lineas
            .TakeWhile(l => !l.Contains("DETALLE DE REMUNERACIONES", StringComparison.OrdinalIgnoreCase))
            .SelectMany(l => ImporteConCuatroDecimales().Matches(l).Select(m => RemuneracionesPegadas.Importe(m.Value)))
            .OfType<decimal>()
            .Where(s => Math.Truncate(s / 120m * 100m) / 100m == haber)
            .Distinct()
            .ToList();
        return candidatos.Count == 1 ? candidatos[0] : null;
    }

    private static List<string> MesesQueFaltan(IEnumerable<(int Anio, int Mes)> leidos)
    {
        var numeros = leidos.Select(m => (m.Anio * 12) + m.Mes - 1).ToHashSet();
        if (numeros.Count == 0)
        {
            return [];
        }

        var faltan = new List<string>();
        for (var n = numeros.Min(); n <= numeros.Max(); n++)
        {
            if (!numeros.Contains(n))
            {
                faltan.Add($"{(n % 12) + 1:00}/{n / 12}");
            }
        }

        return faltan;
    }

    // El importe va después del rótulo, en el mismo renglón o en el siguiente (según cómo se lea la tabla).
    // Si hay más de un rótulo igual con importes distintos, no se elige: queda para cargar a mano.
    private static decimal? ImporteConRotulo(List<string> lineas, Regex rotulo)
    {
        var encontrados = new HashSet<decimal>();
        for (var i = 0; i < lineas.Count; i++)
        {
            var coincidencia = rotulo.Match(lineas[i]);
            if (!coincidencia.Success)
            {
                continue;
            }

            var resto = lineas[i][(coincidencia.Index + coincidencia.Length)..];
            var importe = PrimerImporte(resto) ?? (i + 1 < lineas.Count ? PrimerImporte(lineas[i + 1]) : null);
            if (importe is { } valor)
            {
                encontrados.Add(valor);
            }
        }

        return encontrados.Count == 1 ? encontrados.First() : null;
    }

    // Solo importes con decimales ("[dato privado]", "$ [dato privado]"): así no se toma una fecha ni una cantidad de meses.
    private static decimal? PrimerImporte(string texto)
    {
        var importe = ImporteConDecimales().Match(texto);
        return importe.Success ? RemuneracionesPegadas.Importe(importe.Value) : null;
    }

    [GeneratedRegex(@"Haber\s*Rel\.?\s*Dep\.?", RegexOptions.IgnoreCase)]
    private static partial Regex HaberRelDep();

    [GeneratedRegex(@"Sumatoria\s+de\s+Remuneraciones", RegexOptions.IgnoreCase)]
    private static partial Regex Sumatoria();

    [GeneratedRegex(@"(?<![\d.,])(?:\d{1,3}(?:\.\d{3})+|\d{4,}),\d{4}(?![\d,])")]
    private static partial Regex ImporteConCuatroDecimales();

    [GeneratedRegex(@"(?<![\d.,])\d{1,3}(?:\.?\d{3})*,\d{2,4}(?![\d,])")]
    private static partial Regex ImporteConDecimales();
}
