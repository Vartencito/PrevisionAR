using System.Globalization;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Un renglón del "Detalle de remuneraciones" del PRPA, entendido aunque el lector de texto lo haya leído con errores
/// chicos. Un importe que no se pudo leer queda en <c>null</c> (lo completa o lo marca <see cref="ControlDeLaLectura"/>).
/// </summary>
/// <param name="Texto">El renglón tal como lo leyó el lector, para mostrarlo si hay que corregirlo a mano.</param>
/// <param name="Arreglos">Qué se corrigió al leerlo ("fecha con coma"), para avisar al abogado.</param>
public sealed record RenglonDelPrpa(int Anio, int Mes, decimal? Original, decimal? Actualizado, string Texto, IReadOnlyList<string> Arreglos)
{
    /// <summary>"04/2016".</summary>
    public string MesYAnio => $"{Mes:00}/{Anio}";
}

/// <summary>
/// Saca los renglones del PRPA del texto leído (de un PDF con texto o de las fotos), tolerando los errores típicos del
/// lector de texto: coma en lugar de punto en las fechas, una fecha incompleta, "/" en lugar de la coma decimal, un
/// importe cortado y los importes pasados al renglón de arriba. Solo lee: no calcula ni decide (ADR 0019 y 0024).
/// </summary>
/// <remarks>
/// El PRPA imprime una línea por mes: año, fecha desde, fecha hasta, cantidad de meses, moneda, importe original (6
/// decimales) e importe actualizado (4 decimales). La cantidad de decimales distingue un importe del otro.
/// </remarks>
public static partial class RenglonesDelPrpa
{
    public static IReadOnlyList<RenglonDelPrpa> Leer(IEnumerable<string> lineas)
    {
        ArgumentNullException.ThrowIfNull(lineas);
        var todas = lineas.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var renglones = new List<RenglonDelPrpa>();
        var sueltosUsados = new HashSet<int>();
        for (var i = 0; i < todas.Count; i++)
        {
            var renglon = LeerRenglon(todas[i]);
            if (renglon is null)
            {
                continue;
            }

            // El lector a veces pone los importes en un renglón suelto, arriba o abajo del suyo.
            if (renglon.Original is null && renglon.Actualizado is null)
            {
                // Cada renglón suelto se usa una sola vez: si no, dos meses vacíos vecinos se quedarían con los mismos importes.
                var posicion = new[] { i - 1, i + 1 }.Cast<int?>()
                    .FirstOrDefault(p => !sueltosUsados.Contains(p!.Value) && ImportesSueltos(todas, p.Value) is not null);
                if (posicion is { } usada && ImportesSueltos(todas, usada) is { } importes)
                {
                    sueltosUsados.Add(usada);
                    renglon = renglon with
                    {
                        Original = importes.Original,
                        Actualizado = importes.Actualizado,
                        Arreglos = [.. renglon.Arreglos, "importes leídos en un renglón aparte"],
                    };
                }
            }

            renglones.Add(renglon);
        }

        return renglones;
    }

    /// <summary>
    /// Si la línea parece un renglón del PRPA aunque no se haya podido entender (año dañado, "PES0S", varios meses):
    /// esas no se descartan, van al cuadro tal como se leyeron para que el abogado las vea y las corrija.
    /// </summary>
    public static bool PareceRenglon(string linea) =>
        RemuneracionesPegadas.EsLineaDelPrpa(linea) || PareceRenglonDanado().IsMatch(linea.Trim());

    /// <summary>La línea en el formato del PRPA, para el cuadro de remuneraciones (la lee <see cref="RemuneracionesPegadas"/>).</summary>
    public static string LineaNormal(int anio, int mes, decimal original, decimal actualizado)
    {
        var ultimoDia = DateTime.DaysInMonth(anio, mes);
        var cultura = CultureInfo.GetCultureInfo("es-AR");
        return $"{anio} 01.{mes:00}.{anio} {ultimoDia:00}.{mes:00}.{anio} 1 PESOS " +
               $"{original.ToString("0.000000", cultura)} {actualizado.ToString("0.0000", cultura)}";
    }

