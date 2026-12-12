using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Haber reclamado y diferencias (R015 con R007, R012 y R013) con CD-001 (anonimizado) y la tabla del programa.</summary>
public class DiferenciasDelReajusteTests
{
    private static readonly PrevisionAR.Motor.ValoresOficiales.TablaDeValoresMensuales Tabla = CargaDeValoresOficiales.DelPrograma().Tabla!;

    /// <summary>Promedio reajustado sin tope del informe "Haber Reajustado" de CD-001.</summary>
    private const decimal PromedioDelInforme = 3_563_822.15m;

    private static readonly DetalleDelBeneficio Detalle = new(
        new DateOnly(2026, 1, 5),
        HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(15, 4) },
        DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(31, 5) },
        PromedioDependencia: 3_712_996.77m,
        PromedioAutonomos: null)
    {
        PcLiquidada = 835_424.27m,
        PapLiquidada = 1_726_543.49m,
    };

    private static HaberAlPagoCalculado Percibido()
    {
        var (r, error) = HaberAlPago.Calcular(new DatosDelHaberEnEdicion
        {
            PrimerMes = new DateOnly(2026, 1, 1),
            Pbu = 159_788.50m,
            Pc = 835_424.27m,
            Pap = 1_726_543.49m,
            HaberMinimo = Tabla.Buscar(2026, 1).Valores!.HaberMinimo,
            HaberMaximo = Tabla.Buscar(2026, 1).Valores!.HaberMaximo,
            ZonaAustral = true,
            HastaElMes = new DateOnly(2026, 11, 1),
        }, Tabla);
        Assert.Null(error);
        return r!;
    }

    private static DatosDeLasDiferenciasEnEdicion Elegido(CriterioDelHaberMaximo? criterio, bool? proporcional = true, decimal? obraSocial = 6m) =>
        new() { Criterio = criterio, Proporcional = proporcional, PorcentajeDeObraSocial = obraSocial };

    [Fact]
    public void Calcular_Cd001SinElHaberMaximo_PrimerMesComoElInformeDeDiferencias()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, PromedioDelInforme, Percibido(), Tabla);

        Assert.Null(error);
        Assert.Equal(801_859.98m, r!.PcReclamada);
        Assert.Equal(1_657_177.29m, r.PapReclamada);
        Assert.Equal(11, r.Diferencias.Meses.Count);
        var enero = r.Diferencias.Meses[0];
        Assert.Equal(3_290_635.18m, enero.Percibido);
        Assert.Equal(3_666_356.07m, enero.ReclamadoSinTope);
        Assert.Equal(26, enero.DiasDelProporcional);
        Assert.Equal(325_624.77m, enero.DiferenciaAPagar);
        // El informe da 306.087,30: redondea la PAP y la zona austral en vez de truncar (P-35, caso 13 de R012).
        Assert.Equal(306_087.29m, enero.Neto);
        Assert.Null(r.Aviso);
    }

    [Fact]
    public void Calcular_Cd001ConElPromedioDelPrograma_DaLoQueDiceLaGuia()
    {
        // Guía de uso, Parte 2, paso 7: promedio reajustado que calcula el programa con la cadena del informe.
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, 3_563_822.07m, Percibido(), Tabla);

        Assert.Null(error);
        var enero = r!.Diferencias.Meses[0];
        Assert.Equal(325_624.71m, enero.DiferenciaAPagar);
        Assert.Equal(19_537.48m, enero.ObraSocial);
        Assert.Equal(306_087.23m, enero.Neto);
        Assert.Equal(new DateOnly(2026, 1, 5), r.Solicitud);
    }

    [Fact]
    public void Calcular_Cd001ConElCriterioDel15_LaQuitaEsMenorYNoHayDiferencias()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(
            Elegido(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15), Detalle, PromedioDelInforme, Percibido(), Tabla);

        Assert.Null(error);
        Assert.All(r!.Diferencias.Meses, m => Assert.True(m.TopeAplicado));
        Assert.Equal(0m, r.Diferencias.Capital);
        Assert.InRange(r.Diferencias.Meses[0].QuitaDelTope, 10.2m, 10.3m);
    }

    [Fact]
    public void Calcular_SinProporcionalNiObraSocial_PrimerMesCompleto()
    {
        var (r, _) = DiferenciasDelReajuste.Calcular(
            Elegido(CriterioDelHaberMaximo.NoAplicar, proporcional: false, obraSocial: null), Detalle, PromedioDelInforme, Percibido(), Tabla);

        Assert.Null(r!.Diferencias.Meses[0].DiasDelProporcional);
        Assert.Equal(375_720.89m, r.Diferencias.Meses[0].Neto);
        Assert.Equal(0m, r.Diferencias.Meses[0].ObraSocial);
    }

    [Fact]
    public void Calcular_ConElPercibidoMasLargoQueLaTabla_CortaYAvisa()
    {
        var percibido = Percibido();
        var tablaCorta = new PrevisionAR.Motor.ValoresOficiales.TablaDeValoresMensuales(
            [.. Enumerable.Range(1, 3).Select(m => Tabla.Buscar(2026, m).Valores!)]);

        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioDelInforme, percibido, tablaCorta);

        Assert.Null(error);
        Assert.Equal(3, r!.Diferencias.Meses.Count);
        Assert.NotNull(r.Aviso);
    }

    [Fact]
    public void Calcular_FaltaAlgo_DiceQueYNoCalcula()
    {
        var percibido = Percibido();
        var sinCuadro = percibido with { Movilidad = null };

        Assert.StartsWith("Primero calcule el promedio reajustado",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, null, percibido, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("Primero haga el control del detalle",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), null, PromedioDelInforme, percibido, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("Primero calcule el haber al pago",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioDelInforme, sinCuadro, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("El programa no pudo cargar",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioDelInforme, percibido, null).Error, StringComparison.Ordinal);
        Assert.StartsWith("Elija qué hacer con el haber máximo",
            DiferenciasDelReajuste.Calcular(Elegido(null), Detalle, PromedioDelInforme, percibido, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("Indique si el primer mes",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar, proporcional: null), Detalle, PromedioDelInforme, percibido, Tabla).Error,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ObraSocialFueraDeRango_DevuelveElMensajeDelMotor()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar, obraSocial: 150m), Detalle, PromedioDelInforme, Percibido(), Tabla);

        Assert.Null(r);
        Assert.Contains("entre 0 y 100 %", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SeCambiaLoElegidoDespues_ElResultadoConservaLoCalculado()
    {
        var elegido = Elegido(CriterioDelHaberMaximo.NoAplicar);
        var (r, _) = DiferenciasDelReajuste.Calcular(elegido, Detalle, PromedioDelInforme, Percibido(), Tabla);

        elegido.Criterio = CriterioDelHaberMaximo.Aplicar;

        Assert.Equal(CriterioDelHaberMaximo.NoAplicar, r!.Datos.Criterio);
    }

    private static readonly TasasDeInteresCargadas Tasas = CargaDeTasasDeInteres.DelPrograma();

    [Fact]
    public void Intereses_Cd001HastaOctubre_DanLosDelInformeConLaTasaPasiva()
    {
        // R016, caso 5, de punta a punta con la serie embebida: solo 01/2026 sin tope, como el informe "Diferencias".
        var (diferencias, _) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, PromedioDelInforme, Percibido(), Tabla);
        var soloEnero = diferencias! with
        {
            Diferencias = diferencias.Diferencias with
            {
                Meses = [diferencias.Diferencias.Meses[0] with { Neto = 306_087.30m }],
            },
        };

        var (r, error) = InteresesDelReajuste.Calcular(soloEnero, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2026, 10, 31), Tasas);

        Assert.Null(error);
        Assert.Equal(45_794.95m, r!.Intereses);
        Assert.Equal(351_882.25m, r.Total);
    }

    [Fact]
    public void Intereses_FaltaAlgo_DiceQueYNoCalcula()
    {
        var (diferencias, _) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, PromedioDelInforme, Percibido(), Tabla);
        var cierre = new DateOnly(2026, 10, 31);

        Assert.StartsWith("Primero calcule las diferencias", InteresesDelReajuste.Calcular(null, CargaDeTasasDeInteres.TasaPasivaBcra, cierre, Tasas).Error, StringComparison.Ordinal);
        Assert.StartsWith("Elija la tasa", InteresesDelReajuste.Calcular(diferencias, null, cierre, Tasas).Error, StringComparison.Ordinal);
        Assert.StartsWith("Escriba la fecha de cierre", InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, null, Tasas).Error, StringComparison.Ordinal);
        Assert.StartsWith("La fecha de cierre tiene que estar entre",
            InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2090, 1, 1), Tasas).Error, StringComparison.Ordinal);
    }
}
