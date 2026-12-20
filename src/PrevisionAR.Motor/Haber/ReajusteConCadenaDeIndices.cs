using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>
/// Una serie que el abogado usa en la cadena (RIPTE, ISBIC, movilidad...). Si <paramref name="SonPorcentajes"/>, cada
/// valor es el aumento del mes como fracción (10 % = 0,10) y se convierte en índice acumulado (ficha R014, enunciado 4).
/// </summary>
/// <param name="Valores">Valor de cada mes, por (año, mes).</param>
public sealed record SerieParaReajuste(string Nombre, IReadOnlyDictionary<(int Anio, int Mes), decimal> Valores, bool SonPorcentajes = false);

/// <summary>Un tramo de la cadena: la serie y el último mes en que se usa.</summary>
public sealed record TramoDeLaCadena(SerieParaReajuste Serie, int AnioFinal, int MesFinal);

/// <summary>Un mes a reajustar.</summary>
public sealed record RemuneracionAReajustar(int Anio, int Mes, decimal Remuneracion);

/// <summary>Datos del reajuste. Todo lo elige el abogado: cadena, mes de adquisición y corte (ficha R014).</summary>
public sealed record DatosDeReajuste(
    int AnioDeAdquisicion, int MesDeAdquisicion, CorteDeDecimales Corte, IReadOnlyList<TramoDeLaCadena> Cadena,
    IReadOnlyList<RemuneracionAReajustar> Remuneraciones);

/// <summary>Un mes reajustado, o el motivo por el que no se pudo (nunca las dos cosas).</summary>
/// <param name="Tramos">Tramos usados, por ejemplo "ISBIC 05/2005 a 02/2009; RIPTE 02/2009 a 12/2025" (criterio 8).</param>
public sealed record RemuneracionReajustada(
    int Anio, int Mes, decimal Remuneracion, decimal? Coeficiente, decimal? Actualizada, string? Tramos, string? Motivo)
{
    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>Resultado del reajuste.</summary>
public sealed record ResultadoDeReajuste(IReadOnlyList<RemuneracionReajustada> Meses)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.ReajusteConCadenaDeIndices;
}

/// <summary>
/// R014 — Reajuste: cada remuneración × el coeficiente de la cadena de índices que armó el abogado. No elige índices
/// ni tramos: solo aplica la cadena. Ficha: docs/normativa/R014-reajuste-con-cadena-de-indices.md
/// </summary>
public static class ReajusteConCadenaDeIndices
{
    /// <summary>Índice de una serie de porcentajes el mes anterior a su primer aumento (enunciado 4, A VALIDAR, REA-13).</summary>
    public const decimal BaseDeLosPorcentajes = 100m;

    /// <exception cref="ArgumentException">La cadena no es válida (criterio 6).</exception>
    public static ResultadoDeReajuste Calcular(DatosDeReajuste datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Cadena);
        ArgumentNullException.ThrowIfNull(datos.Remuneraciones);
        ValidarCadena(datos);

