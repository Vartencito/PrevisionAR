using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Lo que el abogado eligió para las diferencias (R015). Nada viene marcado: son criterios judiciales.</summary>
public sealed class DatosDeLasDiferenciasEnEdicion
{
    public CriterioDelHaberMaximo? Criterio { get; set; }

    /// <summary>Si el primer mes se paga proporcional desde la fecha de solicitud.</summary>
    public bool? Proporcional { get; set; }

    /// <summary>Porcentaje de obra social sobre la diferencia, como lo escribe el abogado (6 = 6 %). Vacío: no se descuenta.</summary>
    public decimal? PorcentajeDeObraSocial { get; set; }

    /// <summary>Tasa de interés elegida para los intereses (R016), por su nombre. Vacía: no se eligió.</summary>
    public string? TasaDeInteres { get; set; }

    /// <summary>Fecha de cierre de la liquidación de intereses (R016).</summary>
    public DateOnly? FechaDeCierre { get; set; }

    /// <summary>
    /// Lectura del PRPA con la que ya se calculó solo (ADR 0025). Vive acá, y no en el bloque, porque el bloque se rearma
    /// con cada reajuste: así un recálculo del abogado no vuelve a disparar el cálculo automático.
    /// </summary>
    public int? LecturaCalculada { get; set; }

    public DatosDeLasDiferenciasEnEdicion Copia() => (DatosDeLasDiferenciasEnEdicion)MemberwiseClone();
}

/// <summary>Haber reclamado (R007, R012 y R013 con el promedio reajustado) y diferencias mes a mes (R015).</summary>
/// <param name="PcReclamada">PC del primer mes con el promedio reajustado (R007).</param>
/// <param name="PapReclamada">PAP del primer mes con el promedio reajustado (R007).</param>
/// <param name="Aviso">Si el cuadro quedó más corto que el de arriba, por qué.</param>
public sealed record DiferenciasCalculadas(
    DatosDeLasDiferenciasEnEdicion Datos, DateOnly Solicitud, decimal PromedioReclamado, decimal PcReclamada, decimal PapReclamada,
    ResultadoDeDiferencias Diferencias, string? Aviso);

/// <summary>
/// Arma el haber reclamado y lo compara con el percibido del cuadro "Haber al pago y movilidad". Puro: recibe todo;
/// el motor calcula. Devuelve el resultado o un error para el abogado, nunca las dos cosas.
/// </summary>
public static class DiferenciasDelReajuste
{
    public static (DiferenciasCalculadas? Resultado, string? Error) Calcular(
        DatosDeLasDiferenciasEnEdicion d, DetalleDelBeneficio? detalle, decimal? promedioReajustado, HaberAlPagoCalculado? percibido,
        TablaDeValoresMensuales? tabla)
    {
        ArgumentNullException.ThrowIfNull(d);
        if ((FaltaDeArriba(detalle, promedioReajustado, percibido, tabla) ?? FaltaElegir(d)) is { } falta)
        {
            return (null, falta);
        }

        var control = ControlDelDetalle.Controlar(detalle! with
        {
            PromedioDependencia = promedioReajustado,
            PcLiquidada = null,
            PapLiquidada = null,
        });
        if (control.FueraDeAlcance || control.Pc is null || control.Pap is null)
        {
            return (null, control.MotivoFueraDeAlcance ?? "No se pudo recalcular la PC y la PAP con el promedio reajustado.");
        }

        var cuadro = percibido!.Movilidad!;
        var primero = cuadro.Meses[0];
        var ultimo = cuadro.Meses[^1];
        try
        {
            var datosDeMovilidad = new DatosDeMovilidad(control.Pc.Calculada, control.Pap.Calculada, primero.Valores.Anio, primero.Valores.Mes,
                ultimo.Valores.Anio, ultimo.Valores.Mes, percibido.Datos.ZonaAustral!.Value);
            var conTope = MovilidadDelHaber.Calcular(datosDeMovilidad, tabla!);
            var sinTope = MovilidadDelHaber.Calcular(datosDeMovilidad with { AplicarHaberMaximo = false }, tabla!);
            var cantidad = Math.Min(cuadro.Meses.Count, Math.Min(conTope.Meses.Count, sinTope.Meses.Count));
            if (cantidad == 0)
            {
                return (null, conTope.Motivo ?? "No hay meses para comparar.");
            }

            // Los tres cuadros arrancan en el mismo mes y avanzan de a uno; si alguna vez no coinciden, no se compara.
            for (var i = 0; i < cantidad; i++)
            {
                var (p, c, s) = (cuadro.Meses[i].Valores, conTope.Meses[i].Valores, sinTope.Meses[i].Valores);
                if ((p.Anio, p.Mes) != (c.Anio, c.Mes) || (p.Anio, p.Mes) != (s.Anio, s.Mes))
                {
                    return (null, $"Los cuadros del haber percibido y del reclamado no coinciden en {p.MesYAnio}: no se pueden comparar.");
                }
            }

            var meses = Enumerable.Range(0, cantidad)
                .Select(i => new MesAComparar(cuadro.Meses[i].Valores.Anio, cuadro.Meses[i].Valores.Mes, cuadro.Meses[i].Haber.HaberAntesDeObraSocial,
                    sinTope.Meses[i].Haber.HaberAntesDeObraSocial, conTope.Meses[i].Haber.HaberAntesDeObraSocial))
                .ToList();
            var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(meses, d.Criterio!.Value)
            {
                SolicitudParaElProporcional = d.Proporcional == true ? detalle.FechaDeSolicitud : null,
                PorcentajeDeObraSocial = d.PorcentajeDeObraSocial / 100m,
            });
            var aviso = cantidad < cuadro.Meses.Count
                ? conTope.Motivo ?? sinTope.Motivo ?? "el programa no tiene valores oficiales para los meses siguientes."
                : null;
            return (new DiferenciasCalculadas(d.Copia(), detalle.FechaDeSolicitud, promedioReajustado!.Value, control.Pc.Calculada, control.Pap.Calculada, diferencias, aviso), null);
        }
        catch (DatosDelHaberMensualInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (DatosDeDiferenciasInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (OverflowException)
        {
            return (null, "Algún importe es demasiado grande: revise los valores cargados.");
        }
    }

    /// <summary>Lo que falta calcular en las secciones de arriba, o null. La pantalla lo muestra antes de que se pida el cálculo.</summary>
    public static string? FaltaDeArriba(DetalleDelBeneficio? detalle, decimal? promedio, HaberAlPagoCalculado? percibido, TablaDeValoresMensuales? tabla) =>
        promedio is null ? "Primero calcule el promedio reajustado (arriba, en esta misma sección)."
        : detalle is null ? "Primero haga el control del detalle del beneficio (botón \"Controlar\" de arriba): de ahí salen los años de servicio."
        : percibido?.Movilidad is not { Meses.Count: > 0 } ? "Primero calcule el haber al pago con el cuadro mes a mes (sección \"Haber al pago y movilidad\"): es el haber percibido."
        : tabla is null ? "El programa no pudo cargar sus valores oficiales: no se puede calcular la movilidad del haber reclamado."
        : null;

    private static string? FaltaElegir(DatosDeLasDiferenciasEnEdicion d) =>
        d.Criterio is null ? "Elija qué hacer con el haber máximo en el haber reclamado."
        : d.Proporcional is null ? "Indique si el primer mes se paga proporcional desde la fecha de solicitud."
        : null;
}
