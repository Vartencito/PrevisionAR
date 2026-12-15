using System.Globalization;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Detalle;

/// <summary>Años y meses de un tramo del "Tiempo Tomado para el Cálculo"; null si el PRPA lo deja en blanco.</summary>
public sealed record TiempoLeido(int? DependenciaAnios, int? DependenciaMeses, int? AutonomosAnios, int? AutonomosMeses, int? SimultaneosAnios, int? SimultaneosMeses)
{
    public static TiempoLeido Vacio { get; } = new(null, null, null, null, null, null);

    public bool EstaVacio => this == Vacio;
}

/// <summary>
/// La "Liquidación mensual" del PRPA: lo que ANSES liquida cada mes. Solo se lee; nada se calcula con estos importes salvo
/// completar uno que el lector no pudo leer entero, con el total que imprime el propio PRPA (y avisando).
/// </summary>
/// <param name="CierraConElTotal">Los haberes menos los descuentos dan el TOTAL impreso, sin completar nada.</param>
/// <param name="Completado">Nombre del concepto que se completó con el total ("PC"), o null.</param>
public sealed record LiquidacionLeida(
    decimal? Pbu,
    decimal? Pc,
    decimal? Pap,
    decimal? ZonaAustral,
    decimal? DescuentoLey24463,
    decimal? Total,
    bool CierraConElTotal,
    string? Completado)
{
    /// <summary>La liquidación trae la bonificación por zona austral (código 021 o el rótulo).</summary>
    public bool TieneZonaAustral => ZonaAustral is > 0m;
}

