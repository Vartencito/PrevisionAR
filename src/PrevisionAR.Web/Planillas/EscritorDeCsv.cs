using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace PrevisionAR.Web.Planillas;

/// <summary>
/// Escribe una hoja como CSV pensado para Excel en español de Argentina (ADR 0022, decisión 2, opción A): UTF-8 con BOM
/// (si no, Excel muestra mal las tildes), separador punto y coma (la coma es el separador decimal), fechas dd/mm/aaaa
/// y fin de línea de Windows. Sin dominio: no conoce casos. Todo en memoria.
/// </summary>
public static class EscritorDeCsv
{
    public const char Separador = ';';

    // Excel toma como fórmula un texto que empieza con alguno de estos caracteres al abrir un CSV. Se les antepone un
    // apóstrofo, que Excel no muestra; el lector de la plantilla lo quita (inyección de fórmulas, ADR 0022).
    private static readonly char[] InicioDeFormula = ['=', '+', '-', '@', '\t', '\r'];

    // Fecha fija de las entradas del zip: dos exportaciones iguales dan los mismos bytes.
    private static readonly DateTimeOffset FechaDeLasEntradas = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>El texto del CSV (sin BOM: lo agrega <see cref="ABytes"/>).</summary>
    public static string Escribir(HojaDePlanilla hoja)
    {
        ArgumentNullException.ThrowIfNull(hoja);
        var texto = new StringBuilder();
        Fila(texto, hoja.Columnas.Select(Celda.Texto).ToList(), hoja.Columnas.Count);
        foreach (var fila in hoja.Filas)
        {
            Fila(texto, fila, hoja.Columnas.Count);
        }

        return texto.ToString();
    }

    /// <summary>
    /// Varias hojas en un solo CSV, una debajo de la otra: el nombre de la hoja en un renglón, sus columnas y filas, y un
    /// renglón en blanco. Es lo más simple de abrir con doble clic (el .zip de <see cref="Comprimir"/> pide descomprimir).
    /// </summary>
    public static string EscribirSeguidas(IReadOnlyList<HojaDePlanilla> hojas)
    {
        ArgumentNullException.ThrowIfNull(hojas);
        var texto = new StringBuilder();
        foreach (var hoja in hojas)
        {
            if (texto.Length > 0)
            {
                texto.Append("\r\n");
            }

            Fila(texto, [Celda.Texto(hoja.Nombre)], 1);
            texto.Append(Escribir(hoja));
        }

        return texto.ToString();
    }

    /// <summary>UTF-8 con BOM, que es lo que Excel necesita para reconocer las tildes.</summary>
    public static byte[] ABytes(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);
        return [.. Encoding.UTF8.GetPreamble(), .. new UTF8Encoding(false).GetBytes(csv)];
    }

    /// <summary>Varias hojas en un <c>.zip</c>, un CSV por hoja con el nombre de archivo indicado.</summary>
    public static byte[] Comprimir(IReadOnlyList<(string NombreDeArchivo, HojaDePlanilla Hoja)> hojas)
    {
        ArgumentNullException.ThrowIfNull(hojas);
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (nombre, hoja) in hojas)
            {
                var entrada = zip.CreateEntry(nombre, CompressionLevel.Optimal);
                entrada.LastWriteTime = FechaDeLasEntradas;
                using var flujo = entrada.Open();
                flujo.Write(ABytes(Escribir(hoja)));
            }
        }

        return memoria.ToArray();
    }

    /// <summary>Un valor de texto listo para el CSV: neutralizado si parece fórmula y entre comillas si hace falta.</summary>
    public static string Texto(string valor)
    {
        ArgumentNullException.ThrowIfNull(valor);
        if (valor.Length > 0 && Array.IndexOf(InicioDeFormula, valor[0]) >= 0)
        {
            valor = "'" + valor;
        }

        return valor.IndexOfAny([Separador, '"', '\r', '\n']) >= 0 ? $"\"{valor.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : valor;
    }

    private static void Fila(StringBuilder texto, IReadOnlyList<Celda> celdas, int columnas)
    {
        for (var i = 0; i < Math.Max(columnas, celdas.Count); i++)
        {
            if (i > 0)
            {
                texto.Append(Separador);
            }

            texto.Append(i < celdas.Count ? Valor(celdas[i]) : string.Empty);
        }

        texto.Append("\r\n");
    }

    private static string Valor(Celda celda) => celda switch
    {
        CeldaVacia => string.Empty,
        CeldaDeTexto t => Texto(t.Valor),
        CeldaSiNo s => s.ComoTexto,
        CeldaEntera e => e.Valor.ToString(CultureInfo.InvariantCulture),
        // Coma decimal y sin separador de miles: así lo abre el Excel en español con ";" como separador.
        CeldaDecimal d => d.Valor.ToString(CultureInfo.InvariantCulture).Replace('.', ','),
        CeldaDeFecha f => f.Valor.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture),
        _ => throw new ArgumentOutOfRangeException(nameof(celda), celda, "Tipo de celda no contemplado."),
    };
}
