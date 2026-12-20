using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Un tramo tal como lo está cargando el abogado (todavía puede estar incompleto).</summary>
public sealed class TramoDeLaCadenaEnEdicion
{
    public string? Serie { get; set; }

    /// <summary>Último mes del tramo; se usa solo el año y el mes. En el último tramo no se pide: es el de adquisición.</summary>
    public DateOnly? UltimoMes { get; set; }
}

/// <summary>Lo que el abogado eligió para el reajuste. Sin valores por defecto en el corte ni en las series (ficha R014).</summary>
public sealed class DatosDelReajusteEnEdicion
{
    public List<TramoDeLaCadenaEnEdicion> Tramos { get; } = [new()];

    public DateOnly? MesDeAdquisicion { get; set; }

    public CorteDeDecimales? Corte { get; set; }

    /// <summary>Null hasta que el abogado lo decida: no hay valor por defecto.</summary>
    public bool? AplicarTope { get; set; }

    /// <summary>
    /// Si en los meses simultáneos con autónomo se rehace el recorte de R022 con la reajustada (ficha R014, enunciado 8).
    /// Viene marcado: lo decidió el responsable el 20/12/2026, porque es lo que dice la norma, aunque puede bajar el
    /// promedio de autónomos del cliente. Solo importa con tope y con períodos de autónomo cargados.
    /// </summary>
    public bool RehacerElRecorteDeAutonomos { get; set; } = true;
}

/// <summary>
/// Resultado para la pantalla: el reajuste mes a mes y el promedio reajustado, o los errores que lo impidieron.
/// </summary>
/// <param name="Promedio">Promedio con las reajustadas (R009); null si algún mes no tiene coeficiente.</param>
/// <param name="PromedioAnses">El de ANSES para comparar: el calculado en la sección del promedio (R009), si hay.</param>
public sealed record ReajusteCalculado(
    ResultadoDeReajuste? Reajuste, ResultadoDelPromedio? Promedio, decimal? PromedioAnses, IReadOnlyList<string> Errores)
{
    public decimal? Diferencia => Promedio?.Promedio is { } p && PromedioAnses is { } a ? p - a : null;

    /// <summary>Diferencia sobre el promedio de ANSES, en por ciento, con dos decimales.</summary>
    public decimal? DiferenciaPorcentual => Diferencia is { } d && PromedioAnses is { } a && a != 0m ? Math.Round(d / a * 100m, 2, MidpointRounding.AwayFromZero) : null;

    /// <summary>Promedio de autónomos de la sección del promedio (R022), para comparar con el reajustado; null si no hay.</summary>
    public decimal? PromedioDeAutonomosAnses { get; init; }

    /// <summary>
    /// Promedio de autónomos reajustado menos el de la sección del promedio. Con tope, el recorte de los meses simultáneos
    /// usa la reajustada y R puede bajar (ficha R014, enunciado 8).
    /// </summary>
    public decimal? DiferenciaDeAutonomos => Promedio?.Autonomos?.Promedio is { } r && PromedioDeAutonomosAnses is { } a ? r - a : null;

    /// <summary>Si había períodos de autónomo y el abogado eligió no rehacer el recorte (ficha R014, criterio 11).</summary>
    public bool RecorteNoRehecho { get; init; }

    public IReadOnlyList<RemuneracionReajustada> SinCoeficiente => Reajuste?.Meses.Where(m => m.Motivo is not null).ToList() ?? [];

    public static ReajusteCalculado ConErrores(params string[] errores) => new(null, null, null, errores);
}

/// <summary>
/// Pasa lo cargado en pantalla al motor (R014 y después R009) y devuelve lo que la pantalla muestra. No decide nada:
/// la cadena, el corte y el tope los eligió el abogado.
/// </summary>
public static class ReajusteDelPromedio
{
    public const string FaltanLasRemuneraciones =
        "Para empezar, lea o pegue las 120 remuneraciones del PRPA y calcule el promedio en la sección de arriba (ficha R009): el reajuste usa esas mismas remuneraciones.";

    public const string AvisoSiempre = "Versión de prueba. Qué índice usar en cada período es criterio del abogado; el programa no lo elige.";
    public const string AvisoIsbicProvisorio = "El ISBIC de 09/2015 a 09/2016 es provisorio según la publicación oficial: puede cambiar.";
    public const string AvisoMovilidad2020 =
        "La movilidad de 03/2020 no tiene porcentaje: el Decreto 163/2020 dio 2,3 % más una suma fija de $ 1.500. Por eso, hoy la serie de movilidad solo se puede usar hasta 02/2020: los meses que la necesitan después quedan sin coeficiente. Está consultado con el previsionalista (pregunta REA-14).";
    public const string AvisoMovilidad2024 = "Los porcentajes de movilidad de 04 a 06/2024 (DNU 274/2024) están en consulta (pregunta REA-15).";
    public const string AvisoEmpalme =
        "Cómo se empalman los tramos (el siguiente arranca en el último mes del anterior) está por confirmar con el previsionalista (pregunta REA-13).";

    /// <param name="autonomos">Períodos de autónomo del PRPA usados en la sección del promedio (R022); vacío si no hay.</param>
    /// <param name="promedioDeAutonomosAnses">Promedio de autónomos de esa sección, para comparar.</param>
    public static ReajusteCalculado Calcular(
        DatosDelReajusteEnEdicion datos, IReadOnlyList<RemuneracionMensual> meses, decimal? tope, decimal? promedioAnses,
        SeriesParaReajusteCargadas series, IReadOnlyList<PeriodoDeAportesAutonomos>? autonomos = null, decimal? promedioDeAutonomosAnses = null)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(meses);
        ArgumentNullException.ThrowIfNull(series);

