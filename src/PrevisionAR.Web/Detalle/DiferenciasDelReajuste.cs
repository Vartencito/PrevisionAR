using System.Globalization;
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

    // Aguinaldo (R017), prescripción (R018) y pagos a cuenta (R019): opcionales y apagados, no entran en FaltaElegir (ADR 0026).

    /// <summary>Si se calcula el aguinaldo del percibido, del reclamado y de la diferencia (R017).</summary>
    public bool CalcularAguinaldo { get; set; }

    public BaseDelAguinaldo BaseDelAguinaldo { get; set; } = BaseDelAguinaldo.HaberDelMesDePago;

    public ProporcionalDelAguinaldo ProporcionalDelAguinaldo { get; set; } = ProporcionalDelAguinaldo.MesesDe30Dias;

    /// <summary>Si se aplica la prescripción de dos años antes del reclamo (R018).</summary>
    public bool AplicarPrescripcion { get; set; }

    /// <summary>Fecha del reclamo administrativo ante ANSES (R018).</summary>
    public DateOnly? FechaDelReclamo { get; set; }

    public MesDeCorteDeLaPrescripcion MesDeCorte { get; set; } = MesDeCorteDeLaPrescripcion.Completo;

    /// <summary>Pagos a cuenta que cargó el abogado (R019). Una fila vacía no cuenta.</summary>
    public List<PagoEnEdicion> Pagos { get; set; } = [];

    public ImputacionDelPago Imputacion { get; set; } = ImputacionDelPago.ConInteresesDesdeElMesDelPago;

    /// <summary>Copia con la lista de pagos copiada fila por fila: el MemberwiseClone solo la compartiría.</summary>
    public DatosDeLasDiferenciasEnEdicion Copia()
    {
        var copia = (DatosDeLasDiferenciasEnEdicion)MemberwiseClone();
        copia.Pagos = [.. Pagos.Select(p => p.Copia())];
        return copia;
    }
}

/// <summary>Un pago a cuenta como lo escribe el abogado (R019).</summary>
public sealed class PagoEnEdicion
{
    private static readonly string[] FormatosDelMes = ["MM/yyyy", "M/yyyy", "yyyy-MM", "yyyy-MM-dd"];

    /// <summary>Mes del pago como lo escribe el abogado: "MM/AAAA" (también acepta "AAAA-MM").</summary>
    public string MesTexto { get; set; } = "";

    /// <summary>Mes del pago (día 1), o null si el texto no es un mes válido.</summary>
    public DateOnly? Mes
    {
        get => DateOnly.TryParseExact(MesTexto.Trim(), FormatosDelMes, CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes)
            ? new DateOnly(mes.Year, mes.Month, 1)
            : null;
        set => MesTexto = value?.ToString("MM/yyyy", CultureInfo.InvariantCulture) ?? "";
    }

    public decimal? Importe { get; set; }

    public string Concepto { get; set; } = "";

    public bool EstaVacio => string.IsNullOrWhiteSpace(MesTexto) && Importe is null && string.IsNullOrWhiteSpace(Concepto);

    public PagoEnEdicion Copia() => (PagoEnEdicion)MemberwiseClone();
}

/// <summary>Haber reclamado (R007, R012 y R013 con el promedio reajustado) y diferencias mes a mes (R015).</summary>
/// <param name="PcReclamada">PC del primer mes con el promedio reajustado (R007).</param>
/// <param name="PapReclamada">PAP del primer mes con el promedio reajustado (R007).</param>
/// <param name="Aviso">Si el cuadro quedó más corto que el de arriba, por qué.</param>
/// <param name="Retroactivo">Diferencias, aguinaldo y pagos a cuenta en una lista: lo que reciben los intereses (ADR 0026).</param>
public sealed record DiferenciasCalculadas(
    DatosDeLasDiferenciasEnEdicion Datos, DateOnly Solicitud, decimal PromedioReclamado, decimal PcReclamada, decimal PapReclamada,
    ResultadoDeDiferencias Diferencias, string? Aviso, ResultadoDelRetroactivo Retroactivo)
{
    /// <summary>Promedio de autónomos reajustado con el que se calcularon la PC y la PAP (R014, enunciado 9), o null.</summary>
    public decimal? PromedioDeAutonomosReclamado { get; init; }

    /// <summary>Aviso si el caso es mixto pero no se rehízo el recorte de los meses simultáneos (R014, criterio 10), o null.</summary>
    public string? AvisoDeAutonomos { get; init; }

    /// <summary>Prescripción aplicada (R018), o null.</summary>
    public ResultadoDePrescripcion? Prescripcion { get; init; }

    /// <summary>Aguinaldo calculado (R017), o null.</summary>
    public ResultadoDelAguinaldo? Aguinaldo { get; init; }

    /// <summary>Pagos a cuenta cargados (R019), o null si no hay ninguno.</summary>
    public ResultadoDePagosACuenta? Pagos { get; init; }
}

