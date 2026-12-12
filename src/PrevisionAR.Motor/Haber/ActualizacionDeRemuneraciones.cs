using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>Cómo se cortan los decimales de cada remuneración actualizada (ficha R011, criterio 2). Sin valor por defecto (R009-10).</summary>
public enum CorteDeDecimales
{
    SinCortar,
    TruncarA4,
    RedondearA4,
}

/// <summary>De dónde salió una actualizada (ficha R011, criterio 7).</summary>
public enum OrigenDeLaActualizada
{
    SerieOficial,
    IndiceDelAbogado,
    CoeficienteDelAbogado,
    Prpa,
}

/// <summary>Un mes a actualizar.</summary>
/// <param name="CoeficienteDelAbogado">Coeficiente que cargó el abogado para ese mes; pisa el de la serie (criterio 5).</param>
/// <param name="ActualizadoDelPrpa">Actualizado que imprime el PRPA, para comparar (criterio 6).</param>
/// <param name="UsarElDelPrpa">El abogado pidió usar el actualizado del PRPA tal cual en este mes.</param>
public sealed record RemuneracionAActualizar(
    int Anio, int Mes, decimal Remuneracion, decimal? CoeficienteDelAbogado = null, decimal? ActualizadoDelPrpa = null, bool UsarElDelPrpa = false);

/// <summary>Índice del mes de adquisición que cargó el abogado porque la serie todavía no lo tiene (criterio 4).</summary>
public sealed record IndiceCargado(decimal Indice, string Norma);

/// <summary>Datos de la actualización: mes del índice, corte y meses. El abogado elige el mes y el corte (R009-9, R009-10).</summary>
public sealed record DatosDeActualizacion(
    int AnioDelIndice, int MesDelIndice, CorteDeDecimales Corte, IReadOnlyList<RemuneracionAActualizar> Remuneraciones, IndiceCargado? IndiceCargado = null);

/// <summary>Un mes actualizado, o el motivo por el que no se pudo (nunca las dos cosas).</summary>
/// <param name="Origen">De dónde salió la actualizada (texto en <see cref="Fuente"/>).</param>
/// <param name="DiferenciaConPrpa">Actualizada calculada − PRPA, si el renglón trae el del PRPA.</param>
public sealed record RemuneracionActualizada(
    int Anio, int Mes, decimal Remuneracion, decimal? Coeficiente, decimal? Actualizada, OrigenDeLaActualizada? Origen,
    string? Fuente, decimal? DiferenciaConPrpa, string? Motivo)
{
    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>Resultado de la actualización.</summary>
/// <param name="Motivo">Si no hay índice del mes de adquisición y el abogado no lo cargó: por qué (criterio 3).</param>
public sealed record ResultadoDeActualizacion(IReadOnlyList<RemuneracionActualizada> Meses, string? Motivo, string VersionDeLaSerie)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.ActualizacionDeRemuneraciones;
}

/// <summary>
/// R011 — Actualización de las remuneraciones: remuneración × (índice del mes de adquisición ÷ índice del mes devengado),
/// con el corte de decimales que eligió el abogado, sus coeficientes cargados y el actualizado del PRPA para comparar.
/// Ficha: docs/normativa/R011-actualizacion-de-remuneraciones.md
/// </summary>
public static class ActualizacionDeRemuneraciones
{
    public static ResultadoDeActualizacion Calcular(DatosDeActualizacion datos, SerieDeIndices serie)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(serie);
        ArgumentNullException.ThrowIfNull(datos.Remuneraciones);

        if (MesInvalido(datos.AnioDelIndice, datos.MesDelIndice) is { } invalido)
        {
            var motivo = $"Mes del índice: {invalido}";
            return new ResultadoDeActualizacion(
                datos.Remuneraciones.Select(r => SinActualizar(r, motivo)).ToList(), motivo, serie.Version);
        }

