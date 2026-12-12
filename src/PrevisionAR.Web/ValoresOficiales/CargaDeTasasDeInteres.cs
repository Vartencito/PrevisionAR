using System.Globalization;
using System.Text;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.ValoresOficiales;

/// <summary>Una tasa que el abogado puede elegir para los intereses (R016), con su fuente y los días que cubre.</summary>
public sealed record TasaDisponible(SerieDeTasaAcumulada Serie, string Fuente, string Link, DateOnly Desde, DateOnly Hasta);

/// <summary>Tasas que trae el programa y los problemas al leerlas (una tasa rota no se ofrece y se avisa).</summary>
public sealed record TasasDeInteresCargadas(IReadOnlyList<TasaDisponible> Tasas, IReadOnlyList<string> Problemas)
{
    public TasaDisponible? Buscar(string? nombre) => Tasas.FirstOrDefault(t => t.Serie.Nombre == nombre);
}

/// <summary>
/// Carga la serie diaria de la tasa pasiva del BCRA (Com. 14290), embebida desde
/// docs/conocimiento/series-para-reajuste/tasa-pasiva-bcra.csv (columnas fecha;valor, con su doble control en el README).
/// Puro, salvo <see cref="DelPrograma"/>, que lee el archivo embebido.
/// </summary>
public static class CargaDeTasasDeInteres
{
    public const string TasaPasivaBcra = "Tasa pasiva promedio del BCRA (Com. 14290)";
    public const string RecursoTasaPasiva = "PrevisionAR.Web.ValoresOficiales.tasa-pasiva-bcra.csv";

    public static TasasDeInteresCargadas DelPrograma() => Leer(LeerRecurso(RecursoTasaPasiva));

    public static TasasDeInteresCargadas Leer(byte[]? tasaPasiva)
    {
        if (tasaPasiva is null)
        {
            return new([], ["No se encontró la tasa pasiva del BCRA dentro del programa: los intereses no se pueden calcular."]);
        }

        var valores = new Dictionary<DateOnly, decimal>();
        var problemas = new List<string>();
        var lineas = Encoding.UTF8.GetString(tasaPasiva).TrimStart('﻿').Split('\n');
        if (lineas.Length == 0 || lineas[0].Trim() != "fecha;valor")
        {
            return new([], ["La tasa pasiva del BCRA no tiene las columnas fecha;valor: no se ofrece."]);
        }

        for (var i = 1; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (linea.Length == 0)
                continue;
            var partes = linea.Split(';');
            if (partes.Length != 2
                || !DateOnly.TryParseExact(partes[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
                || !decimal.TryParse(partes[1], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var valor))
            {
                problemas.Add($"Tasa pasiva del BCRA, línea {i + 1}: no se entiende \"{linea}\".");
                continue;
            }

            if (!valores.TryAdd(fecha, valor))
            {
                problemas.Add($"Tasa pasiva del BCRA, línea {i + 1}: el día {fecha:dd/MM/yyyy} está repetido.");
            }
        }

        // Una serie con problemas no se ofrece: un día mal leído cambiaría los intereses sin que nadie lo note.
        if (problemas.Count > 0 || valores.Count == 0)
        {
            return new([], problemas.Count > 0 ? problemas : ["La tasa pasiva del BCRA está vacía: no se ofrece."]);
        }

        var tasa = new TasaDisponible(new SerieDeTasaAcumulada(TasaPasivaBcra, valores), "BCRA, Comunicado 14290 (API oficial, variable 43)",
            "https://www.bcra.gob.ar/archivos/Pdfs/comytexord/P14290.pdf", valores.Keys.Min(), valores.Keys.Max());
        return new([tasa], []);
    }

    private static byte[]? LeerRecurso(string nombre)
    {
        using var flujo = typeof(CargaDeTasasDeInteres).Assembly.GetManifestResourceStream(nombre);
        if (flujo is null)
            return null;
        using var memoria = new MemoryStream();
        flujo.CopyTo(memoria);
        return memoria.ToArray();
    }
}