        var adquisicion = Numero(datos.AnioDeAdquisicion, datos.MesDeAdquisicion);
        var tramos = datos.Cadena
            .Select(t => new Tramo(t.Serie.Nombre, Numero(t.AnioFinal, t.MesFinal), Indices(t.Serie, out var hueco), hueco))
            .ToList();
        return new ResultadoDeReajuste(datos.Remuneraciones.Select(r => Reajustar(r, adquisicion, tramos, datos.Corte)).ToList());
    }

    /// <summary>
    /// Promedio de las reajustadas (R009), con el tope que eligió el abogado y, si hay períodos de autónomo, el recorte
    /// proporcional de los meses simultáneos de R022 rehecho con la reajustada (enunciado 8, A VALIDAR, REA-59). La renta
    /// del PRPA no se reajusta. Null si algún mes quedó sin coeficiente: sin las 120 no hay promedio.
    /// </summary>
    /// <param name="tope">Tope elegido por el abogado, o null si no se aplica (entonces tampoco se recorta).</param>
    public static ResultadoDelPromedio? PromedioReajustado(
        ResultadoDeReajuste reajuste, decimal? tope, IReadOnlyList<PeriodoDeAportesAutonomos> autonomos)
    {
        ArgumentNullException.ThrowIfNull(reajuste);
        ArgumentNullException.ThrowIfNull(autonomos);
        if (reajuste.Meses.Any(m => m.Actualizada is null))
            return null;

        var reajustadas = reajuste.Meses
            .Select(m => new RemuneracionMensual(m.Anio, m.Mes, m.Remuneracion, m.Coeficiente!.Value) { ActualizadaInformada = m.Actualizada })
            .ToList();
        return PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(reajustadas) { Tope = tope, Autonomos = autonomos });
    }

    private static RemuneracionReajustada Reajustar(
        RemuneracionAReajustar r, int adquisicion, List<Tramo> tramos, CorteDeDecimales corte)
    {
        if (!MesValido(r.Anio, r.Mes))
            return SinReajustar(r, $"{r.Mes}/{r.Anio} no es un mes válido.");
        var mes = Numero(r.Anio, r.Mes);
        if (mes > adquisicion)
            return SinReajustar(r, $"Es posterior al mes de adquisición ({Texto(adquisicion)}).");

        // Enunciado 2: el mes pertenece al primer tramo cuyo final no es anterior a él.
        var j = tramos.FindIndex(t => mes <= t.Fin);
        var coeficiente = 1m;
        var partes = new List<string>();
        var desde = mes;
        try
        {
            for (var i = j; i < tramos.Count; i++)
            {
                var tramo = tramos[i];
                if (!tramo.Indices.TryGetValue(desde, out var inicial))
                    return SinReajustar(r, Falta(tramo, desde));
                if (!tramo.Indices.TryGetValue(tramo.Fin, out var final))
                    return SinReajustar(r, Falta(tramo, tramo.Fin));
                coeficiente *= final / inicial;
                partes.Add($"{tramo.Nombre} {Texto(desde)} a {Texto(tramo.Fin)}");
                desde = ArranqueDelTramoSiguiente(tramo.Fin);
            }

            var actualizada = ActualizacionDeRemuneraciones.Cortar(r.Remuneracion * coeficiente, corte);
            return new(r.Anio, r.Mes, r.Remuneracion, coeficiente, actualizada, string.Join("; ", partes), null);
        }
        catch (OverflowException)
        {
            return SinReajustar(r, "El coeficiente da un número demasiado grande: revise los valores de las series de la cadena.");
        }
    }

    /// <summary>Enunciado 3: el tramo siguiente arranca en el último mes del anterior (A VALIDAR, REA-13).</summary>
    private static int ArranqueDelTramoSiguiente(int finDelTramo) => finDelTramo;

    /// <summary>Criterio 6: con tramos, finales crecientes y el último en el mes de adquisición.</summary>
    private static void ValidarCadena(DatosDeReajuste datos)
    {
        if (datos.Cadena.Count == 0)
            throw new ArgumentException("La cadena de índices no tiene tramos: cargue al menos uno.", nameof(datos));
        if (!MesValido(datos.AnioDeAdquisicion, datos.MesDeAdquisicion))
            throw new ArgumentException($"{datos.MesDeAdquisicion}/{datos.AnioDeAdquisicion} no es un mes de adquisición válido.", nameof(datos));
        if (datos.Remuneraciones.Any(r => r is null))
            throw new ArgumentException("Hay un renglón de remuneraciones vacío.", nameof(datos));
        for (var i = 0; i < datos.Cadena.Count; i++)
        {
            var t = datos.Cadena[i];
            if (t?.Serie?.Valores is null)
                throw new ArgumentException($"El tramo {i + 1} no tiene serie o la serie no tiene valores.", nameof(datos));
            if (!MesValido(t.AnioFinal, t.MesFinal))
                throw new ArgumentException($"El tramo {i + 1} ({t.Serie.Nombre}) no tiene un último mes válido.", nameof(datos));
            ValidarValores(t.Serie, i + 1);
            if (i > 0 && Numero(t.AnioFinal, t.MesFinal) <= Numero(datos.Cadena[i - 1].AnioFinal, datos.Cadena[i - 1].MesFinal))
                throw new ArgumentException(
                    $"El tramo {i + 1} ({t.Serie.Nombre}) tiene que terminar después que el tramo {i} ({datos.Cadena[i - 1].Serie.Nombre}).", nameof(datos));
        }

        var ultimo = datos.Cadena[^1];
        if (Numero(ultimo.AnioFinal, ultimo.MesFinal) != Numero(datos.AnioDeAdquisicion, datos.MesDeAdquisicion))
            throw new ArgumentException(
                $"El último tramo ({ultimo.Serie.Nombre}) termina en {Texto(Numero(ultimo.AnioFinal, ultimo.MesFinal))} y tiene que terminar " +
                $"en el mes de adquisición ({Texto(Numero(datos.AnioDeAdquisicion, datos.MesDeAdquisicion))}).", nameof(datos));
    }

    /// <summary>Meses válidos; índices mayores que 0; porcentajes entre -100 % y 100 % (detecta 10 cargado en vez de 0,10).</summary>
    private static void ValidarValores(SerieParaReajuste serie, int tramo)
    {
        foreach (var ((anio, mes), valor) in serie.Valores)
        {
            if (!MesValido(anio, mes))
                throw new ArgumentException($"La serie {serie.Nombre} (tramo {tramo}) tiene un mes inválido: {mes}/{anio}.");
            if (serie.SonPorcentajes && valor is <= -1m or > 1m)
                throw new ArgumentException(
                    $"La serie {serie.Nombre} tiene {valor} en {ValoresDelMes.FormatoDeMes(anio, mes)}: los porcentajes van como fracción (10 % = 0,10). ¿Cargó 10 en vez de 0,10?");
            if (!serie.SonPorcentajes && valor <= 0m)
                throw new ArgumentException(
                    $"La serie {serie.Nombre} tiene {valor} en {ValoresDelMes.FormatoDeMes(anio, mes)}: un índice tiene que ser mayor que 0.");
        }
    }

    /// <summary>
    /// Índice de cada mes. Una serie de porcentajes vale 100 el mes anterior al primer aumento y cada mes multiplica
    /// el anterior por (1 + porcentaje); si falta un mes, desde ahí no hay índice (enunciados 4 y 6, A VALIDAR, REA-13).
    /// </summary>
    /// <param name="hueco">Primer mes que falta en una serie de porcentajes: desde ahí no hay índice.</param>
    private static Dictionary<int, decimal> Indices(SerieParaReajuste serie, out int? hueco)
    {
        hueco = null;
        var valores = serie.Valores.ToDictionary(v => Numero(v.Key.Anio, v.Key.Mes), v => v.Value);
        if (!serie.SonPorcentajes || valores.Count == 0)
            return valores;

        var primero = valores.Keys.Min();
        var ultimo = valores.Keys.Max();
        var indices = new Dictionary<int, decimal> { [primero - 1] = BaseDeLosPorcentajes };
        try
        {
            for (var mes = primero; mes <= ultimo; mes++)
            {
                if (!valores.TryGetValue(mes, out var porcentaje))
                {
                    hueco = mes;
                    break;
                }

                indices[mes] = indices[mes - 1] * (1m + porcentaje);
            }
        }
        catch (OverflowException)
        {
            throw new ArgumentException($"La serie {serie.Nombre} acumula un índice demasiado grande: revise sus porcentajes.");
        }

        return indices;
    }

    private static string Falta(Tramo tramo, int mes) =>
        tramo.Hueco is { } hueco && mes > hueco
            ? $"La serie {tramo.Nombre} no tiene {Texto(hueco)}, y sin ese mes no hay índice desde ahí."
            : $"La serie {tramo.Nombre} no tiene {Texto(mes)}.";

    private static bool MesValido(int anio, int mes) =>
        mes is >= 1 and <= 12 && anio >= FechasAdmitidas.Minima.Year && anio <= FechasAdmitidas.Maxima.Year;

    private sealed record Tramo(string Nombre, int Fin, Dictionary<int, decimal> Indices, int? Hueco);

    private static RemuneracionReajustada SinReajustar(RemuneracionAReajustar r, string motivo) =>
        new(r.Anio, r.Mes, r.Remuneracion, null, null, null, motivo);

    /// <summary>Meses contados desde el año 0, para comparar y sumar sin fechas.</summary>
    private static int Numero(int anio, int mes) => anio * 12 + mes - 1;

    private static string Texto(int numero) => ValoresDelMes.FormatoDeMes(numero / 12, numero % 12 + 1);
}