        var (indice, fuenteDelIndice, origenDelIndice, motivoGeneral) = IndiceDeAdquisicion(datos, serie);
        var meses = datos.Remuneraciones.Select(r => Actualizar(r, datos, serie, indice, fuenteDelIndice, origenDelIndice, motivoGeneral)).ToList();
        return new ResultadoDeActualizacion(meses, motivoGeneral, serie.Version);
    }

    private static (decimal? Indice, string? Fuente, OrigenDeLaActualizada Origen, string? Motivo) IndiceDeAdquisicion(
        DatosDeActualizacion datos, SerieDeIndices serie)
    {
        if (datos.IndiceCargado is { } cargado)
        {
            if (cargado.Indice <= 0m || string.IsNullOrWhiteSpace(cargado.Norma))
            {
                return (null, null, OrigenDeLaActualizada.IndiceDelAbogado,
                    "El índice cargado tiene que ser mayor que cero y decir de qué disposición sale.");
            }

            // Enunciado 4: el índice cargado es solo para un mes que la serie todavía no tiene; nunca pisa el oficial.
            if (serie.Buscar(datos.AnioDelIndice, datos.MesDelIndice).Indice is { } oficial)
            {
                return (null, null, OrigenDeLaActualizada.IndiceDelAbogado,
                    $"La serie ya tiene el índice de {ValoresDelMes.FormatoDeMes(datos.AnioDelIndice, datos.MesDelIndice)} " +
                    $"({oficial}, {serie.UltimaDisposicion.Norma}). Quite el índice cargado o use un coeficiente por mes.");
            }

            return (cargado.Indice, $"índice cargado por el abogado ({cargado.Norma})", OrigenDeLaActualizada.IndiceDelAbogado, null);
        }

        // Se guarda una sola serie, la del anexo de la última disposición (ADR 0024, decisión 2): esa es la cita.
        var busqueda = serie.Buscar(datos.AnioDelIndice, datos.MesDelIndice);
        return busqueda.Indice is { } indice
            ? (indice, $"serie oficial ({serie.UltimaDisposicion.Norma})", OrigenDeLaActualizada.SerieOficial, null)
            : (null, null, OrigenDeLaActualizada.SerieOficial, busqueda.Motivo);
    }

    private static RemuneracionActualizada Actualizar(
        RemuneracionAActualizar r, DatosDeActualizacion datos, SerieDeIndices serie,
        decimal? indice, string? fuenteDelIndice, OrigenDeLaActualizada origenDelIndice, string? motivoGeneral)
    {
        if (MesInvalido(r.Anio, r.Mes) is { } invalido)
        {
            return SinActualizar(r, invalido);
        }

        // Criterio 6: un mes posterior al del índice es un error de carga, aunque traiga coeficiente o PRPA.
        if ((r.Anio * 12) + r.Mes > (datos.AnioDelIndice * 12) + datos.MesDelIndice)
        {
            return SinActualizar(r, SerieDeIndices.PosteriorAlMesDelIndice(datos.AnioDelIndice, datos.MesDelIndice, r.Anio, r.Mes));
        }

        // Enunciado 6: "usar el del PRPA" gana sobre el coeficiente cargado en el mismo mes.
        if (r.UsarElDelPrpa)
        {
            return r.ActualizadoDelPrpa switch
            {
                null => SinActualizar(r, "Pidió usar el actualizado del PRPA, pero el renglón no lo trae."),
                <= 0m => SinActualizar(r, "El actualizado del PRPA tiene que ser mayor que cero: revise la lectura."),
                { } prpa => new(r.Anio, r.Mes, r.Remuneracion, null, prpa, OrigenDeLaActualizada.Prpa, "PRPA tal cual", null, null),
            };
        }

        decimal coeficiente;
        OrigenDeLaActualizada origen;
        string fuente;
        if (r.CoeficienteDelAbogado is { } delAbogado)
        {
            if (delAbogado <= 0m)
            {
                return SinActualizar(r, "El coeficiente cargado tiene que ser mayor que cero.");
            }

            (coeficiente, origen, fuente) = (delAbogado, OrigenDeLaActualizada.CoeficienteDelAbogado, "coeficiente cargado por el abogado");
        }
        else
        {
            if (indice is not { } deAdquisicion)
            {
                return SinActualizar(r, motivoGeneral!);
            }

            var busqueda = serie.CoeficienteConIndice(deAdquisicion, datos.AnioDelIndice, datos.MesDelIndice, r.Anio, r.Mes);
            if (busqueda.Coeficiente is not { } deLaSerie)
            {
                // Criterio 5: mes anterior a la serie (el motivo ya pide el coeficiente o el actualizado del PRPA).
                return SinActualizar(r, busqueda.Motivo!);
            }

            (coeficiente, origen, fuente) = (deLaSerie, origenDelIndice, fuenteDelIndice!);
        }

        var actualizada = Cortar(r.Remuneracion * coeficiente, datos.Corte);
        return new(r.Anio, r.Mes, r.Remuneracion, coeficiente, actualizada, origen, fuente, actualizada - r.ActualizadoDelPrpa, null);
    }

    /// <summary>Criterio 2. Truncar y redondear a 4 decimales: lo elige el abogado (R009-10). También lo usa R014.</summary>
    internal static decimal Cortar(decimal importe, CorteDeDecimales corte) => corte switch
    {
        CorteDeDecimales.SinCortar => importe,
        CorteDeDecimales.TruncarA4 => Math.Truncate(importe * 10_000m) / 10_000m,
        CorteDeDecimales.RedondearA4 => Math.Round(importe, 4, MidpointRounding.AwayFromZero),
        _ => throw new ArgumentOutOfRangeException(nameof(corte), corte, "Corte de decimales desconocido."),
    };

    private static RemuneracionActualizada SinActualizar(RemuneracionAActualizar r, string motivo) =>
        new(r.Anio, r.Mes, r.Remuneracion, null, null, null, null, null, motivo);

    private static string? MesInvalido(int anio, int mes) =>
        mes is < 1 or > 12 || anio < FechasAdmitidas.Minima.Year || anio > FechasAdmitidas.Maxima.Year
            ? $"{mes}/{anio} no es un mes válido (años de {FechasAdmitidas.Minima.Year} a {FechasAdmitidas.Maxima.Year})."
            : null;
}