/// <summary>Lo que el PRPA ("detalle del beneficio") trae además de las 120 remuneraciones.</summary>
/// <param name="FechaInicialDePago">"desde dd.mm.aaaa con un haber mensual inicial": en general, la fecha de solicitud.</param>
public sealed record EncabezadoLeido(
    DateOnly? FechaInicialDePago,
    TiempoLeido HastaJunio1994,
    TiempoLeido DesdeJulio1994,
    decimal? HaberAutonomos,
    LiquidacionLeida? Liquidacion)
{
    /// <summary>"Sumatoria de Remuneraciones - Autonomos": con ella el promedio de autónomos se calcula redondeado (R007, criterio 13).</summary>
    public decimal? SumatoriaAutonomos { get; init; }

    /// <summary>Lo que el lector dejó dudoso (por ejemplo, un tramo del tiempo que aparece dos veces).</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}

/// <summary>
/// Lee del texto del PRPA (copiado del PDF o leído de sus fotos) la fecha inicial de pago, el tiempo tomado para el
/// cálculo, el Haber Autónomos y la liquidación mensual, para completar la pantalla "a la primera" (pedido del
/// responsable, 12/12/2026; ADR 0019). Solo encuentra datos: el abogado los ve en los campos y los corrige.
/// </summary>
/// <remarks>
/// El formato sale del PRPA de CD-001 (anonimizado). Los códigos de la liquidación (930 PBU, 931 PC, 932 PAP, 021
/// zona austral, 204 descuento Ley 24.463) son los que imprime ese PRPA; si el rótulo se lee, manda el rótulo. Que la
/// suma dé el TOTAL impreso es el control: si no da, se avisa.
/// </remarks>
public static partial class EncabezadoDelPrpa
{
    public static EncabezadoLeido Extraer(IReadOnlyList<string> lineas)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        var avisos = new List<string>();
        var (antes, despues) = TiempoTomado(lineas, avisos);
        return new EncabezadoLeido(FechaInicialDePago(lineas), antes, despues, HaberAutonomos(lineas), Liquidacion(lineas))
        {
            SumatoriaAutonomos = SumatoriaAutonomos(lineas),
            Avisos = avisos,
        };
    }

    private static DateOnly? FechaInicialDePago(IReadOnlyList<string> lineas)
    {
        var fechas = lineas.Select(l => DesdeConHaber().Match(l)).Where(m => m.Success).Select(Fecha).OfType<DateOnly>().Distinct().ToList();
        if (fechas.Count == 1)
        {
            return fechas[0];
        }

        // Si no está la notificación, la liquidación del retroactivo empieza en la misma fecha.
        var retroactivo = lineas.Select(l => LiquidacionDesde().Match(l)).Where(m => m.Success).Select(Fecha).OfType<DateOnly>().Distinct().ToList();
        return retroactivo.Count == 1 ? retroactivo[0] : null;
    }

    private static DateOnly? Fecha(Match m) =>
        DateOnly.TryParseExact($"{m.Groups["d"].Value}/{m.Groups["m"].Value}/{m.Groups["a"].Value}", "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha
            : null;

    // Entre "Tiempo Tomado para el Cálculo" y "Tiempo Total", cada renglón dice "Antes del 7/94" o "Después del 7/94".
    // El tipo (dependencia, autónomos, simultáneos) puede venir en el renglón o en el de arriba (el lector separa las
    // dos líneas de una celda). Un número con "aa." son años y con "mm." meses; sin marca, el primero son años y el
    // segundo meses. Un tramo que ya se cargó no se pisa: se avisa, porque el lector pudo perder un rótulo.
    private static (TiempoLeido Antes, TiempoLeido Despues) TiempoTomado(IReadOnlyList<string> lineas, List<string> avisos)
    {
        var inicio = IndiceDe(lineas, TiempoTomadoRotulo(), 0);
        if (inicio < 0)
        {
            return (TiempoLeido.Vacio, TiempoLeido.Vacio);
        }

        var antes = TiempoLeido.Vacio;
        var despues = TiempoLeido.Vacio;
        var tipo = (string?)null;
        for (var i = inicio + 1; i < lineas.Count && !TiempoTotal().IsMatch(lineas[i]); i++)
        {
            var linea = lineas[i];
            tipo = TipoDeAporte(linea) ?? tipo;
            var tramo = AntesODespues().Match(linea);
            if (!tramo.Success || tipo is null)
            {
                continue;
            }

            if (AniosYMeses(linea[..tramo.Index]) is not var (anios, meses))
            {
                continue;
            }

            var esAntes = tramo.Groups["antes"].Success;
            var actual = esAntes ? antes : despues;
            var yaCargado = tipo switch
            {
                "dependencia" => actual.DependenciaAnios is not null,
                "autonomos" => actual.AutonomosAnios is not null,
                _ => actual.SimultaneosAnios is not null,
            };
            if (yaCargado)
            {
                avisos.Add($"El tiempo tomado de {tipo} {(esAntes ? "antes" : "después")} del 7/94 aparece dos veces: se dejó el primero. Revise la tabla contra el PDF.");
                continue;
            }

            actual = tipo switch
            {
                "dependencia" => actual with { DependenciaAnios = anios, DependenciaMeses = meses },
                "autonomos" => actual with { AutonomosAnios = anios, AutonomosMeses = meses },
                _ => actual with { SimultaneosAnios = anios, SimultaneosMeses = meses },
            };
            if (esAntes)
            {
                antes = actual;
            }
            else
            {
                despues = actual;
            }
        }

        return (antes, despues);
    }

    private static (int Anios, int Meses)? AniosYMeses(string texto)
    {
        int? anios = null;
        int? meses = null;
        var sinMarca = new List<int>();
        foreach (Match n in NumeroConMarca().Matches(texto))
        {
            var valor = int.Parse(n.Groups["n"].Value, CultureInfo.InvariantCulture);
            switch (n.Groups["marca"].Value.ToLowerInvariant())
            {
                case "aa":
                    anios ??= valor;
                    break;
                case "mm":
                    meses ??= valor;
                    break;
                case "dd":
                    break;
                default:
                    sinMarca.Add(valor);
                    break;
            }
        }

        foreach (var valor in sinMarca)
        {
            if (anios is null)
            {
                anios = valor;
            }
            else if (meses is null)
            {
                meses = valor;
            }
        }

        return anios is null && meses is null ? null : (anios ?? 0, meses ?? 0);
    }

    private static string? TipoDeAporte(string linea) =>
        linea.Contains("Dependencia", StringComparison.OrdinalIgnoreCase) ? "dependencia"
        : linea.Contains("Simult", StringComparison.OrdinalIgnoreCase) ? "simultaneos"
        : linea.Contains("Autonom", StringComparison.OrdinalIgnoreCase) || linea.Contains("Autónom", StringComparison.OrdinalIgnoreCase) ? "autonomos"
        : null;

    private static decimal? HaberAutonomos(IReadOnlyList<string> lineas)
    {
        var importes = lineas.Select(l => HaberAutonomosRotulo().Match(l)).Where(m => m.Success)
            .Select(m => ImporteConDosDecimales().Match(m.Groups["resto"].Value)).Where(m => m.Success)
            .Select(m => RemuneracionesPegadas.Importe(m.Value)).OfType<decimal>().Distinct().ToList();
        return importes.Count == 1 ? importes[0] : null;
    }

    // "- Autonomos : 11918548,20  Periodo Dde: 08-1992 ..." (el renglón de la sumatoria, con guion; no el del tiempo).
    private static decimal? SumatoriaAutonomos(IReadOnlyList<string> lineas)
    {
        var importes = lineas.Select(l => SumatoriaAutonomosRotulo().Match(l)).Where(m => m.Success)
            .Select(m => RemuneracionesPegadas.Importe(m.Groups["importe"].Value)).OfType<decimal>().Distinct().ToList();
        return importes.Count == 1 ? importes[0] : null;
    }

    private sealed record Concepto(string Nombre, bool EsDescuento, decimal? Importe);

    // Los conceptos que se pueden completar con el total: los que se vieron en un PRPA real, con su signo conocido.
    private static readonly string[] ConocidosParaCompletar = ["PBU", "PC", "PAP", "zona austral", "descuento Ley 24.463"];

    private static LiquidacionLeida? Liquidacion(IReadOnlyList<string> lineas)
    {
        var inicio = IndiceDe(lineas, LiquidacionMensual(), 0);
        if (inicio < 0)
        {
            return null;
        }

        var conceptos = new List<Concepto>();
        decimal? total = null;
        for (var i = inicio + 1; i < lineas.Count; i++)
        {
            if (TotalRotulo().Match(lineas[i]) is { Success: true } fin)
            {
                var importe = ImporteConDosDecimales().Match(fin.Groups["resto"].Value);
                total = importe.Success ? RemuneracionesPegadas.Importe(importe.Value) : null;
                break;
            }

            if (CodigoDeConcepto().Match(lineas[i]) is { Success: true } renglon)
            {
                var codigo = int.Parse(renglon.Groups["codigo"].Value, CultureInfo.InvariantCulture);
                var resto = renglon.Groups["resto"].Value;
                var importes = ImporteConDosDecimales().Matches(resto);
                var importe = importes.Count > 0 ? RemuneracionesPegadas.Importe(importes[^1].Value) : null;
                // Signo: convención A VALIDAR, sacada del PRPA de CD-001 (204 y 329 descuentan; 021 y 930-932 suman). Si se
                // equivoca con un concepto desconocido, la suma no da el total y se avisa; nunca se completa ese concepto.
                var nombre = NombreDelConcepto(codigo, resto);
                conceptos.Add(new Concepto(nombre, nombre == "descuento Ley 24.463" || codigo is >= 200 and < 700, importe));
            }
        }

        if (conceptos.Count == 0)
        {
            return null;
        }

        var faltan = conceptos.Where(c => c.Importe is null).ToList();
        var suma = conceptos.Where(c => c.Importe is not null).Sum(c => c.EsDescuento ? -c.Importe!.Value : c.Importe!.Value);
        var cierra = faltan.Count == 0 && total == suma;
        string? completado = null;
        if (faltan.Count == 1 && total is { } t && ConocidosParaCompletar.Contains(faltan[0].Nombre))
        {
            var falta = faltan[0];
            var importe = falta.EsDescuento ? suma - t : t - suma;
            if (importe > 0m)
            {
                conceptos[conceptos.IndexOf(falta)] = falta with { Importe = importe };
                completado = falta.Nombre;
            }
        }

        decimal? De(string nombre) => conceptos.FirstOrDefault(c => c.Nombre == nombre)?.Importe;
        return new LiquidacionLeida(De("PBU"), De("PC"), De("PAP"), De("zona austral"), De("descuento Ley 24.463"), total, cierra, completado);
    }

    // Primero el rótulo (sin puntos ni espacios: "P.A. P" → "PAP"); si el lector no lo trajo, el código del PRPA.
    private static string NombreDelConcepto(int codigo, string resto)
    {
        // Sin los importes: "P.C. 324.463,10" no tiene que parecer "Ley 24.463".
        var sinImportes = ImporteConDosDecimales().Replace(resto, " ");
        var rotulo = new string(sinImportes.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return rotulo switch
        {
            _ when rotulo.Contains("ZONAAUSTRAL", StringComparison.Ordinal) => "zona austral",
            _ when rotulo.Contains("24463", StringComparison.Ordinal) => "descuento Ley 24.463",
            _ when rotulo.StartsWith("PAP", StringComparison.Ordinal) => "PAP",
            _ when rotulo.StartsWith("PBU", StringComparison.Ordinal) => "PBU",
            _ when rotulo.StartsWith("PC", StringComparison.Ordinal) => "PC",
            _ => codigo switch
            {
                930 => "PBU",
                931 => "PC",
                932 => "PAP",
                21 => "zona austral",
                204 => "descuento Ley 24.463",
                _ => $"código {codigo:000}",
            },
        };
    }

    private static int IndiceDe(IReadOnlyList<string> lineas, Regex rotulo, int desde)
    {
        for (var i = desde; i < lineas.Count; i++)
        {
            if (rotulo.IsMatch(lineas[i]))
            {
                return i;
            }
        }

        return -1;
    }

    [GeneratedRegex(@"desde\s+(?<d>\d{2})[./](?<m>\d{2})[./](?<a>\d{4})\s+con\b", RegexOptions.IgnoreCase)]
    private static partial Regex DesdeConHaber();

    [GeneratedRegex(@"LIQUIDACI[OÓ]N\s+DESDE\s+(?<d>\d{2})[./](?<m>\d{2})[./](?<a>\d{4})\s+AL\b", RegexOptions.IgnoreCase)]
    private static partial Regex LiquidacionDesde();

    [GeneratedRegex(@"Tiempo\s+Tomado", RegexOptions.IgnoreCase)]
    private static partial Regex TiempoTomadoRotulo();

    [GeneratedRegex(@"Tiempo\s+Total", RegexOptions.IgnoreCase)]
    private static partial Regex TiempoTotal();

    [GeneratedRegex(@"(?:(?<antes>Antes)|Despu[eé]s)\s+del\s+7/94", RegexOptions.IgnoreCase)]
    private static partial Regex AntesODespues();

    // "15 aa.", "5 mm.", "19 dd." o un número suelto; nunca el 7 ni el 94 de "7/94".
    [GeneratedRegex(@"(?<![\d/.,])(?<n>\d{1,2})(?![\d/.,])(?:\s*(?<marca>aa|mm|dd)\b)?", RegexOptions.IgnoreCase)]
    private static partial Regex NumeroConMarca();

    [GeneratedRegex(@"Haber\s+Aut[oó]nomos\s*:?(?<resto>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex HaberAutonomosRotulo();

    [GeneratedRegex(@"^\s*-\s*Aut[oó]nomos\s*:\s*(?<importe>\d[\d.]*,\d{2,4})(?![\d,])", RegexOptions.IgnoreCase)]
    private static partial Regex SumatoriaAutonomosRotulo();

    // Algunos PRPA ponen un guion: "DETALLE DE LIQUIDACION DESDE  - MENSUAL".
    [GeneratedRegex(@"LIQUIDACI[OÓ]N\s+DESDE\s+(?:-\s*)?MENSUAL", RegexOptions.IgnoreCase)]
    private static partial Regex LiquidacionMensual();

    [GeneratedRegex(@"^\s*TOTAL\s*:?(?<resto>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex TotalRotulo();

    [GeneratedRegex(@"^\s*(?<codigo>\d{3})(?!\d)(?<resto>.*)$")]
    private static partial Regex CodigoDeConcepto();

    // Con o sin puntos de miles: el PRPA de ANSES imprime "[dato privado]" y las copias, a veces, "[dato privado]".
    [GeneratedRegex(@"(?<![\d.,])(?:\d{1,3}(?:\.\d{3})+|\d+),\d{2}(?![\d,])")]
    private static partial Regex ImporteConDosDecimales();
}
