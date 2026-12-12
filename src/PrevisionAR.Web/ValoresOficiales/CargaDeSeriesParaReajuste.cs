using System.Globalization;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.ValoresOficiales;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.ValoresOficiales;

/// <summary>Una serie que el abogado puede poner en la cadena del reajuste, con su fuente y su alcance.</summary>
/// <param name="Aviso">Algo que el abogado tiene que saber al usarla (meses provisorios, huecos), o null.</param>
public sealed record SerieDisponible(SerieParaReajuste Serie, string Fuente, string Link, string Desde, string Hasta, string? Aviso)
{
    public string Nombre => Serie.Nombre;
}

/// <summary>Las series que se pudieron leer y los problemas de las que no (una serie rota no impide usar las demás).</summary>
public sealed record SeriesParaReajusteCargadas(IReadOnlyList<SerieDisponible> Series, IReadOnlyList<string> Problemas)
{
    public SerieDisponible? Buscar(string nombre) => Series.FirstOrDefault(s => s.Nombre == nombre);
}

/// <summary>
/// Lee las series del reajuste (ficha R014): RIPTE, ISBIC (dos columnas) y movilidad de ANSES. Los archivos son los de
/// docs/conocimiento/series-para-reajuste (transcriptos de los PDF y normas oficiales, con doble control) y viajan
/// embebidos. La movilidad desde 07/2024 sale de la tabla de valores mensuales (R010), que ya tiene el porcentaje de cada mes.
/// Puro, salvo <see cref="DelPrograma"/>, que lee los archivos embebidos.
/// </summary>
public static class CargaDeSeriesParaReajuste
{
    public const string Ripte = "RIPTE";
    public const string IsbicCalificado = "ISBIC personal calificado";
    public const string IsbicNoCalificado = "ISBIC personal no calificado";
    public const string Movilidad = "Movilidad de ANSES";

    public const string RecursoRipte = "PrevisionAR.Web.ValoresOficiales.ripte.csv";
    public const string RecursoIsbic = "PrevisionAR.Web.ValoresOficiales.isbic.csv";
    public const string RecursoMovilidad = "PrevisionAR.Web.ValoresOficiales.movilidad-2009-2024.csv";

    private const string LinkRipte = "https://www.argentina.gob.ar/trabajo/seguridadsocial/ripte";
    private const string LinkIsbic = "https://www.argentina.gob.ar/sites/default/files/indice_isbic.pdf";

    public static SeriesParaReajusteCargadas DelPrograma(TablaDeValoresMensuales? tabla) =>
        Leer(LeerRecurso(RecursoRipte), LeerRecurso(RecursoIsbic), LeerRecurso(RecursoMovilidad), tabla);

    /// <summary>Lee el contenido de los tres archivos; un archivo nulo es uno que el programa no trae.</summary>
    public static SeriesParaReajusteCargadas Leer(byte[]? ripte, byte[]? isbic, byte[]? movilidad, TablaDeValoresMensuales? tabla)
    {
        var series = new List<SerieDisponible>();
        var problemas = new List<string>();

        if (LeerTabla(ripte, "RIPTE", ["mes", "ripte"], problemas) is { } filasRipte)
        {
            var valores = Valores(filasRipte, "ripte", "RIPTE", problemas);
            if (valores is not null)
                series.Add(Disponible(new SerieParaReajuste(Ripte, valores), "Subsecretaría de Seguridad Social, PDF del RIPTE (septiembre 2026)", LinkRipte, null));
        }

        if (LeerTabla(isbic, "ISBIC", ["mes", "calificado", "no_calificado", "provisorio"], problemas) is { } filasIsbic)
        {
            var provisorios = filasIsbic.Where(f => f.Celda("provisorio") == "si").Select(f => f.Celda("mes")).ToList();
            var aviso = provisorios.Count == 0 ? null : $"Meses provisorios en el informe oficial: {Mes(provisorios[0])} a {Mes(provisorios[^1])}.";
            foreach (var (columna, nombre) in new[] { ("calificado", IsbicCalificado), ("no_calificado", IsbicNoCalificado) })
            {
                if (Valores(filasIsbic, columna, "ISBIC", problemas) is { } valores)
                    series.Add(Disponible(new SerieParaReajuste(nombre, valores), "Secretaría de Seguridad Social, índice ISBIC base 1988 = 100 (septiembre 2016)", LinkIsbic, aviso));
            }
        }

        if (LeerTabla(movilidad, "movilidad", ["mes", "porcentaje"], problemas) is { } filasMovilidad)
        {
            var antes = problemas.Count;
            var valores = new Dictionary<(int Anio, int Mes), decimal>();
            var sinPorcentaje = new List<string>();
            foreach (var fila in filasMovilidad)
            {
                var mes = LeerMes(fila, problemas);
                if (fila.Celda("porcentaje").Length == 0)
                {
                    sinPorcentaje.Add(Mes(fila.Celda("mes"))); // aumento que no es un porcentaje único: queda como faltante
                    continue;
                }

                if (mes is { } m && LeerNumero(fila, "porcentaje", problemas) is { } porcentaje && !valores.TryAdd(m, porcentaje))
                    problemas.Add($"Archivo de movilidad, línea {fila.Numero}: el mes está repetido.");
            }

            // Desde 07/2024, el porcentaje de cada resolución mensual (R010), que viene en por ciento.
            foreach (var mes in tabla?.Filas ?? [])
                valores.TryAdd((mes.Anio, mes.Mes), mes.MovilidadPorcentaje / 100m);

            if (problemas.Count == antes && valores.Count > 0)
            {
                var aviso = sinPorcentaje.Count == 0
                    ? null
                    : $"Sin porcentaje en {string.Join(", ", sinPorcentaje)} (el aumento no fue un porcentaje único, pregunta REA-14): por ahora la serie solo se puede usar hasta el mes anterior.";
                series.Add(Disponible(new SerieParaReajuste(Movilidad, valores, SonPorcentajes: true),
                    "Resoluciones de ANSES y de la Secretaría de Seguridad Social y decretos (cada aumento con su norma); desde 07/2024, la resolución mensual de ANSES",
                    "https://www.argentina.gob.ar/normativa", aviso));
            }
        }

        return new SeriesParaReajusteCargadas(series, problemas);
    }

