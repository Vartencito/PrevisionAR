using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Caso dorado CD-006 (docs/conocimiento/casos-dorados.md): PRPA real de 2017, con relación de dependencia y aportes
/// autónomos sin meses simultáneos, anonimizado y aprobado por el responsable el 2026-12-20. Fichas R009, R022 y R007.
/// El PRPA lista 121 meses y ANSES promedia los 120 más recientes (R009, criterio 5). Lo que no coincide no se ajusta
/// en el código: queda documentado (pregunta R009-15).
/// </summary>
public class CasoDoradoCd006Tests
{
    /// <summary>"Haber Rel. Dep." del detalle del beneficio.</summary>
    private const decimal HaberRelDepAnses = 20_364.19m;

    /// <summary>"Haber Autónomos" del detalle.</summary>
    private const decimal HaberAutonomosAnses = 3_276.63m;

    /// <summary>"Sumatoria de Remuneraciones - Relación Dep." (impresa 2443703,9500; período 08-2007 a 07-2017).</summary>
    private const decimal SumatoriaDependenciaAnses = 2_443_703.95m;

    /// <summary>"Sumatoria de Remuneraciones - Autónomos" (impresa 694647,6800; período 04-1974 a 09-1992).</summary>
    private const decimal SumatoriaAutonomosAnses = 694_647.68m;