/// <summary>
/// Arma el haber reclamado y lo compara con el percibido del cuadro "Haber al pago y movilidad". Puro: recibe todo;
/// el motor calcula. Devuelve el resultado o un error para el abogado, nunca las dos cosas.
/// </summary>
public static class DiferenciasDelReajuste
{
    public const string AvisoSinPeriodosDeAutonomo =
        "El detalle tiene meses de autónomo, pero en la sección del promedio no se cargaron los aportes autónomos del PRPA: la PC y la PAP " +
        "reclamadas usan el promedio de autónomos de ANSES, sin rehacer el recorte de los meses simultáneos con la remuneración reajustada (ficha R014). " +
        "Para rehacerlo, cárguelos y vuelva a calcular el promedio y el reajuste.";

    public const string AvisoRecorteNoRehecho =
        "Eligió no rehacer el recorte de los meses simultáneos con autónomo: la PC y la PAP reclamadas usan el promedio de autónomos " +
        "de la sección del promedio, y las remuneraciones reajustadas solo llevan el tope (ficha R014, criterio 11).";

    /// <param name="autonomosReajustados">
    /// Lado de autónomos del promedio reajustado (R014, enunciado 9), o null si no se cargaron períodos de autónomo: entonces
    /// la PC y la PAP usan el promedio de autónomos del detalle.
    /// </param>
    /// <param name="recorteNoRehecho">Si el abogado eligió no rehacer el recorte en el reajuste (R014, criterio 11).</param>
    public static (DiferenciasCalculadas? Resultado, string? Error) Calcular(
        DatosDeLasDiferenciasEnEdicion d, DetalleDelBeneficio? detalle, decimal? promedioReajustado, HaberAlPagoCalculado? percibido,
        TablaDeValoresMensuales? tabla, ResultadoDeAutonomos? autonomosReajustados = null, bool recorteNoRehecho = false)
    {
        ArgumentNullException.ThrowIfNull(d);
        if ((FaltaDeArriba(detalle, promedioReajustado, percibido, tabla) ?? FaltaElegir(d)) is { } falta)
        {
            return (null, falta);
        }

        var reclamado = detalle! with
        {
            PromedioDependencia = promedioReajustado,
            PcLiquidada = null,
            PapLiquidada = null,
        };
        if (autonomosReajustados is { } a)
        {
            // Como los imprime el PRPA: la sumatoria truncada a centavos y el promedio truncado (R007, criterio 13).
            reclamado = reclamado with { PromedioAutonomos = a.Promedio, SumatoriaAutonomos = Math.Round(a.Suma, 2, MidpointRounding.ToZero) };
        }

        var control = ControlDelDetalle.Controlar(reclamado);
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
            // Orden del ADR 0026: R018 → R015 (con la prescripción) → R017 → R019 → armado del retroactivo.
            var prescripcion = d.AplicarPrescripcion
                ? PrescripcionDelRetroactivo.Calcular(new DatosDePrescripcion(d.FechaDelReclamo!.Value, d.MesDeCorte))
                : null;
            var obraSocial = d.PorcentajeDeObraSocial / 100m;
            var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(meses, d.Criterio!.Value)
            {
                SolicitudParaElProporcional = d.Proporcional == true ? detalle.FechaDeSolicitud : null,
                PorcentajeDeObraSocial = obraSocial,
                Prescripcion = prescripcion,
            });
            var aguinaldo = d.CalcularAguinaldo
                ? AguinaldoDelRetroactivo.Calcular(new DatosDelAguinaldo(
                    [.. diferencias.Meses.Select(m => new MesDelAguinaldo(m.Anio, m.Mes, m.Percibido, m.Reclamado))], detalle.FechaDeSolicitud,
                    d.BaseDelAguinaldo, d.ProporcionalDelAguinaldo, obraSocial) { Prescripcion = prescripcion })
                : null;
            var cargados = d.Pagos.Where(p => !p.EstaVacio).ToList();
            var pagos = cargados.Count > 0
                ? PagosACuenta.Calcular(new DatosDePagosACuenta(
                    [.. cargados.Select(p => new PagoACuenta(p.Mes!.Value.Year, p.Mes.Value.Month, p.Importe!.Value, p.Concepto.Trim()))], d.Imputacion))
                : null;
            var retroactivo = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(diferencias, aguinaldo, pagos));
            var aviso = cantidad < cuadro.Meses.Count
                ? conTope.Motivo ?? sinTope.Motivo ?? "el programa no tiene valores oficiales para los meses siguientes."
                : null;
            return (new DiferenciasCalculadas(d.Copia(), detalle.FechaDeSolicitud, promedioReajustado!.Value, control.Pc.Calculada, control.Pap.Calculada,
                diferencias, aviso, retroactivo)
            {
                PromedioDeAutonomosReclamado = autonomosReajustados?.Promedio,
                AvisoDeAutonomos = autonomosReajustados is not null ? null
                    : recorteNoRehecho ? AvisoRecorteNoRehecho
                    : TieneAutonomos(detalle) ? AvisoSinPeriodosDeAutonomo
                    : null,
                Prescripcion = prescripcion,
                Aguinaldo = aguinaldo,
                Pagos = pagos,
            }, null);
        }
        catch (DatosDePrescripcionInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (DatosDelAguinaldoInvalidosException e)
        {
            return (null, e.Message);
        }
        catch (DatosDePagosACuentaInvalidosException e)
        {
            return (null, e.Message);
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
    private static bool TieneAutonomos(DetalleDelBeneficio d) =>
        d.HastaJunio1994.Autonomos.TotalMeses + d.HastaJunio1994.Simultaneos.TotalMeses
        + d.DesdeJulio1994.Autonomos.TotalMeses + d.DesdeJulio1994.Simultaneos.TotalMeses > 0;

    public static string? FaltaDeArriba(DetalleDelBeneficio? detalle, decimal? promedio, HaberAlPagoCalculado? percibido, TablaDeValoresMensuales? tabla) =>
        promedio is null ? "Primero calcule el promedio reajustado (arriba, en esta misma sección)."
        : detalle is null ? "Primero haga el control del detalle del beneficio (botón \"Controlar\" de arriba): de ahí salen los años de servicio."
        : percibido?.Movilidad is not { Meses.Count: > 0 } ? "Primero calcule el haber al pago con el cuadro mes a mes (sección \"Haber al pago y movilidad\"): es el haber percibido."
        : tabla is null ? "El programa no pudo cargar sus valores oficiales: no se puede calcular la movilidad del haber reclamado."
        : null;

    private static string? FaltaElegir(DatosDeLasDiferenciasEnEdicion d) =>
        d.Criterio is null ? "Elija qué hacer con el haber máximo en el haber reclamado."
        : d.Proporcional is null ? "Indique si el primer mes se paga proporcional desde la fecha de solicitud."
        : d.AplicarPrescripcion && d.FechaDelReclamo is null ? "Escriba la fecha del reclamo administrativo para aplicar la prescripción."
        : d.Pagos.Where(p => !p.EstaVacio).Any(p => p.Mes is null || p.Importe is null)
            ? "Complete el mes y el importe de cada pago a cuenta (o quite la fila)."
        : null;
}
