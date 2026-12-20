using PrevisionAR.Tests.Compartido;
using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Planillas;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>
/// Haber reclamado y diferencias (R015 con R007, R012 y R013) con un caso ficticio que pasa el haber máximo y la tabla del
/// programa; el caso dorado CD-001 (datos fuera del repositorio) se compara con su informe de referencia. El caso mixto usa
/// el promedio de autónomos reajustado (ficha R014, criterio 10).
/// </summary>
public class DiferenciasDelReajusteTests
{
    private static readonly PrevisionAR.Motor.ValoresOficiales.TablaDeValoresMensuales Tabla = CargaDeValoresOficiales.DelPrograma().Tabla!;

    // Ficticio: promedio de ANSES 3.500.000, 15 años para la PC y 30 para la PAP (PC 787.500 y PAP 1.575.000), y un
    // promedio reajustado más alto. Juntas pasan el haber máximo de 01/2026.
    private const decimal PromedioReajustado = 3_800_000.00m;

    private static readonly DetalleDelBeneficio Detalle = new(
        new DateOnly(2026, 1, 20),
        HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(15, 0) },
        DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(30, 0) },
        PromedioDependencia: 3_500_000.00m,
        PromedioAutonomos: null)
    {
        PcLiquidada = 787_500.00m,
        PapLiquidada = 1_575_000.00m,
    };

    private static HaberAlPagoCalculado Percibido(decimal pc = 787_500.00m, decimal pap = 1_575_000.00m)
    {
        var (r, error) = HaberAlPago.Calcular(new DatosDelHaberEnEdicion
        {
            PrimerMes = new DateOnly(2026, 1, 1),
            Pbu = 159_788.50m,
            Pc = pc,
            Pap = pap,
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

    private static DetalleDelBeneficio DetalleCd001(CasoPrivado caso) => new(
        caso.Fecha("Solicitud"),
        HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(caso.Entero("AniosPcDependencia"), caso.Entero("MesesPcDependencia")) },
        DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(caso.Entero("AniosPapDependencia"), caso.Entero("MesesPapDependencia")) },
        PromedioDependencia: caso.Valor("HaberRelDep"),
        PromedioAutonomos: null)
    {
        PcLiquidada = caso.Valor("PcLiquidada"),
        PapLiquidada = caso.Valor("PapLiquidada"),
    };

    [FactConCasoPrivado("cd-001")]
    public void Calcular_Cd001SinElHaberMaximo_PrimerMesComoElInformeDeDiferencias()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), DetalleCd001(caso),
            caso.Valor("PromedioReajustadoDelInforme"), Percibido(caso.Valor("PcLiquidada"), caso.Valor("PapLiquidada")), Tabla);

        Assert.Null(error);
        Assert.Equal(caso.Valor("PcReclamada"), r!.PcReclamada);
        Assert.Equal(caso.Valor("PapReclamada"), r.PapReclamada);
        Assert.Equal(11, r.Diferencias.Meses.Count);
        var enero = r.Diferencias.Meses[0];
        Assert.Equal(caso.Valor("HaberPrimerMes"), enero.Percibido);
        Assert.Equal(caso.Valor("ReclamadoSinTopeEnero"), enero.ReclamadoSinTope);
        Assert.Equal(caso.Entero("DiasDelProporcional"), enero.DiasDelProporcional);
        Assert.Equal(caso.Valor("DiferenciaAPagarEnero"), enero.DiferenciaAPagar);
        // El informe da un centavo más: redondea la PAP y la zona austral en vez de truncar (P-35, caso 13 de R012).
        Assert.Equal(caso.Valor("NetoEnero"), enero.Neto);
        Assert.Null(r.Aviso);
    }

    [FactConCasoPrivado("cd-001")]
    public void Calcular_Cd001ConElPromedioDelPrograma_DaLoQueDiceLaGuia()
    {
        // Guía de uso, Parte 2, paso 7: promedio reajustado que calcula el programa con la cadena del informe.
        var caso = CasosPrivados.Cargar("cd-001");

        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), DetalleCd001(caso),
            caso.Valor("PromedioReajustadoSinTope"), Percibido(caso.Valor("PcLiquidada"), caso.Valor("PapLiquidada")), Tabla);

        Assert.Null(error);
        var enero = r!.Diferencias.Meses[0];
        Assert.Equal(caso.Valor("DiferenciaAPagarEneroPrograma"), enero.DiferenciaAPagar);
        Assert.Equal(caso.Valor("ObraSocialEneroPrograma"), enero.ObraSocial);
        Assert.Equal(caso.Valor("NetoEneroPrograma"), enero.Neto);
        Assert.Equal(caso.Fecha("Solicitud"), r.Solicitud);
    }

    [Fact]
    public void Calcular_FicticioSinElHaberMaximo_ReclamaMasQueLoPercibido()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(error);
        Assert.Equal(855_000.00m, r!.PcReclamada);   // 1,5 % × 15 × 3.800.000
        Assert.Equal(1_710_000.00m, r.PapReclamada); // 1,5 % × 30 × 3.800.000
        Assert.Equal(11, r.Diferencias.Meses.Count);
        Assert.Equal(new DateOnly(2026, 1, 20), r.Solicitud);
        Assert.All(r.Diferencias.Meses, m => Assert.True(m.DiferenciaAPagar > 0m));
        Assert.Null(r.Aviso);
    }

    [Fact]
    public void Calcular_ConElCriterioDel15_LaQuitaEsMenorYNoHayDiferencias()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(
            Elegido(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15), Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(error);
        Assert.All(r!.Diferencias.Meses, m => Assert.True(m.TopeAplicado));
        Assert.Equal(0m, r.Diferencias.Capital);
        Assert.InRange(r.Diferencias.Meses[0].QuitaDelTope, 13.7m, 13.8m); // menos del 15 %: el tope se aplica
    }

    [Fact]
    public void Calcular_SinProporcionalNiObraSocial_PrimerMesCompleto()
    {
        var (r, _) = DiferenciasDelReajuste.Calcular(
            Elegido(CriterioDelHaberMaximo.NoAplicar, proporcional: false, obraSocial: null), Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(r!.Diferencias.Meses[0].DiasDelProporcional);
        Assert.Equal(0m, r.Diferencias.Meses[0].ObraSocial);
        Assert.Equal(r.Diferencias.Meses[0].DiferenciaAPagar, r.Diferencias.Meses[0].Neto); // sin obra social ni proporcional
        Assert.True(r.Diferencias.Meses[0].Neto > 0m);
    }

    [Fact]
    public void Calcular_ConElPercibidoMasLargoQueLaTabla_CortaYAvisa()
    {
        var percibido = Percibido();
        var tablaCorta = new PrevisionAR.Motor.ValoresOficiales.TablaDeValoresMensuales(
            [.. Enumerable.Range(1, 3).Select(m => Tabla.Buscar(2026, m).Valores!)]);

        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioReajustado, percibido, tablaCorta);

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
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), null, PromedioReajustado, percibido, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("Primero calcule el haber al pago",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioReajustado, sinCuadro, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("El programa no pudo cargar",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar), Detalle, PromedioReajustado, percibido, null).Error, StringComparison.Ordinal);
        Assert.StartsWith("Elija qué hacer con el haber máximo",
            DiferenciasDelReajuste.Calcular(Elegido(null), Detalle, PromedioReajustado, percibido, Tabla).Error, StringComparison.Ordinal);
        Assert.StartsWith("Indique si el primer mes",
            DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar, proporcional: null), Detalle, PromedioReajustado, percibido, Tabla).Error,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ObraSocialFueraDeRango_DevuelveElMensajeDelMotor()
    {
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.Aplicar, obraSocial: 150m), Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(r);
        Assert.Contains("entre 0 y 100 %", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SeCambiaLoElegidoDespues_ElResultadoConservaLoCalculado()
    {
        var elegido = Elegido(CriterioDelHaberMaximo.NoAplicar);
        var (r, _) = DiferenciasDelReajuste.Calcular(elegido, Detalle, PromedioReajustado, Percibido(), Tabla);

        elegido.Criterio = CriterioDelHaberMaximo.Aplicar;

        Assert.Equal(CriterioDelHaberMaximo.NoAplicar, r!.Datos.Criterio);
    }

    [Fact]
    public void Calcular_ConElAguinaldo_JunioConTopeDaCeroYElCapitalNoCambia()
    {
        // ADR 0026: solicitud del 20/01/2026, así que el aguinaldo de junio es proporcional (161 de 180 días, meses de 30).
        // Con los criterios precargados junio va con el tope y no tiene diferencia: el aguinaldo da 0.
        var elegido = new DatosDeLasDiferenciasEnEdicion();
        CriteriosPrecargados.CargarDiferencias(elegido, CargaDeTasasDeInteres.DelPrograma());
        Assert.Null(DiferenciasDelReajuste.Calcular(elegido, Detalle, PromedioReajustado, Percibido(), Tabla).Item1!.Aguinaldo);
        elegido.CalcularAguinaldo = true;

        var (r, error) = DiferenciasDelReajuste.Calcular(elegido, Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(error);
        var junio = Assert.Single(r!.Aguinaldo!.Semestres);
        Assert.Equal("06/2026", junio.MesYAnio);
        Assert.Equal("161/180", junio.Fraccion);
        Assert.Equal(0m, junio.Neto);
        Assert.Equal(r.Diferencias.Capital, r.Retroactivo.Capital);
        Assert.Null(r.Prescripcion);
        Assert.Null(r.Pagos);
    }

    [Fact]
    public void Calcular_ConPrescripcionYPagos_LosSumaAlRetroactivo()
    {
        var elegido = Elegido(CriterioDelHaberMaximo.NoAplicar);
        elegido.AplicarPrescripcion = true;
        elegido.FechaDelReclamo = new DateOnly(2028, 3, 15);
        elegido.Pagos = [new PagoEnEdicion { Mes = new DateOnly(2026, 6, 1), Importe = 10_000m, Concepto = "Reajuste administrativo" }, new PagoEnEdicion()];

        var (r, error) = DiferenciasDelReajuste.Calcular(elegido, Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(error);
        Assert.Equal(new DateOnly(2026, 3, 15), r!.Prescripcion!.Limite);
        Assert.Equal([true, true, false], r.Diferencias.Meses.Take(3).Select(m => m.Prescripto));
        Assert.Equal(10_000m, r.Pagos!.Total);
        Assert.Equal(r.Diferencias.Capital - 10_000m, r.Retroactivo.Capital);
        Assert.Contains(r.Retroactivo.Lineas, l => l.Concepto == ConceptoDelRetroactivo.PagoACuentaAlMes && l.Neto == -10_000m);
        Assert.Equal(r.Diferencias.Meses.Take(2).Sum(m => m.NetoPrescripto), r.Diferencias.Prescripto);
        Assert.True(r.Diferencias.Prescripto > 0m);
        Assert.Contains("R018", r.Retroactivo.ReglasAplicadas);

        // Resumen y planilla: una frase y una hoja por cada parte nueva.
        var parte = ResumenDelCaso.DeLasDiferencias(r, null);
        Assert.Contains(parte.Frases, f => f.StartsWith("La prescripción deja afuera lo devengado antes del 15/03/2026: 2 meses enteros; quedan afuera $ ", StringComparison.Ordinal));
        Assert.Contains(parte.Frases, f => f.StartsWith("Capital del retroactivo", StringComparison.Ordinal));
        Assert.Contains(parte.Parametros, x => x.Nombre == "Pagos a cuenta");
        Assert.Contains(Reglas.PrescripcionDelRetroactivo, parte.Fichas);
        Assert.Contains(Reglas.PagosACuenta, parte.Fichas);
        var hoja = CalculoEnPlanilla.PagosACuenta(r.Pagos);
        Assert.Equal([Celda.Texto("06/2026"), Celda.Texto("Reajuste administrativo"), Celda.Numero(10_000m)], hoja.Filas[0]);
    }

    [Fact]
    public void Calcular_FaltaLaFechaDelReclamoOUnImporte_DiceQueYNoCalcula()
    {
        var sinFecha = Elegido(CriterioDelHaberMaximo.NoAplicar);
        sinFecha.AplicarPrescripcion = true;
        var pagoIncompleto = Elegido(CriterioDelHaberMaximo.NoAplicar);
        pagoIncompleto.Pagos = [new PagoEnEdicion { Concepto = "Pago" }];

        Assert.Contains("fecha del reclamo", DiferenciasDelReajuste.Calcular(sinFecha, Detalle, PromedioReajustado, Percibido(), Tabla).Error, StringComparison.Ordinal);
        Assert.Contains("pago a cuenta", DiferenciasDelReajuste.Calcular(pagoIncompleto, Detalle, PromedioReajustado, Percibido(), Tabla).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Copia_NoCompartaLaListaDePagos()
    {
        var elegido = Elegido(CriterioDelHaberMaximo.NoAplicar);
        elegido.Pagos = [new PagoEnEdicion { Importe = 1m }];

        var copia = elegido.Copia();
        elegido.Pagos[0].Importe = 2m;
        elegido.Pagos.Add(new PagoEnEdicion());

        Assert.Single(copia.Pagos);
        Assert.Equal(1m, copia.Pagos[0].Importe);
    }

    [Theory]
    [InlineData("06/2026", true)]
    [InlineData("6/2026", true)]
    [InlineData(" 2026-06 ", true)]
    [InlineData("13/2026", false)]
    [InlineData("", false)]
    public void PagoEnEdicion_MesEscrito_LoLeeComoPrimerDiaDelMes(string escrito, bool valido)
    {
        var pago = new PagoEnEdicion { MesTexto = escrito };

        Assert.Equal(valido ? new DateOnly(2026, 6, 1) : null, pago.Mes);
    }

    // Caso 15 de la ficha R014: detalle ficticio con 10 años hasta 06/1994 y, desde 07/1994, 19 de dependencia y 1 simultáneo.
    private static readonly DetalleDelBeneficio DetalleMixto = Detalle with
    {
        HastaJunio1994 = TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(10, 0) },
        DesdeJulio1994 = TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(19, 0), Simultaneos = new AniosYMeses(1, 0) },
        PromedioAutonomos = 300m,
    };

    // El promedio reajustado del caso 13: W 885,00 y R 250,00 (motor, R014 → R009 con R022).
    private static ResultadoDelPromedio PromedioDelCaso13()
    {
        var meses = Enumerable.Range(0, 121).Select(i => (Anio: 2020 + (i + 3) / 12, Mes: (i + 3) % 12 + 1)).ToList();
        var e = new SerieParaReajuste("E", meses.ToDictionary(m => (m.Anio, m.Mes), m => m == (2030, 4) ? 200m : 100m));
        var reajuste = ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(2030, 4, CorteDeDecimales.SinCortar, [new(e, 2030, 4)],
            meses.Take(120).Select(m => new RemuneracionAReajustar(m.Anio, m.Mes, 450m)).ToList()));
        return ReajusteConCadenaDeIndices.PromedioReajustado(reajuste, 1_000m, [new(2029, 4, 2030, 3, "C", 12, 300m)])!;
    }

    [Fact]
    public void Calcular_ConAutonomosReajustados_UsaSuPromedioEnLaPcYLaPap()
    {
        // Caso 15 (Criterio 10)
        var promedio = PromedioDelCaso13();

        var (r, error) = DiferenciasDelReajuste.Calcular(
            Elegido(CriterioDelHaberMaximo.NoAplicar), DetalleMixto, promedio.Promedio, Percibido(), Tabla, promedio.Autonomos);

        Assert.Null(error);
        Assert.Equal(885.00m, r!.PromedioReclamado);
        Assert.Equal(250.00m, r.PromedioDeAutonomosReclamado);
        Assert.Equal(132.75m, r.PcReclamada);
        Assert.Equal(269.25m, r.PapReclamada);
        Assert.Null(r.AvisoDeAutonomos);
    }

    [Fact]
    public void Calcular_SinRehacerElRecorte_UsaElPromedioDeAutonomosDelDetalleYDiceQueFueElegido()
    {
        // Caso 16 (Criterio 11): W 900 (solo tope) y R de la sección del promedio, 300.
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), DetalleMixto, 900m, Percibido(), Tabla,
            autonomosReajustados: null, recorteNoRehecho: true);

        Assert.Null(error);
        Assert.Equal(135.00m, r!.PcReclamada);
        Assert.Equal(274.50m, r.PapReclamada);
        Assert.Equal(DiferenciasDelReajuste.AvisoRecorteNoRehecho, r.AvisoDeAutonomos);
    }

    [Fact]
    public void Calcular_CasoMixtoSinPeriodosDeAutonomo_UsaElDeAnsesYLoAvisa()
    {
        // Criterio 10: sin los períodos no se rehace el recorte.
        var (r, error) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), DetalleMixto, 885m, Percibido(), Tabla);

        Assert.Null(error);
        Assert.Equal(270.00m, r!.PapReclamada);
        Assert.Equal(DiferenciasDelReajuste.AvisoSinPeriodosDeAutonomo, r.AvisoDeAutonomos);
    }

    [Fact]
    public void Calcular_SoloDependencia_NoAvisaPorAutonomos()
    {
        var (r, _) = DiferenciasDelReajuste.Calcular(Elegido(CriterioDelHaberMaximo.NoAplicar), Detalle, PromedioReajustado, Percibido(), Tabla);

        Assert.Null(r!.AvisoDeAutonomos);
    }
}