    private static RenglonDelPrpa? LeerRenglon(string linea)
    {
        var partes = Renglon().Match(linea);
        if (!partes.Success)
        {
            return null;
        }

        var anio = int.Parse(partes.Groups["anio"].Value, CultureInfo.InvariantCulture);
        var arreglos = new List<string>();
        var mes = MesDeLasFechas(partes.Groups["fechas"].Value, anio, arreglos);
        if (mes is null)
        {
            return null;
        }

        decimal? original = null;
        decimal? actualizado = null;
        foreach (var token in partes.Groups["importes"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var (valor, decimales, arreglado) = Importe(token);
            if (arreglado)
            {
                arreglos.Add($"\"{token}\" leído como importe");
            }

            if (valor is null)
            {
                continue;
            }

            if (decimales == 6 && original is null)
            {
                original = valor;
            }
            else if (decimales == 4 && actualizado is null)
            {
                actualizado = valor;
            }
        }

        return new RenglonDelPrpa(anio, mes.Value, original, actualizado, linea, arreglos);
    }

    // El mes sale de la fecha desde ("01.04.2016"); si está dañada, de la fecha hasta o de un "04.2016" suelto.
    private static int? MesDeLasFechas(string fechas, int anio, List<string> arreglos)
    {
        foreach (Match fecha in MesConAnio().Matches(fechas))
        {
            if (int.Parse(fecha.Groups["anio"].Value, CultureInfo.InvariantCulture) != anio)
            {
                continue;
            }

            var mes = int.Parse(fecha.Groups["mes"].Value, CultureInfo.InvariantCulture);
            if (mes is < 1 or > 12)
            {
                continue;
            }

            if (fecha.Value.Contains(',', StringComparison.Ordinal) || fecha.Value.Contains(' ', StringComparison.Ordinal) || !fecha.Groups["dia"].Success)
            {
                arreglos.Add($"fecha \"{fecha.Value}\" leída como {mes:00}/{anio}");
            }

            return mes;
        }

        return null;
    }

    private static (decimal? Original, decimal? Actualizado)? ImportesSueltos(List<string> lineas, int posicion)
    {
        if (posicion < 0 || posicion >= lineas.Count)
        {
            return null;
        }

        var suelto = SoloImportes().Match(lineas[posicion]);
        if (!suelto.Success)
        {
            return null;
        }

        return (Importe(suelto.Groups["original"].Value).Valor, Importe(suelto.Groups["actualizado"].Value).Valor);
    }

    // "[dato privado]" (6 decimales: original) o "[dato privado]" (4: actualizado). El lector a veces lee la coma como "/".
    private static (decimal? Valor, int Decimales, bool Arreglado) Importe(string token)
    {
        // La letra O en lugar del cero es el error más común del lector en números ("1OOOOO,OOOOOO").
        var sinLetras = token.Replace('O', '0').Replace('o', '0');
        var importe = ImporteDelPrpa().Match(sinLetras);
        if (!importe.Success)
        {
            return (null, 0, false);
        }

        var decimales = importe.Groups["decimales"].Value;
        var texto = importe.Groups["entero"].Value + "." + decimales;
        var valor = decimal.Parse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        return (valor, decimales.Length, importe.Groups["separador"].Value != "," || sinLetras != token);
    }

    [GeneratedRegex(@"^(?<anio>(?:19|20)\d{2})\s+(?<fechas>.+?)\s+(?<cantidad>1)\s*PESOS\b(?<importes>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Renglon();

    // "01.04.2016", "01,05.2016", "01 12.2021", "04,2016" (sin día).
    [GeneratedRegex(@"(?:(?<dia>\d{2})[.,\s])?(?<mes>\d{2})[.,](?<anio>\d{4})")]
    private static partial Regex MesConAnio();

    // Empieza como un año (aunque tenga una letra) y tiene una fecha o la moneda.
    [GeneratedRegex(@"^[\dOoIl]{4}\s+.*(?:\d{2}[.,]\d{4}|PES[O0]S)", RegexOptions.IgnoreCase)]
    private static partial Regex PareceRenglonDanado();

    [GeneratedRegex(@"^(?<original>\d+[,/]\d{6})\s+(?<actualizado>\d+[,/]\d{4})$")]
    private static partial Regex SoloImportes();

    [GeneratedRegex(@"^(?<entero>\d+)(?<separador>[,/])(?<decimales>\d{4}|\d{6})$")]
    private static partial Regex ImporteDelPrpa();
}
