using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que se encontró en el texto del PRPA para el control del detalle (R009 y R007).</summary>
/// <param name="Remuneraciones">Los renglones del "Detalle de remuneraciones", para el cuadro de R009 (también los que no se entienden, para corregirlos).</param>
/// <param name="MesesQueFaltan">Meses (MM/AAAA) que no aparecen entre el primero y el último leído.</param>
/// <param name="HaberRelDep">"Haber Rel. Dep.", si se encontró.</param>
/// <param name="Sumatoria">"Sumatoria de Remuneraciones", si se encontró.</param>
/// <param name="Control">Control de los renglones con la serie de índices (ADR 0024), si había renglones.</param>
public sealed record DatosDelPrpa(
    string Remuneraciones,
    int MesesLeidos,
    IReadOnlyList<string> MesesQueFaltan,
    decimal? HaberRelDep,
    decimal? Sumatoria,
    ControlDeLaLecturaHecho? Control = null);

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

        // Al cuadro va cada renglón en el formato normal; el que quedó sin un importe, tal como se leyó, para corregirlo.
        var texto = string.Join('\n', finales.Select(r => r is { Original: { } original, Actualizado: { } actualizado }
            ? RenglonesDelPrpa.LineaNormal(r.Anio, r.Mes, original, actualizado)
            : r.Texto));
        var haber = ImporteConRotulo(todas, HaberRelDep());
        return new DatosDelPrpa(
            texto,
            finales.Count(r => r.Original is not null && r.Actualizado is not null),
            MesesQueFaltan(finales.Select(r => (r.Anio, r.Mes))),
            haber,
            ImporteConRotulo(todas, Sumatoria()) ?? SumatoriaSinRotulo(todas, haber),
            control);
    }

    // El lector de fotos a veces separa el rótulo "Sumatoria de Remuneraciones" de su importe. Se acepta el único importe
    // con 4 decimales del encabezado (antes del detalle de remuneraciones) cuyo ÷ 120, truncado, da el Haber Rel. Dep.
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

    // Solo importes con decimales ("3.712.996,77", "$ 3712996,7700"): así no se toma una fecha ni una cantidad de meses.
    private static decimal? PrimerImporte(string texto)
    {
        var importe = ImporteConDecimales().Match(texto);
        return importe.Success ? RemuneracionesPegadas.Importe(importe.Value) : null;
    }

    [GeneratedRegex(@"Haber\s*Rel\.?\s*Dep\.?", RegexOptions.IgnoreCase)]
    private static partial Regex HaberRelDep();

    [GeneratedRegex(@"Sumatoria\s+de\s+Remuneraciones", RegexOptions.IgnoreCase)]
    private static partial Regex Sumatoria();

    [GeneratedRegex(@"(?<![\d.,])\d{4,}(?:\.\d{3})*,\d{4}(?![\d,])")]
    private static partial Regex ImporteConCuatroDecimales();

    [GeneratedRegex(@"(?<![\d.,])\d{1,3}(?:\.?\d{3})*,\d{2,4}(?![\d,])")]
    private static partial Regex ImporteConDecimales();
}
