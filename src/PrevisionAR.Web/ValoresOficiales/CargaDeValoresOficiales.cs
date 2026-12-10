using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.ValoresOficiales;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.ValoresOficiales;

/// <summary>
/// Lo cargado: la tabla, o los problemas que impidieron armarla (nunca las dos cosas). Si no hay tabla, el programa
/// funciona igual y solo deja de sugerir valores (ADR 0023, decisión 4).
/// </summary>
public sealed record ValoresOficialesCargados(TablaDeValoresMensuales? Tabla, IReadOnlyList<string> Problemas)
{
    public static ValoresOficialesCargados ConProblemas(IReadOnlyList<string> problemas) => new(null, problemas);
}

/// <summary>
/// Pasa el archivo de valores mensuales (ficha R010) a la tabla del motor. Puro: sin disco, red ni pantalla, salvo
/// <see cref="DelPrograma"/>, que lee el archivo embebido en el programa (no hay copia en la PC del abogado que se
/// pueda borrar o tocar).
/// </summary>
/// <remarks>
/// El formato es de máquina, no regional: <c>;</c> como separador (el lector también tolera <c>,</c>), mes <c>aaaa-mm</c>
/// e importes con punto decimal y sin separador de miles. Junta los problemas de lectura, línea por línea, antes de armar
/// la tabla; los de dominio (huecos, importes en cero, mínimo mayor que máximo) los informa el motor, de a uno y con el mes.
/// </remarks>
public static partial class CargaDeValoresOficiales
{
    /// <summary>Nombre del recurso embebido (ver PrevisionAR.Web.csproj).</summary>
    public const string NombreDelRecurso = "PrevisionAR.Web.ValoresOficiales.valores-mensuales.csv";

    /// <summary>Títulos de las columnas, en el orden del archivo (se buscan por título).</summary>
    public static readonly IReadOnlyList<string> Columnas =
    [
        "mes", "movilidad", "haber_minimo", "haber_maximo", "pbu", "base_imponible_minima", "base_imponible_maxima", "norma", "fuente",
    ];

    // Solo publicaciones oficiales (regla 1 de CLAUDE.md).
    private static readonly string[] DominiosOficiales = ["boletinoficial.gob.ar", "argentina.gob.ar", "infoleg.gob.ar"];

    /// <summary>Carga la tabla que viene dentro del programa.</summary>
    public static ValoresOficialesCargados DelPrograma()
    {
        using var flujo = typeof(CargaDeValoresOficiales).Assembly.GetManifestResourceStream(NombreDelRecurso);
        if (flujo is null)
        {
            return ValoresOficialesCargados.ConProblemas(["El programa no trae el archivo de valores oficiales."]);
        }

        using var memoria = new MemoryStream();
        flujo.CopyTo(memoria);
        return Leer(memoria.ToArray());
    }

    /// <summary>Lee el contenido del archivo.</summary>
    public static ValoresOficialesCargados Leer(byte[] contenido)
    {
        var lectura = LectorDeCsv.Leer(contenido);
        if (lectura.Error is not null)
        {
            return ValoresOficialesCargados.ConProblemas([lectura.Error]);
        }

        var posiciones = new Dictionary<string, int>();
        var problemas = new List<string>();
        foreach (var columna in Columnas)
        {
            var posicion = IndiceDe(lectura.Titulos, columna);
            if (posicion < 0)
            {
                problemas.Add($"Falta la columna \"{columna}\".");
            }

            posiciones[columna] = posicion;
        }

        if (problemas.Count > 0)
        {
            return ValoresOficialesCargados.ConProblemas(problemas);
        }

        var filas = new List<ValoresDelMes>();
        foreach (var fila in lectura.Filas)
        {
            var leida = LeerFila(fila, posiciones, problemas);
            if (leida is not null)
            {
                filas.Add(leida);
            }
        }

        if (problemas.Count > 0)
        {
            return ValoresOficialesCargados.ConProblemas(problemas);
        }

        try
        {
            return new ValoresOficialesCargados(new TablaDeValoresMensuales(filas), []);
        }
        catch (TablaDeValoresInvalidaException error)
        {
            return ValoresOficialesCargados.ConProblemas([error.Message]);
        }
    }

    private static ValoresDelMes? LeerFila(FilaDeCsv fila, Dictionary<string, int> posiciones, List<string> problemas)
    {
        var cantidadAntes = problemas.Count;
        string Celda(string columna) =>
            posiciones[columna] < fila.Valores.Count ? fila.Valores[posiciones[columna]].Trim() : string.Empty;

        decimal Importe(string columna)
        {
            var texto = Celda(columna);
            if (decimal.TryParse(texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
            {
                return valor;
            }

            problemas.Add($"Línea {fila.Numero}: \"{columna}\" no es un número con punto decimal y sin separador de miles: \"{texto}\".");
            return 0m;
        }

        var mes = MesDelArchivo().Match(Celda("mes"));
        if (!mes.Success)
        {
            problemas.Add($"Línea {fila.Numero}: el mes tiene que ser aaaa-mm: \"{Celda("mes")}\".");
        }

        var movilidad = Importe("movilidad");
        var haberMinimo = Importe("haber_minimo");
        var haberMaximo = Importe("haber_maximo");
        var pbu = Importe("pbu");
        var baseMinima = Importe("base_imponible_minima");
        var baseMaxima = Importe("base_imponible_maxima");
        var norma = Celda("norma");
        var fuente = Celda("fuente");
        if (!EsFuenteOficial(fuente))
        {
            problemas.Add($"Línea {fila.Numero}: la fuente tiene que ser un link https al Boletín Oficial, argentina.gob.ar o InfoLEG: \"{fuente}\".");
        }

        if (problemas.Count > cantidadAntes)
        {
            return null;
        }

        return new ValoresDelMes(
            int.Parse(mes.Groups["anio"].Value, CultureInfo.InvariantCulture),
            int.Parse(mes.Groups["mes"].Value, CultureInfo.InvariantCulture),
            movilidad, haberMinimo, haberMaximo, pbu, baseMinima, baseMaxima, norma, fuente);
    }

    internal static bool EsFuenteOficial(string fuente) =>
        Uri.TryCreate(fuente, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && DominiosOficiales.Any(dominio =>
            uri.Host.Equals(dominio, StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith("." + dominio, StringComparison.OrdinalIgnoreCase));

    internal static int IndiceDe(IReadOnlyList<string> titulos, string columna)
    {
        for (var i = 0; i < titulos.Count; i++)
        {
            if (string.Equals(titulos[i], columna, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    [GeneratedRegex(@"^(?<anio>\d{4})-(?<mes>\d{2})$")]
    internal static partial Regex MesDelArchivo();
}