    private static SerieDisponible Disponible(SerieParaReajuste serie, string fuente, string link, string? aviso)
    {
        var primero = serie.Valores.Keys.Min();
        var ultimo = serie.Valores.Keys.Max();
        return new(serie, fuente, link, $"{primero.Mes:00}/{primero.Anio}", $"{ultimo.Mes:00}/{ultimo.Anio}", aviso);
    }

    private sealed record Fila(int Numero, string Archivo, Func<string, string> Celda);

    private static List<Fila>? LeerTabla(byte[]? contenido, string archivo, string[] columnas, List<string> problemas)
    {
        if (contenido is null)
        {
            problemas.Add($"El programa no trae la serie {archivo}.");
            return null;
        }

        var lectura = LectorDeCsv.Leer(contenido);
        if (lectura.Error is not null)
        {
            problemas.Add($"Archivo de {archivo}: {lectura.Error}");
            return null;
        }

        var posiciones = columnas.ToDictionary(c => c, c => CargaDeValoresOficiales.IndiceDe(lectura.Titulos, c));
        var faltan = posiciones.Where(p => p.Value < 0).Select(p => p.Key).ToList();
        if (faltan.Count > 0)
        {
            problemas.Add($"Archivo de {archivo}: falta la columna \"{faltan[0]}\".");
            return null;
        }

        return lectura.Filas
            .Select(f => new Fila(f.Numero, archivo, c => posiciones[c] < f.Valores.Count ? f.Valores[posiciones[c]].Trim() : string.Empty))
            .ToList();
    }

    /// <summary>Los valores de una columna; null si alguna fila está mal (no se usa una serie a medias).</summary>
    private static Dictionary<(int Anio, int Mes), decimal>? Valores(List<Fila> filas, string columna, string archivo, List<string> problemas)
    {
        var antes = problemas.Count;
        var valores = new Dictionary<(int Anio, int Mes), decimal>();
        foreach (var fila in filas)
        {
            if (LeerMes(fila, problemas) is { } mes && LeerNumero(fila, columna, problemas) is { } valor && !valores.TryAdd(mes, valor))
                problemas.Add($"Archivo de {archivo}, línea {fila.Numero}: el mes está repetido.");
        }

        if (valores.Count == 0 && problemas.Count == antes)
            problemas.Add($"Archivo de {archivo}: no tiene meses.");
        return problemas.Count > antes ? null : valores;
    }

    private static (int Anio, int Mes)? LeerMes(Fila fila, List<string> problemas)
    {
        var mes = CargaDeValoresOficiales.MesDelArchivo().Match(fila.Celda("mes"));
        if (mes.Success)
            return (int.Parse(mes.Groups["anio"].Value, CultureInfo.InvariantCulture), int.Parse(mes.Groups["mes"].Value, CultureInfo.InvariantCulture));
        problemas.Add($"Archivo de {fila.Archivo}, línea {fila.Numero}: el mes tiene que ser aaaa-mm: \"{fila.Celda("mes")}\".");
        return null;
    }

    private static decimal? LeerNumero(Fila fila, string columna, List<string> problemas)
    {
        if (decimal.TryParse(fila.Celda(columna), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
            return valor;
        problemas.Add($"Archivo de {fila.Archivo}, línea {fila.Numero}: \"{columna}\" no es un número con punto decimal: \"{fila.Celda(columna)}\".");
        return null;
    }

    /// <summary>"2015-09" → "09/2015".</summary>
    private static string Mes(string aaaaMm) => aaaaMm.Length == 7 ? $"{aaaaMm[5..]}/{aaaaMm[..4]}" : aaaaMm;

    private static byte[]? LeerRecurso(string nombre)
    {
        using var flujo = typeof(CargaDeSeriesParaReajuste).Assembly.GetManifestResourceStream(nombre);
        if (flujo is null)
            return null;
        using var memoria = new MemoryStream();
        flujo.CopyTo(memoria);
        return memoria.ToArray();
    }
}
