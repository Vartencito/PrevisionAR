using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Intereses del retroactivo (R016) sobre las líneas del retroactivo ya armadas (R015, R017 y R019), con la tasa y la fecha de
/// cierre que elige el abogado. Puro: el motor calcula. Devuelve el resultado o un error, nunca las dos cosas.
/// </summary>
public static class InteresesDelReajuste
{
    public static (ResultadoDeIntereses? Resultado, string? Error) Calcular(
        DiferenciasCalculadas? diferencias, string? tasaElegida, DateOnly? fechaDeCierre, TasasDeInteresCargadas tasas)
    {
        ArgumentNullException.ThrowIfNull(tasas);
        if (diferencias is null)
            return (null, "Primero calcule las diferencias: los intereses se calculan sobre el neto de cada mes.");
        if (tasas.Buscar(tasaElegida) is not { } tasa)
            return (null, "Elija la tasa de interés.");
        if (fechaDeCierre is not { } cierre)
            return (null, "Escriba la fecha de cierre de la liquidación o use la sugerida.");
        try
        {
            // Las líneas ya armadas: diferencias, aguinaldo y pagos a cuenta (ADR 0026).
            return (InteresesDelRetroactivo.Calcular(new DatosDeIntereses(diferencias.Retroactivo.Lineas, cierre, tasa.Serie)), null);
        }
        catch (DatosDeInteresesInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (OverflowException)
        {
            return (null, "Algún importe es demasiado grande: revise los valores cargados.");
        }
    }
}
