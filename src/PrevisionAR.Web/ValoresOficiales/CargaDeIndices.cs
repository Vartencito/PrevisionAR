using System.Globalization;
using PrevisionAR.Motor.ValoresOficiales;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.ValoresOficiales;

/// <summary>
/// Lo cargado: la serie, o los problemas que impidieron armarla (nunca las dos cosas). Sin serie el programa funciona
/// igual: el abogado usa los importes actualizados del PRPA o carga los coeficientes (ADR 0024).
/// </summary>
public sealed record IndicesCargados(SerieDeIndices? Serie, IReadOnlyList<string> Problemas)
{
    public static IndicesCargados ConProblemas(IReadOnlyList<string> problemas) => new(null, problemas);
}

/// <summary>
/// Pasa los dos archivos de la serie de índices (ficha R011, ADR 0024) a la serie del motor: los índices mes a mes y las
/// disposiciones que los publicaron. Puro, salvo <see cref="DelPrograma"/>, que lee los archivos embebidos.
/// </summary>
/// <remarks>
/// Mismo formato de máquina que los valores mensuales: <c>;</c>, mes <c>aaaa-mm</c>, fechas <c>aaaa-mm-dd</c> y números
/// con punto decimal. Los problemas de lectura se juntan línea por línea; los de dominio los informa el motor.
/// </remarks>
public static class CargaDeIndices
{
    public const string RecursoDeIndices = "PrevisionAR.Web.ValoresOficiales.indices-de-actualizacion.csv";
    public const string RecursoDeDisposiciones = "PrevisionAR.Web.ValoresOficiales.disposiciones-de-indices.csv";

    public static readonly IReadOnlyList<string> ColumnasDeIndices = ["mes", "indice"];

    /// <summary>"boletin_oficial" (fecha de publicación) es informativa: está en el archivo pero no la usa el cálculo.</summary>
    public static readonly IReadOnlyList<string> ColumnasDeDisposiciones =
        ["norma", "anexo", "ceses_desde", "solicitudes_desde", "ultimo_mes", "fuente"];

    /// <summary>Carga la serie que viene dentro del programa.</summary>
    public static IndicesCargados DelPrograma()
    {
        var indices = LeerRecurso(RecursoDeIndices);
        var disposiciones = LeerRecurso(RecursoDeDisposiciones);
        if (indices is null || disposiciones is null)
        {
            return IndicesCargados.ConProblemas(["El programa no trae la serie de índices de actualización."]);
        }

        return Leer(indices, disposiciones);
    }

    /// <summary>Lee el contenido de los dos archivos.</summary>
    public static IndicesCargados Leer(byte[] indices, byte[] disposiciones)
    {
        var problemas = new List<string>();
        var meses = LeerTabla(indices, "índices", ColumnasDeIndices, problemas, LeerIndice);
        var normas = LeerTabla(disposiciones, "disposiciones", ColumnasDeDisposiciones, problemas, LeerDisposicion);
        if (problemas.Count > 0)
        {
            return IndicesCargados.ConProblemas(problemas);
        }

        try
        {
            return new IndicesCargados(new SerieDeIndices(meses, normas), []);
        }
        catch (SerieDeIndicesInvalidaException error)
        {
            return IndicesCargados.ConProblemas([error.Message]);
        }
    }

    private delegate T? LectorDeFila<T>(Func<string, string> celda, string linea, List<string> problemas) where T : class;

    private static List<T> LeerTabla<T>(byte[] contenido, string archivo, IReadOnlyList<string> columnas, List<string> problemas, LectorDeFila<T> leerFila)
        where T : class
    {
        var filas = new List<T>();
        var lectura = LectorDeCsv.Leer(contenido);
        if (lectura.Error is not null)
        {
            problemas.Add($"Archivo de {archivo}: {lectura.Error}");
            return filas;
        }

        var posiciones = new Dictionary<string, int>();
        foreach (var columna in columnas)
        {
            posiciones[columna] = CargaDeValoresOficiales.IndiceDe(lectura.Titulos, columna);
            if (posiciones[columna] < 0)
            {
                problemas.Add($"Archivo de {archivo}: falta la columna \"{columna}\".");
            }
        }

        if (problemas.Count > 0)
        {
            return filas;
        }

        foreach (var fila in lectura.Filas)
        {
            string Celda(string columna) =>
                posiciones[columna] < fila.Valores.Count ? fila.Valores[posiciones[columna]].Trim() : string.Empty;

            if (leerFila(Celda, $"Archivo de {archivo}, línea {fila.Numero}", problemas) is { } leida)
            {
                filas.Add(leida);
            }
        }

        return filas;
    }

    private static IndiceDelMes? LeerIndice(Func<string, string> celda, string linea, List<string> problemas)
    {
        var antes = problemas.Count;
        var mes = LeerMes(celda("mes"), linea, problemas);
        var indice = LeerNumero(celda("indice"), "indice", linea, problemas);
        return problemas.Count > antes ? null : new IndiceDelMes(mes.Anio, mes.Mes, indice);
    }

    private static DisposicionDeIndices? LeerDisposicion(Func<string, string> celda, string linea, List<string> problemas)
    {
        var antes = problemas.Count;
        var ceses = LeerFecha(celda("ceses_desde"), "ceses_desde", linea, problemas);
        var solicitudes = LeerFecha(celda("solicitudes_desde"), "solicitudes_desde", linea, problemas);
        var ultimo = LeerMes(celda("ultimo_mes"), linea, problemas);
        var fuente = celda("fuente");
        if (!CargaDeValoresOficiales.EsFuenteOficial(fuente))
        {
            problemas.Add($"{linea}: la fuente tiene que ser un link https al Boletín Oficial, argentina.gob.ar o InfoLEG: \"{fuente}\".");
        }

        return problemas.Count > antes
            ? null
            : new DisposicionDeIndices(celda("norma"), celda("anexo"), fuente, ceses, solicitudes, ultimo.Anio, ultimo.Mes);
    }

    private static (int Anio, int Mes) LeerMes(string texto, string linea, List<string> problemas)
    {
        var mes = CargaDeValoresOficiales.MesDelArchivo().Match(texto);
        if (!mes.Success)
        {
            problemas.Add($"{linea}: el mes tiene que ser aaaa-mm: \"{texto}\".");
            return (0, 0);
        }

        return (int.Parse(mes.Groups["anio"].Value, CultureInfo.InvariantCulture), int.Parse(mes.Groups["mes"].Value, CultureInfo.InvariantCulture));
    }

    private static decimal LeerNumero(string texto, string columna, string linea, List<string> problemas)
    {
        if (decimal.TryParse(texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
        {
            return valor;
        }

        problemas.Add($"{linea}: \"{columna}\" no es un número con punto decimal y sin separador de miles: \"{texto}\".");
        return 0m;
    }

    private static DateOnly LeerFecha(string texto, string columna, string linea, List<string> problemas)
    {
        if (DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
        {
            return fecha;
        }

        problemas.Add($"{linea}: \"{columna}\" tiene que ser una fecha aaaa-mm-dd: \"{texto}\".");
        return default;
    }

    private static byte[]? LeerRecurso(string nombre)
    {
        using var flujo = typeof(CargaDeIndices).Assembly.GetManifestResourceStream(nombre);
        if (flujo is null)
        {
            return null;
        }

        using var memoria = new MemoryStream();
        flujo.CopyTo(memoria);
        return memoria.ToArray();
    }
}