        var errores = new List<string>();
        if (meses.Count == 0)
            errores.Add(FaltanLasRemuneraciones);
        if (datos.MesDeAdquisicion is null)
            errores.Add("Elija el mes de adquisición.");
        if (datos.Corte is null)
            errores.Add("Elija cómo cortar los decimales: cambia los centavos de cada actualizada.");
        if (datos.AplicarTope is null)
            errores.Add("Indique si se aplica el tope a las actualizadas.");
        else if (datos.AplicarTope.Value && tope is null)
            errores.Add("Eligió aplicar el tope, pero no hay tope cargado en la sección del promedio.");

        var tramos = new List<TramoDeLaCadena>();
        for (var i = 0; i < datos.Tramos.Count; i++)
        {
            var tramo = datos.Tramos[i];
            var serie = tramo.Serie is null ? null : series.Buscar(tramo.Serie);
            var fin = i == datos.Tramos.Count - 1 ? datos.MesDeAdquisicion : tramo.UltimoMes;
            if (serie is null)
                errores.Add($"Elija la serie del tramo {i + 1}.");
            if (fin is null && i < datos.Tramos.Count - 1)
                errores.Add($"Falta el último mes del tramo {i + 1}.");
            if (serie is not null && fin is { } f)
                tramos.Add(new TramoDeLaCadena(serie.Serie, f.Year, f.Month));
        }

        if (errores.Count > 0)
            return ReajusteCalculado.ConErrores([.. errores]);

        ResultadoDeReajuste reajuste;
        try
        {
            reajuste = ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(
                datos.MesDeAdquisicion!.Value.Year, datos.MesDeAdquisicion.Value.Month, datos.Corte!.Value, tramos,
                meses.Select(m => new RemuneracionAReajustar(m.Anio, m.Mes, m.Remuneracion)).ToList()));
        }
        catch (ArgumentException error)
        {
            return ReajusteCalculado.ConErrores(Mensaje(error));
        }

        // El motor rehace el recorte de los meses simultáneos con la reajustada y el tope elegido (R014, enunciado 8), salvo
        // que el abogado lo haya desmarcado: entonces no recibe los períodos y cada mes solo lleva el tope.
        var hayAutonomos = autonomos is { Count: > 0 };
        var rehacer = hayAutonomos && datos.RehacerElRecorteDeAutonomos;
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(reajuste, datos.AplicarTope == true ? tope : null, rehacer ? autonomos! : []);
        return new ReajusteCalculado(reajuste, promedio, promedioAnses, promedio?.Problemas ?? [])
        {
            PromedioDeAutonomosAnses = promedioDeAutonomosAnses,
            RecorteNoRehecho = hayAutonomos && !rehacer,
        };
    }

    /// <summary>
    /// Avisos del resultado que correspondan a la cadena (diseño, sección 3): un tramo "cubre" desde el final del anterior
    /// (o la primera remuneración) hasta su propio final.
    /// </summary>
    public static IReadOnlyList<string> Avisos(DatosDelReajusteEnEdicion datos, IReadOnlyList<RemuneracionMensual> meses)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(meses);
        var avisos = new List<string> { AvisoSiempre };
        if (meses.Count == 0 || datos.MesDeAdquisicion is not { } adquisicion)
            return avisos;

        var desde = meses.Min(m => Numero(m.Anio, m.Mes));
        var cubre = new List<(string? Serie, int Desde, int Hasta)>();
        for (var i = 0; i < datos.Tramos.Count; i++)
        {
            var fin = i == datos.Tramos.Count - 1 ? adquisicion : datos.Tramos[i].UltimoMes;
            if (fin is not { } f)
                return avisos;
            cubre.Add((datos.Tramos[i].Serie, desde, Numero(f.Year, f.Month)));
            desde = Numero(f.Year, f.Month);
        }

        bool Cubre(Func<string?, bool> serie, int inicio, int final) => cubre.Any(t => serie(t.Serie) && t.Desde <= final && t.Hasta >= inicio);
        if (Cubre(s => s is CargaDeSeriesParaReajuste.IsbicCalificado or CargaDeSeriesParaReajuste.IsbicNoCalificado, Numero(2015, 9), Numero(2016, 9)))
            avisos.Add(AvisoIsbicProvisorio);
        // Desde el hueco de 03/2020 la movilidad no tiene índice: avisa todo tramo de movilidad que llegue hasta ahí o después.
        if (Cubre(s => s == CargaDeSeriesParaReajuste.Movilidad, Numero(2020, 3), int.MaxValue))
            avisos.Add(AvisoMovilidad2020);
        if (Cubre(s => s == CargaDeSeriesParaReajuste.Movilidad, Numero(2024, 4), Numero(2024, 6)))
            avisos.Add(AvisoMovilidad2024);
        if (datos.Tramos.Count > 1)
            avisos.Add(AvisoEmpalme);
        return avisos;
    }

    private static int Numero(int anio, int mes) => anio * 12 + mes - 1;

    // El motor agrega " (Parameter 'datos')" al mensaje: al abogado no le sirve.
    private static string Mensaje(ArgumentException error) =>
        error.ParamName is { } nombre ? error.Message.Replace($" (Parameter '{nombre}')", string.Empty, StringComparison.Ordinal) : error.Message;
}
