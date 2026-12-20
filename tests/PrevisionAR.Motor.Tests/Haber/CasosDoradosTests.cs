using PrevisionAR.Motor.Haber;
using PrevisionAR.Tests.Compartido;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Casos dorados (docs/conocimiento/casos-dorados.md): PRPA reales anonimizados contra lo que calculó ANSES. Fichas R007,
/// R009 y R022. Los datos están FUERA del repositorio (<see cref="CasosPrivados"/>): sin ellos, estos tests se saltean.
/// Lo que no coincide no se ajusta en el código: queda documentado y preguntado al previsionalista.
/// </summary>
public class CasosDoradosTests
{
    private static List<RemuneracionMensual> Meses(CasoPrivado caso) =>
        [.. caso.Remuneraciones().Select(r => RemuneracionMensual.DelPrpa(r.Anio, r.Mes, r.Original, r.Actualizado))];

    private static PeriodoDeAportesAutonomos[] Autonomos(CasoPrivado caso) =>
        [.. caso.Autonomos().Select(a => new PeriodoDeAportesAutonomos(a.AnioDesde, a.MesDesde, a.AnioHasta, a.MesHasta, a.Categoria, a.Meses, a.Importe))];

    private static TiempoDelDetalle Tiempo(CasoPrivado caso, string tramo)
    {
        var t = caso.Tiempo(tramo);
        return TiempoDelDetalle.Vacio with
        {
            Dependencia = new AniosYMeses(t[0], t[1]),
            Autonomos = new AniosYMeses(t[2], t[3]),
            Simultaneos = new AniosYMeses(t[4], t[5]),
        };
    }