    /// <summary>Los 121 renglones del "Detalle de remuneraciones": año, mes, importe original e importe actualizado.</summary>
    private static readonly (int Anio, int Mes, decimal Original, decimal Actualizado)[] Remuneraciones =
    [
        (2007, 7, 1043.64m, 13870.166254m),
        (2007, 8, 1043.64m, 13549.614540m),
        (2007, 9, 1043.64m, 13514.670786m),
        (2007, 10, 1043.64m, 13029.316965m),
        (2007, 11, 1276.26m, 15923.916761m),
        (2007, 12, 1514.736923m, 18693.882477m),
        (2008, 1, 1175.51m, 14452.105630m),
        (2008, 2, 1475.51m, 17453.343642m),
        (2008, 3, 1325.51m, 15252.802939m),
        (2008, 4, 1325.51m, 14302.289884m),
        (2008, 5, 1446.62m, 15299.300120m),
        (2008, 6, 1868.715384m, 19625.740910m),
        (2008, 7, 1556.60m, 16347.822982m),
        (2008, 8, 1556.60m, 16347.822982m),
        (2008, 9, 1556.60m, 16347.822982m),
        (2008, 10, 1556.60m, 16347.822982m),
        (2008, 11, 1556.60m, 16347.822982m),
        (2008, 12, 1972.695384m, 20717.766244m),
        (2009, 1, 1575.43m, 16545.580599m),
        (2009, 2, 1575.43m, 16545.580599m),
        (2009, 3, 1783.50m, 16770.334420m),
        (2009, 4, 1783.50m, 16770.334420m),
        (2009, 5, 1783.50m, 16770.334420m),
        (2009, 6, 2231.606153m, 20983.897662m),
        (2009, 7, 1783.50m, 16770.334420m),
        (2009, 8, 1783.50m, 16770.334420m),
        (2009, 9, 1783.50m, 15623.564767m),
        (2009, 10, 1783.50m, 15623.564767m),
        (2009, 11, 1783.50m, 15623.564767m),
        (2009, 12, 960.346153m, 8412.688713m),
        (2010, 1, 1933.58m, 16938.274383m),
        (2010, 2, 2210.51m, 19364.197450m),
        (2010, 3, 2210.51m, 17895.016588m),
        (2010, 4, 2210.51m, 17895.016588m),
        (2010, 5, 2443.40m, 19780.359976m),
        (2010, 6, 1408.637692m, 11403.519941m),
        (2010, 7, 2443.40m, 19780.359976m),
        (2010, 8, 2791.43m, 22597.810530m),
        (2010, 9, 2791.43m, 19330.890103m),
        (2010, 10, 3008.87m, 20836.680591m),
        (2010, 11, 3008.87m, 20836.680591m),
        (2010, 12, 1697.110769m, 11752.636379m),
        (2011, 1, 3038.49m, 21041.801610m),
        (2011, 2, 3622.39m, 25085.358758m),
        (2011, 3, 4697.93m, 27728.257658m),
        (2011, 4, 4160.16m, 24554.216087m),
        (2011, 5, 4160.16m, 24554.216087m),
        (2011, 6, 2326.368461m, 13730.758886m),
        (2011, 7, 4514.06m, 26643.014852m),
        (2011, 8, 4514.06m, 26643.014852m),
        (2011, 9, 4514.06m, 22806.895097m),
        (2011, 10, 4514.06m, 22806.895097m),
        (2011, 11, 4514.06m, 22806.895097m),
        (2011, 12, 2430.647692m, 12280.635820m),
        (2012, 1, 4553.73m, 23007.324318m),
        (2012, 2, 4553.73m, 23007.324318m),
        (2012, 3, 5979.83m, 25686.592750m),
        (2012, 4, 5266.78m, 22623.658694m),
        (2012, 5, 5266.78m, 22623.658694m),
        (2012, 6, 2890.808461m, 12417.580376m),
        (2012, 7, 5266.78m, 22623.658694m),
        (2012, 8, 5540.99m, 23801.538432m),
        (2012, 9, 5540.99m, 21361.998234m),
        (2012, 10, 5540.99m, 21361.998234m),
        (2012, 11, 5812.08m, 22407.122680m),
        (2012, 12, 3234.086923m, 12468.269955m),
        (2013, 1, 5865.62m, 22613.533697m),
        (2013, 2, 5865.62m, 22613.533697m),
        (2013, 3, 7535.56m, 25222.780844m),
        (2013, 4, 6700.59m, 22427.996472m),
        (2013, 5, 6700.59m, 22427.996472m),
        (2013, 6, 3672.238461m, 12291.596897m),
        (2013, 7, 6998.80m, 23426.155266m),
        (2013, 8, 6998.80m, 23426.155266m),
        (2013, 9, 6998.80m, 20475.618622m),
        (2013, 10, 7344.53m, 21487.082820m),
        (2013, 11, 7344.53m, 21487.082820m),
        (2013, 12, 4034.530769m, 11803.382486m),
        (2014, 1, 7413.34m, 21688.392661m),
        (2014, 2, 9653.00m, 28240.719346m),
        (2014, 3, 9395.81m, 24695.253687m),
        (2014, 4, 9395.81m, 24695.253687m),
        (2014, 5, 9395.81m, 24695.253687m),
        (2014, 6, 5191.996153m, 13646.259571m),
        (2014, 7, 9395.81m, 24695.253687m),
        (2014, 8, 10248.19m, 26935.586381m),
        (2014, 9, 10248.19m, 22980.621433m),
        (2014, 10, 10248.19m, 22980.621433m),
        (2014, 11, 10248.19m, 22980.621433m),
        (2014, 12, 5583.823846m, 12521.210277m),
        (2015, 1, 10342.12m, 23191.250800m),
        (2015, 2, 12578.68m, 28206.530441m),
        (2015, 3, 12578.68m, 23851.285677m),
        (2015, 4, 12578.68m, 23851.285677m),
        (2015, 5, 12578.68m, 23851.285677m),
        (2015, 6, 6945.178461m, 13169.222490m),
        (2015, 7, 13699.76m, 25977.041269m),
        (2015, 8, 13699.76m, 25977.041269m),
        (2015, 9, 13699.76m, 23092.756039m),
        (2015, 10, 13699.76m, 23092.756039m),
        (2015, 11, 14701.81m, 24781.843745m),
        (2015, 12, 8224.682307m, 13863.789002m),
        (2016, 1, 14868.57m, 25062.939764m),
        (2016, 2, 14868.57m, 25062.939764m),
        (2016, 3, 19414.13m, 28370.248708m),
        (2016, 4, 17141.35m, 25048.990745m),
        (2016, 5, 17141.35m, 25048.990745m),
        (2016, 6, 9404.786923m, 13743.399475m),
        (2016, 7, 18496.59m, 27029.429521m),
        (2016, 8, 18496.59m, 27029.429521m),
        (2016, 9, 18496.59m, 23676.795306m),
        (2016, 10, 18496.59m, 23676.795306m),
        (2016, 11, 18496.59m, 23676.795306m),
        (2016, 12, 9959.702307m, 12749.043625m),
        (2017, 1, 18719.49m, 23962.121286m),
        (2017, 2, 18719.49m, 23962.121286m),
        (2017, 3, 23481.89m, 26609.677748m),
        (2017, 4, 21100.69m, 23911.301908m),
        (2017, 5, 21100.69m, 23911.301908m),
        (2017, 6, 11635.097692m, 13184.892705m),
        (2017, 7, 22391.97m, 25374.580404m),
    ];

