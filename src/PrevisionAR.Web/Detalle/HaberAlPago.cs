using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que el abogado cargó en "Haber al pago y movilidad". Todo editable; nada se supone.</summary>
public sealed class DatosDelHaberEnEdicion
{
    public DateOnly? PrimerMes { get; set; }
    public decimal? Pbu { get; set; }
    public decimal? Pc { get; set; }
    public decimal? Pap { get; set; }
    public decimal? HaberMinimo { get; set; }
    public decimal? HaberMaximo { get; set; }

    /// <summary>Sin valor al empezar: cambia el haber en un 40 % y no se supone (regla 1 de CLAUDE.md).</summary>
    public bool? ZonaAustral { get; set; }

    /// <summary>Último mes del cuadro de movilidad.</summary>
    public DateOnly? HastaElMes { get; set; }

    /// <summary>Copia fija para el informe: lo impreso no cambia si después se edita el formulario.</summary>
    public DatosDelHaberEnEdicion Copia() => (DatosDelHaberEnEdicion)MemberwiseClone();
}

/// <summary>Resultado de la pantalla: el haber del primer mes (R012) y el cuadro mes a mes (R013).</summary>
/// <param name="AvisoDeValoresDistintos">Si la PBU, el mínimo o el máximo cargados no son los oficiales del primer mes.</param>
/// <param name="AvisoDelCuadro">Si se pidió el cuadro y no se pudo armar (sin tabla de valores).</param>
public sealed record HaberAlPagoCalculado(
    DatosDelHaberEnEdicion Datos, ResultadoDelHaberMensual PrimerMes, ResultadoDeMovilidad? Movilidad, string? AvisoDeValoresDistintos, string? AvisoDelCuadro);

/// <summary>
/// Arma el haber al pago (R012) y la movilidad (R013) desde lo cargado en pantalla. Puro: recibe la tabla; el motor
/// calcula. Devuelve el resultado o un error para el abogado, nunca las dos cosas.
/// </summary>
public static class HaberAlPago
{
    public static (HaberAlPagoCalculado? Resultado, string? Error) Calcular(DatosDelHaberEnEdicion d, TablaDeValoresMensuales? tabla)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (Falta(d) is { } falta)
        {
            return (null, falta);
        }

        if (FueraDeRango(d.PrimerMes!.Value) || (d.HastaElMes is { } h && FueraDeRango(h)))
        {
            return (null, $"Los meses tienen que estar {FechasAdmitidas.Rango}.");
        }

        if (d.HastaElMes is { } hasta && (hasta.Year * 12) + hasta.Month < (d.PrimerMes.Value.Year * 12) + d.PrimerMes.Value.Month)
        {
            return (null, "El último mes del cuadro no puede ser anterior al primer mes.");
        }

        try
        {
            var primerMes = HaberMensual.Calcular(new DatosDelHaberMensual(
                d.Pbu!.Value, d.Pc!.Value, d.Pap!.Value, d.HaberMinimo!.Value, d.HaberMaximo!.Value, d.ZonaAustral!.Value));
            var movilidad = d.HastaElMes is { } ultimo && tabla is not null
                ? MovilidadDelHaber.Calcular(new DatosDeMovilidad(
                    d.Pc.Value, d.Pap.Value, d.PrimerMes!.Value.Year, d.PrimerMes.Value.Month, ultimo.Year, ultimo.Month, d.ZonaAustral.Value), tabla)
                : null;
            var avisoDelCuadro = d.HastaElMes is not null && tabla is null
                ? "El programa no pudo cargar sus valores oficiales: el cuadro mes a mes no se calculó."
                : null;
            return (new HaberAlPagoCalculado(d.Copia(), primerMes, movilidad, AvisoDeValoresDistintos(d, tabla), avisoDelCuadro), null);
        }
        catch (DatosDelHaberMensualInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (OverflowException)
        {
            // Un importe tipeado con decenas de cifras no puede cortar la sesión del abogado.
            return (null, "Algún importe es demasiado grande: revise los valores cargados.");
        }
    }

    /// <summary>Marca del cuadro: "(tope)" si se descontó por el haber máximo, "(mínimo)" si se completó al mínimo.</summary>
    public static string Marca(ResultadoDelHaberMensual haber) =>
        haber.DescuentoTopeMaximo > 0m ? " (tope)" : haber.ComplementoAlMinimo > 0m ? " (mínimo)" : "";

    private static string? Falta(DatosDelHaberEnEdicion d) =>
        d.PrimerMes is null ? "Falta el primer mes."
        : d.Pbu is null ? "Falta la PBU del primer mes."
        : d.Pc is null ? "Falta la PC del primer mes."
        : d.Pap is null ? "Falta la PAP del primer mes."
        : d.HaberMinimo is null ? "Falta el haber mínimo del primer mes."
        : d.HaberMaximo is null ? "Falta el haber máximo del primer mes."
        : d.ZonaAustral is null ? "Indique si la persona reside en la zona austral: cambia el haber en un 40 %."
        : null;

    private static bool FueraDeRango(DateOnly mes) => mes < FechasAdmitidas.Minima || mes > FechasAdmitidas.Maxima;

    // El valor cargado es del abogado y se usa; pero si no es el oficial del primer mes (por ejemplo, usó el de otro mes
    // y después cambió la fecha) se dice. Además, R013 usa siempre los oficiales, así que el cuadro no coincidiría.
    private static string? AvisoDeValoresDistintos(DatosDelHaberEnEdicion d, TablaDeValoresMensuales? tabla)
    {
        if (tabla?.Buscar(d.PrimerMes!.Value).Valores is not { } v)
        {
            return null;
        }

        var distintos = new List<string>();
        if (d.Pbu != v.Pbu) distintos.Add("la PBU");
        if (d.HaberMinimo != v.HaberMinimo) distintos.Add("el haber mínimo");
        if (d.HaberMaximo != v.HaberMaximo) distintos.Add("el haber máximo");
        return distintos.Count == 0 ? null
            : $"Usted cargó para {string.Join(", ", distintos)} un valor distinto del oficial de {v.MesYAnio} ({v.Norma}). Se usa el suyo para el primer mes; el cuadro mes a mes usa siempre los oficiales, así que su primer renglón no va a coincidir.";
    }
}