    // CD-001, R009: con el tope que cierra, la sumatoria y el promedio coinciden al centavo.
    [FactConCasoPrivado("cd-001")]
    public void Cd001_PromedioConElTopeQueCierra_CoincideAlCentavo()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(caso))
        {
            Tope = caso.Valor("TopeQueCierra"), PromedioAnses = caso.Valor("HaberRelDep"), SumatoriaAnses = caso.Valor("Sumatoria"),
        });

        Assert.Empty(resultado.Problemas);
        Assert.True(resultado.CoincideConAnses);
        Assert.Equal(0m, resultado.DiferenciaDeSuma);
        Assert.Equal(caso.Entero("MesesConTope"), resultado.Detalle.Count(m => m.TopeAplicado));
    }

    // CD-001, R009: sin tope no cierra (el tope se aplica mes por mes).
    [FactConCasoPrivado("cd-001")]
    public void Cd001_PromedioSinTope_NoCoincide()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(caso))
        {
            PromedioAnses = caso.Valor("HaberRelDep"), SumatoriaAnses = caso.Valor("Sumatoria"),
        });

        Assert.False(resultado.CoincideConAnses);
        Assert.True(resultado.DiferenciaDeSuma > caso.Valor("DiferenciaSinTopeMinima"));
    }

    // CD-001, pregunta R009-6: con la base máxima publicada el programa da unos centavos más. Se documenta, no se ajusta.
    [FactConCasoPrivado("cd-001")]
    public void Cd001_PromedioConLaBaseMaximaPublicada_DaLaDiferenciaDocumentada()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(caso))
        {
            Tope = caso.Valor("BaseMaximaPublicada"), PromedioAnses = caso.Valor("HaberRelDep"), SumatoriaAnses = caso.Valor("Sumatoria"),
        });

        Assert.Equal(caso.Valor("DiferenciaConBasePublicada"), resultado.Diferencia);
    }

    // CD-001, R007: con el Haber Rel. Dep., la PC y la PAP coinciden al centavo con lo liquidado.
    [FactConCasoPrivado("cd-001")]
    public void Cd001_ControlDelDetalle_PcYPapCoincidenAlCentavo()
    {
        var caso = CasosPrivados.Cargar("cd-001");
        var detalle = new DetalleDelBeneficio(
            caso.Fecha("Solicitud"),
            HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(caso.Entero("AniosPcDependencia"), caso.Entero("MesesPcDependencia")) },
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(caso.Entero("AniosPapDependencia"), caso.Entero("MesesPapDependencia")) },
            PromedioDependencia: caso.Valor("HaberRelDep"),
            PromedioAutonomos: null)
        {
            PcLiquidada = caso.Valor("PcLiquidada"),
            PapLiquidada = caso.Valor("PapLiquidada"),
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(0m, resultado.Pc!.Diferencia);
        Assert.Equal(0m, resultado.Pap!.Diferencia);
    }

    private static ResultadoDelPromedio PromedioMixto(CasoPrivado caso, decimal? tope) =>
        PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(caso))
        {
            Tope = tope,
            PromedioAnses = caso.Valor("HaberRelDep"),
            SumatoriaAnses = caso.Valor("SumatoriaDependencia"),
            Autonomos = Autonomos(caso),
            SumatoriaAutonomosAnses = caso.Valor("SumatoriaAutonomos"),
            PromedioAutonomosAnses = caso.Valor("HaberAutonomos"),
        });

    private static DetalleDelBeneficio DetalleMixto(CasoPrivado caso) =>
        new(caso.Fecha("Solicitud"), Tiempo(caso, "antes"), Tiempo(caso, "despues"), caso.Valor("HaberRelDep"), caso.Valor("HaberAutonomos"))
        {
            SumatoriaDependencia = caso.Valor("SumatoriaDependencia"),
            SumatoriaAutonomos = caso.Valor("SumatoriaAutonomos"),
        };

    // CD-005, R009 criterio 11: los renglones con pluriempleo se juntan en 120 meses.
    [FactConCasoPrivado("cd-005")]
    public void Cd005_Pluriempleo_JuntaLosRenglonesEn120Meses()
    {
        var caso = CasosPrivados.Cargar("cd-005");

        var resultado = PromedioMixto(caso, caso.Valor("Tope"));

        Assert.Empty(resultado.Problemas);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.Equal(caso.Entero("Renglones"), resultado.Detalle.Sum(m => m.Lineas.Count));
        Assert.Equal(caso.Entero("MesesConPluriempleo"), resultado.Detalle.Count(m => m.Lineas.Count > 1));
    }

    // CD-005, R022 criterios 5 y 9: con el recorte proporcional, las sumatorias quedan a la diferencia documentada de las
    // de ANSES (pregunta R009-13). Se documenta, no se ajusta.
    [FactConCasoPrivado("cd-005")]
    public void Cd005_RecorteProporcional_QuedaALaDiferenciaDocumentada()
    {
        var caso = CasosPrivados.Cargar("cd-005");

        var resultado = PromedioMixto(caso, caso.Valor("Tope"));

        Assert.Equal(caso.Entero("MesesSimultaneos"), resultado.Autonomos!.MesesSimultaneos);
        Assert.Equal(caso.Entero("MesesDeAutonomo"), resultado.Autonomos.Meses);
        Assert.Equal(caso.Valor("DiferenciaSumaDependencia"), resultado.DiferenciaDeSuma);
        Assert.Equal(caso.Valor("DiferenciaSumaAutonomos"), resultado.Autonomos.DiferenciaDeSuma);
    }

    // CD-005, R007 criterio 13: la PC y la PAP de origen, llevadas al alta con la movilidad (truncando cada aumento,
    // convención de R013, REA-12), dan lo liquidado al centavo.
    [FactConCasoPrivado("cd-005")]
    public void Cd005_PcYPapDelAlta_CoincidenAlCentavo()
    {
        var caso = CasosPrivados.Cargar("cd-005");
        var aumentos = caso.Lista("AumentosHastaElAlta");
        decimal AlAlta(decimal importe) =>
            aumentos.Aggregate(importe, (valor, porcentaje) => Math.Truncate(valor * (1 + (porcentaje / 100m)) * 100m) / 100m);

        var resultado = ControlDelDetalle.Controlar(DetalleMixto(caso));

        Assert.Equal(caso.Valor("PcOrigen"), resultado.Pc!.Calculada);
        Assert.Equal(caso.Valor("PapOrigen"), resultado.Pap!.Calculada);
        Assert.Equal(caso.Valor("PcAlta"), AlAlta(resultado.Pc.Calculada));
        Assert.Equal(caso.Valor("PapAlta"), AlAlta(resultado.Pap.Calculada));
    }

    // CD-006, R009 criterio 5: el PRPA lista un mes de más; con los 120 más recientes coincide al centavo.
    [FactConCasoPrivado("cd-006")]
    public void Cd006_MasDe120MesesEnElPrpa_ConLos120MasRecientesCoincide()
    {
        var caso = CasosPrivados.Cargar("cd-006");

        var resultado = PromedioMixto(caso, tope: null);

        Assert.Empty(resultado.Problemas);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.Equal((caso.Entero("PrimerAnioUsado"), caso.Entero("PrimerMesUsado")), (resultado.Detalle[0].Mes.Anio, resultado.Detalle[0].Mes.Mes));
        Assert.Equal(0m, resultado.DiferenciaDeSuma);
        Assert.True(resultado.CoincideConAnses);
    }

    // CD-006, R022 criterios 1 y 7: la sumatoria de autónomos coincide; el promedio impreso es un centavo menos
    // (pregunta R009-15). Se documenta, no se ajusta.
    [FactConCasoPrivado("cd-006")]
    public void Cd006_Autonomos_SumatoriaCoincideYElImpresoEsUnCentavoMenos()
    {
        var caso = CasosPrivados.Cargar("cd-006");

        var autonomos = PromedioMixto(caso, tope: null).Autonomos!;

        Assert.Equal(caso.Entero("MesesDeAutonomo"), autonomos.Meses);
        Assert.Equal(0, autonomos.MesesSimultaneos);
        Assert.Equal(0m, autonomos.DiferenciaDeSuma);
        Assert.Equal(caso.Valor("PromedioAutonomosCalculado"), autonomos.Promedio);
        Assert.Equal(0.01m, autonomos.DiferenciaDePromedio);
    }

    // CD-006, R007 criterio 13: con el Haber Rel. Dep. impreso (truncado), la PC y la PAP coinciden al centavo.
    [FactConCasoPrivado("cd-006")]
    public void Cd006_ControlDelDetalle_PcYPapCoincidenAlCentavo()
    {
        var caso = CasosPrivados.Cargar("cd-006");
        var detalle = DetalleMixto(caso) with { PcLiquidada = caso.Valor("PcLiquidada"), PapLiquidada = caso.Valor("PapLiquidada") };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(0m, resultado.Pc!.Diferencia);
        Assert.Equal(0m, resultado.Pap!.Diferencia);
    }

    // CD-002 (casos 3 y 4 de la ficha R007, en su versión real): PC con fracción mayor de 6 meses y PAP con simultáneos.
    [FactConCasoPrivado("cd-002")]
    public void Cd002_PcYPap_CoincidenConAnses()
    {
        var caso = CasosPrivados.Cargar("cd-002");
        var pc = ControlDelDetalle.Controlar(new DetalleDelBeneficio(caso.Fecha("Solicitud"), Tiempo(caso, "antes"), TiempoDelDetalle.Vacio,
            caso.Valor("HaberRelDep"), null)).Pc!;
        var pap = ControlDelDetalle.Controlar(new DetalleDelBeneficio(caso.Fecha("Solicitud"), TiempoDelDetalle.Vacio, Tiempo(caso, "despues"),
            caso.Valor("HaberRelDep"), caso.Valor("HaberAutonomos"))).Pap!;

        Assert.Equal(caso.Valor("PcLiquidada"), pc.Calculada);
        Assert.Equal(caso.Valor("PromedioPonderadoPap"), Math.Round(pap.Promedio, 4));
        Assert.Equal(caso.Valor("PapLiquidada"), pap.Calculada);
    }

    // CD-004 (casos 1 y 2 de la ficha R007, en su versión real): PC solo autónomos y PAP solo dependencia.
    [FactConCasoPrivado("cd-004")]
    public void Cd004_PcYPap_CoincidenConAnses()
    {
        var caso = CasosPrivados.Cargar("cd-004");
        var pc = ControlDelDetalle.Controlar(new DetalleDelBeneficio(caso.Fecha("Solicitud"), Tiempo(caso, "antes"), TiempoDelDetalle.Vacio,
            null, caso.Valor("HaberAutonomos"))).Pc!;
        var pap = ControlDelDetalle.Controlar(new DetalleDelBeneficio(caso.Fecha("Solicitud"), TiempoDelDetalle.Vacio, Tiempo(caso, "despues"),
            caso.Valor("HaberRelDep"), null)).Pap!;

        Assert.Equal(caso.Valor("PcLiquidada"), pc.Calculada);
        Assert.Equal(caso.Valor("PapLiquidada"), pap.Calculada);
    }

    // CD-001, R012 caso 6 en su versión real: el haber del primer mes igual a la liquidación del PRPA.
    [FactConCasoPrivado("cd-001")]
    public void Cd001_HaberDeEnero2026_IgualALaLiquidacionDeAnses()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var r = HaberMensual.Calcular(new DatosDelHaberMensual(caso.Valor("Pbu"), caso.Valor("PcLiquidada"), caso.Valor("PapLiquidada"),
            caso.Valor("HaberMinimo"), caso.Valor("HaberMaximo"), ZonaAustral: true));

        Assert.Equal(caso.Valor("HaberPuroEnero"), r.HaberPuro);
        Assert.Equal(caso.Valor("DescuentoTopeEnero"), r.DescuentoTopeMaximo);
        Assert.Equal(caso.Valor("HaberPrimerMes"), r.HaberAntesDeObraSocial);
    }

    // CD-001, R012 caso 13 y R015 caso 6 en su versión real: haber reclamado sin máximo y diferencias del informe.
    [FactConCasoPrivado("cd-001")]
    public void Cd001_ReclamadoSinMaximoYDiferencias_ComoElInforme()
    {
        var caso = CasosPrivados.Cargar("cd-001");

        var reclamado = HaberMensual.Calcular(new DatosDelHaberMensual(caso.Valor("Pbu"), caso.Valor("PcReclamada"), caso.Valor("PapReclamada"),
            caso.Valor("HaberMinimo"), caso.Valor("HaberMaximo"), ZonaAustral: true) { AplicarHaberMaximo = false });
        var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(
            [new MesAComparar(2026, 1, caso.Valor("HaberPrimerMes"), caso.Valor("ReclamadoEneroDelInforme"), caso.Valor("HaberPrimerMes"))], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = caso.Fecha("Solicitud"),
            PorcentajeDeObraSocial = 0.06m,
        });
        var intereses = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2026, 1, diferencias.Capital)], new DateOnly(2026, 10, 31),
            new SerieDeTasaAcumulada("Tasa pasiva BCRA (Com. 14290)", new Dictionary<DateOnly, decimal>
            {
                [new DateOnly(2026, 1, 31)] = 24_057.1468m, // valores oficiales (públicos) de la serie
                [new DateOnly(2026, 10, 31)] = 27_671.4021m,
            })));

        Assert.Equal(caso.Valor("ReclamadoSinTopeEnero"), reclamado.HaberAntesDeObraSocial);
        Assert.Equal(caso.Valor("CapitalDelInforme"), diferencias.Capital);
        Assert.Equal(caso.Valor("InteresesDelInforme"), intereses.Intereses);
        Assert.Equal(caso.Valor("TotalDelInforme"), intereses.Total);
    }
}