    /// <summary>El "Detalle de aportes autónomos": desde, hasta, categoría, meses e importe actualizado de un mes.</summary>
    private static readonly PeriodoDeAportesAutonomos[] Autonomos =
    [
        new(1974, 4, 1980, 8, "A", 77, 3_276.64m),
        new(1981, 7, 1992, 9, "A", 135, 3_276.64m),
    ];

    private static ResultadoDelPromedio Promedio() =>
        PromedioDeRemuneraciones.Calcular(
            new DatosDelPromedio(Remuneraciones.Select(r => RemuneracionMensual.DelPrpa(r.Anio, r.Mes, r.Original, r.Actualizado)).ToList())
            {
                PromedioAnses = HaberRelDepAnses,
                SumatoriaAnses = SumatoriaDependenciaAnses,
                Autonomos = Autonomos,
                SumatoriaAutonomosAnses = SumatoriaAutonomosAnses,
                PromedioAutonomosAnses = HaberAutonomosAnses,
            });

    // R009, criterio 5: el PRPA lista 121 meses (07/2007 a 07/2017); con los 120 más recientes la sumatoria y el promedio
    // de dependencia coinciden al centavo con ANSES (el promedio, truncado: sumatoria ÷ 120 = 20.364,1995...).
    [Fact]
    public void Promedio_121MesesEnElPrpa_ConLos120MasRecientesCoincideAlCentavo()
    {
        var resultado = Promedio();

        Assert.Empty(resultado.Problemas);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.Equal((2007, 8), (resultado.Detalle[0].Mes.Anio, resultado.Detalle[0].Mes.Mes));
        Assert.Equal(0m, resultado.DiferenciaDeSuma);
        Assert.True(resultado.CoincideConAnses);
        Assert.Contains(resultado.Explicacion, l => l.Contains("Queda afuera: 07/2007.", StringComparison.Ordinal));
    }

    // R022, criterios 1 y 7: 212 meses de autónomo, todos antes de 02/1994 y sin simultáneos. La sumatoria coincide; el
    // promedio da 3.276,64 exacto y el detalle imprime un centavo menos (pregunta R009-15). Se documenta, no se ajusta.
    [Fact]
    public void Promedio_Autonomos_SumatoriaCoincideYElImpresoEsUnCentavoMenos()
    {
        var autonomos = Promedio().Autonomos!;

        Assert.Equal(212, autonomos.Meses);
        Assert.Equal(0, autonomos.MesesSimultaneos);
        Assert.Equal(0m, autonomos.DiferenciaDeSuma);
        Assert.Equal(3_276.64m, autonomos.Promedio);
        Assert.Equal(0.01m, autonomos.DiferenciaDePromedio);
    }

    // R007, criterio 13: con el Haber Rel. Dep. impreso (truncado) la PC y la PAP coinciden al centavo con lo liquidado.
    // Con el promedio de dependencia redondeado (20.364,20, como el informe de referencia) la PAP daría 5.192,87.
    [Fact]
    public void ControlDelDetalle_PcYPap_CoincidenAlCentavo()
    {
        var detalle = new DetalleDelBeneficio(
            new DateOnly(2017, 9, 5),
            HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(0, 10), Autonomos = new AniosYMeses(17, 8) },
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(17, 6) },
            PromedioDependencia: HaberRelDepAnses,
            PromedioAutonomos: HaberAutonomosAnses)
        {
            SumatoriaDependencia = SumatoriaDependenciaAnses,
            SumatoriaAutonomos = SumatoriaAutonomosAnses,
            PcLiquidada = 1_092.51m,
            PapLiquidada = 5_192.86m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(0m, resultado.Pc!.Diferencia);
        Assert.Equal(0m, resultado.Pap!.Diferencia);
    }
}
