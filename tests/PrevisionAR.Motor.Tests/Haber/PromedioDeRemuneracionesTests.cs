using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Tests de la ficha R009 (docs/normativa/R009-promedio-de-remuneraciones.md).
/// Los casos se numeran igual que en la ficha; todos son ficticios.
/// </summary>
public class PromedioDeRemuneracionesTests
{
    /// <summary>Meses consecutivos desde 01/2016 (120 meses llegan a 12/2025), todos con la misma remuneración y coeficiente.</summary>
    private static List<RemuneracionMensual> Meses(int cantidad, decimal remuneracion, decimal coeficiente)
    {
        var inicio = new DateOnly(2016, 1, 1);
        return Enumerable.Range(0, cantidad)
            .Select(i => inicio.AddMonths(i))
            .Select(f => new RemuneracionMensual(f.Year, f.Month, remuneracion, coeficiente))
            .ToList();
    }

    private static DatosDelPromedio Caso1() => new(Meses(120, 1_000m, 1.5m));

    // Caso 1 — Criterio 1.
    [Fact]
    public void Calcular_120MesesIguales_PromedioEsRemuneracionPorCoeficiente()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1());

        Assert.Equal(1_500.00m, resultado.Promedio);
        Assert.Empty(resultado.Problemas);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.All(resultado.Detalle, m => Assert.Equal(1_500m, m.Computada));
    }

    // Caso 2 — Criterio 2.
    [Fact]
    public void Calcular_PromedioConMasDeDosDecimales_Trunca()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(120, 100m, 1.23456m)));

        Assert.Equal(123.456m, resultado.Detalle[0].Actualizada);
        Assert.Equal(123.45m, resultado.Promedio);
    }

    // Caso 3 — Criterio 3.
    [Fact]
    public void Calcular_ActualizadaSuperaElTope_TomaElTopeYLoMarca()
    {
        var meses = Meses(60, 1_000m, 3m).Concat(Meses(120, 1_000m, 1m).Skip(60)).ToList();

        var conTope = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses) { Tope = 2_500m });
        var sinTope = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(1_750.00m, conTope.Promedio);
        Assert.Equal(60, conTope.Detalle.Count(m => m.TopeAplicado));
        Assert.All(conTope.Detalle.Where(m => m.TopeAplicado), m => Assert.Equal(2_500m, m.Computada));
        Assert.Equal(2_000.00m, sinTope.Promedio);
        Assert.DoesNotContain(sinTope.Detalle, m => m.TopeAplicado);
    }

    // Caso 4 — Criterio 4.
    [Fact]
    public void Calcular_119Meses_SinPromedioYDiceCuantosFaltan()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(119, 1_000m, 1.5m)));

        Assert.Null(resultado.Promedio);
        var problema = Assert.Single(resultado.Problemas);
        Assert.Equal("Falta 1 mes para llegar a 120 (pregunta R005-P4: con menos de 120 meses no se supone cómo divide ANSES).", problema);
    }

    [Fact]
    public void Calcular_100Meses_DiceFaltanEnPlural()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(100, 1_000m, 1.5m)));

        Assert.StartsWith("Faltan 20 meses para llegar a 120", Assert.Single(resultado.Problemas), StringComparison.Ordinal);
    }

    // Caso 5 — Criterio 5.
    [Fact]
    public void Calcular_121Meses_UsaLos120MasRecientes()
    {
        var meses = Meses(121, 1_000m, 1.5m);
        meses[0] = meses[0] with { Remuneracion = 9_000m }; // el mes más viejo no entra: si entrara, el promedio subiría

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Empty(resultado.Problemas);
        Assert.Equal(1_500.00m, resultado.Promedio);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.DoesNotContain(resultado.Detalle, m => (m.Mes.Anio, m.Mes.Mes) == (meses[0].Anio, meses[0].Mes));
        Assert.Contains(resultado.Explicacion, l => l.StartsWith($"Se cargaron 121 meses: se usan los 120 más recientes", StringComparison.Ordinal)
            && l.Contains($"Queda afuera: {meses[0].Mes:00}/{meses[0].Anio}.", StringComparison.Ordinal));
    }

    // Caso 6 — Criterios 4 y 5: un mes cargado dos veces ya no es un error (es pluriempleo), pero cuenta como un solo mes.
    [Fact]
    public void Calcular_MesConDosLineasY119Meses_FaltaUnMes()
    {
        var meses = Meses(119, 1_000m, 1.5m);
        meses.Add(new RemuneracionMensual(2020, 3, 1_000m, 1.5m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.StartsWith("Falta 1 mes para llegar a 120", Assert.Single(resultado.Problemas), StringComparison.Ordinal);
    }

    // Caso 7 — Criterio 6.
    [Fact]
    public void Calcular_CoeficienteCero_SinPromedioYMarcaElMes()
    {
        var meses = Meses(120, 1_000m, 1.5m);
        var indice = meses.FindIndex(m => m.Anio == 2018 && m.Mes == 5);
        meses[indice] = meses[indice] with { Coeficiente = 0m };

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Equal("05/2018: el coeficiente tiene que ser mayor que cero.", Assert.Single(resultado.Problemas));
    }

    // Criterio 6.
    [Fact]
    public void Calcular_RemuneracionNegativa_SinPromedioYMarcaElMes()
    {
        var meses = Meses(120, 1_000m, 1.5m);
        meses[0] = meses[0] with { Remuneracion = -1m };

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Equal("01/2016: la remuneración tiene que ser mayor que cero.", Assert.Single(resultado.Problemas));
    }

    [Fact]
    public void Calcular_MesFueraDeRango_SinPromedio()
    {
        var meses = Meses(120, 1_000m, 1.5m);
        meses[0] = meses[0] with { Mes = 13 };

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Contains("El mes 13/2016 no existe.", resultado.Problemas);
    }

    [Fact]
    public void Calcular_TopeCeroONegativo_SinPromedio()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Tope = 0m });

        Assert.Null(resultado.Promedio);
        Assert.Contains("El tope tiene que ser mayor que cero.", resultado.Problemas);
    }

    // Caso 8 — Criterio 7.
    [Fact]
    public void Calcular_ConPromedioDeAnses_InformaLaDiferencia()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { PromedioAnses = 1_499.99m });

        Assert.Equal(0.01m, resultado.Diferencia);
        Assert.False(resultado.CoincideConAnses);
        Assert.Equal("Promedio de ANSES: $ 1.499,99. Diferencia: +$ 0,01 (programa menos ANSES).", resultado.ComparacionConAnses);
        Assert.Contains(resultado.ComparacionConAnses, resultado.Explicacion);
    }

    [Fact]
    public void Calcular_ProgramaDaMenosQueAnses_DiferenciaConSignoMenos()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { PromedioAnses = 1_500.25m });

        Assert.Equal("Promedio de ANSES: $ 1.500,25. Diferencia: −$ 0,25 (programa menos ANSES).", resultado.ComparacionConAnses);
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(2101)]
    public void Calcular_AnioFueraDeRango_LoInforma(int anio)
    {
        var meses = Caso1().Meses.ToList();
        meses[0] = meses[0] with { Anio = anio };

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Contains($"{meses[0].MesYAnio}: el año tiene que estar entre 1900 y 2100.", resultado.Problemas);
    }

    // Caso 9 — Criterio 7.
    [Fact]
    public void Calcular_PromedioIgualAlDeAnses_CoincideAlCentavo()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { PromedioAnses = 1_500.00m });

        Assert.Equal(0m, resultado.Diferencia);
        Assert.True(resultado.CoincideConAnses);
        Assert.Contains("Coincide al centavo con ANSES.", resultado.Explicacion);
    }

    [Fact]
    public void Calcular_SinPromedioDeAnses_NoHayDiferencia()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1());

        Assert.Null(resultado.Diferencia);
        Assert.False(resultado.CoincideConAnses);
        Assert.Null(resultado.ComparacionConAnses);
    }

    // Criterio 8.
    [Fact]
    public void Calcular_CualquierResultado_IndicaLaRegla()
    {
        Assert.Equal("R009", PromedioDeRemuneraciones.Calcular(Caso1()).Regla);
        Assert.Equal("R009", PromedioDeRemuneraciones.Calcular(new DatosDelPromedio([])).Regla);
    }

    [Fact]
    public void Calcular_Explicacion_CitaLasNormasDeCadaPaso()
    {
        var explicacion = string.Join(" ", PromedioDeRemuneraciones.Calcular(Caso1() with { Tope = 2_000m }).Explicacion);

        Assert.Contains("Ley 24.241, art. 24 inc. a)", explicacion, StringComparison.Ordinal);
        Assert.Contains("Decreto 679/95", explicacion, StringComparison.Ordinal);
        Assert.Contains("Res. SSS 3/2021, art. 4, ap. 4", explicacion, StringComparison.Ordinal);
        Assert.Contains("aguinaldo", explicacion, StringComparison.Ordinal);
    }

    // Caso 10 — Criterio 9.
    [Fact]
    public void Calcular_ImporteActualizadoDelPrpa_LoUsaTalCualYDeduceElCoeficiente()
    {
        var meses = Meses(120, 1_000m, 1m)
            .Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 1_000m, 1_234.5678m))
            .ToList();

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(1_234.56m, resultado.Promedio);
        Assert.All(resultado.Detalle, m => Assert.Equal(1_234.5678m, m.Actualizada));
        Assert.Equal(1.2345678m, resultado.Detalle[0].Mes.Coeficiente);
        Assert.Contains(resultado.Explicacion, l => l.Contains("importe actualizado que informa ANSES en el PRPA", StringComparison.Ordinal));
    }

    // Criterio 9: si el coeficiente deducido no es exacto, igual manda la actualizada informada.
    [Fact]
    public void Calcular_CoeficienteDeducidoPeriodico_SumaLaActualizadaInformada()
    {
        var meses = Meses(120, 1m, 1m)
            .Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 3m, 1m))
            .ToList();

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(120m, resultado.Suma);
        Assert.Equal(1.00m, resultado.Promedio);
    }

    // Criterio 6.
    [Fact]
    public void Calcular_ImporteActualizadoCero_LoMarca()
    {
        var meses = Meses(120, 1m, 1m)
            .Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 1_000m, 1_200m))
            .ToList();
        meses[0] = RemuneracionMensual.DelPrpa(2016, 1, 1_000m, 0m);

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Contains("01/2016: el importe actualizado tiene que ser mayor que cero.", resultado.Problemas);
    }

    // Caso 11 — Criterio 10.
    [Fact]
    public void Calcular_SumatoriaDeAnsesIgual_LaSumaCoincide()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAnses = 180_000.00m });

        Assert.Equal(180_000m, resultado.Suma);
        Assert.Equal(0m, resultado.DiferenciaDeSuma);
        Assert.Contains("La suma coincide con la sumatoria de ANSES.", resultado.Explicacion);
    }

    // Caso 12 — Criterio 10.
    [Fact]
    public void Calcular_SumatoriaDeAnsesDistinta_InformaLaDiferenciaDeLaSuma()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAnses = 179_000.00m });

        Assert.Equal(1_000m, resultado.DiferenciaDeSuma);
        Assert.Equal(
            "Sumatoria de ANSES: $ 179.000,00. Diferencia de la suma: +$ 1.000,00 (programa menos ANSES): revise los meses cargados.",
            resultado.ComparacionDeSuma);
    }

    [Fact]
    public void Calcular_SinSumatoriaDeAnses_NoComparaLaSuma()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1());

        Assert.Null(resultado.DiferenciaDeSuma);
        Assert.Null(resultado.ComparacionDeSuma);
    }

    // Criterio 10.
    [Fact]
    public void Calcular_SumatoriaDeAnsesCero_EsUnProblema()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAnses = 0m });

        Assert.Contains("La sumatoria de ANSES tiene que ser mayor que cero.", resultado.Problemas);
    }

    // Criterio 6: con original cero no hay división por cero; se marca solo la remuneración.
    [Fact]
    public void Calcular_DelPrpaConOriginalCero_SoloMarcaLaRemuneracion()
    {
        var meses = Meses(120, 1m, 1m)
            .Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 1_000m, 1_200m))
            .ToList();
        meses[0] = RemuneracionMensual.DelPrpa(2016, 1, 0m, 1_200m);

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(["01/2016: la remuneración tiene que ser mayor que cero."], resultado.Problemas);
    }

    // Criterio 9: meses del PRPA y meses con coeficiente en el mismo cálculo.
    [Fact]
    public void Calcular_MezclaDePrpaYCoeficiente_UsaCadaUnoYLoExplica()
    {
        var meses = Meses(120, 1_000m, 1.5m);
        for (var i = 0; i < 60; i++)
        {
            meses[i] = RemuneracionMensual.DelPrpa(meses[i].Anio, meses[i].Mes, 1_000m, 2_500m);
        }

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(2_000.00m, resultado.Promedio);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("En 60 remuneraciones se usa el importe actualizado del PRPA", StringComparison.Ordinal));
    }

    // Criterio 3 con el importe del PRPA: el tope se aplica igual sobre la actualizada informada.
    [Fact]
    public void Calcular_TopeSobreActualizadaInformada_TomaElTope()
    {
        var meses = Meses(120, 1m, 1m)
            .Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 1_000m, 3_000m))
            .ToList();

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses) { Tope = 2_500m });

        Assert.Equal(2_500.00m, resultado.Promedio);
        Assert.All(resultado.Detalle, m => Assert.True(m.TopeAplicado));
    }

    // Criterio 10: si la suma coincide y el promedio no, la diferencia está en la división.
    [Fact]
    public void Calcular_SumaCoincidePeroPromedioNo_ApuntaALaDivision()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAnses = 180_000m, PromedioAnses = 1_499.99m });

        Assert.Equal(
            "La suma coincide con la sumatoria de ANSES: la diferencia del promedio está en la división o el truncado.",
            resultado.ComparacionDeSuma);
    }

    // Caso 13 — Criterios 11 y 12.
    [Fact]
    public void Calcular_DosRemuneracionesEnUnMes_LasSumaYCuentaUnMes()
    {
        var meses = Meses(120, 1_000m, 1m);
        meses.Add(new RemuneracionMensual(2020, 3, 500m, 1m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Empty(resultado.Problemas);
        Assert.Equal(1_004.16m, resultado.Promedio);
        Assert.Equal(120, resultado.Detalle.Count);
        var marzo = Assert.Single(resultado.Detalle, m => m.Mes.Anio == 2020 && m.Mes.Mes == 3);
        Assert.Equal(1_500m, marzo.Actualizada);
        Assert.Equal(1_500m, marzo.Mes.Remuneracion);
        Assert.Equal(2, marzo.Lineas.Count);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("1 mes tiene más de una remuneración (pluriempleo)", StringComparison.Ordinal)
            && l.Contains("ap. 3", StringComparison.Ordinal));
    }

    // Caso 14 — Criterio 11: el tope se aplica a la suma del mes, no a cada remuneración.
    [Fact]
    public void Calcular_DosRemuneracionesQueJuntasPasanElTope_TopeaLaSumaDelMes()
    {
        var meses = Meses(120, 1_000m, 1m);
        meses.Add(new RemuneracionMensual(2020, 3, 500m, 1m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses) { Tope = 1_200m });

        Assert.Equal(1_001.66m, resultado.Promedio);
        var marzo = Assert.Single(resultado.Detalle, m => m.TopeAplicado);
        Assert.Equal(1_200m, marzo.Computada);
    }

    // Criterio 11: con las dos remuneraciones del PRPA (importes actualizados informados), el mes muestra las sumas.
    [Fact]
    public void Calcular_DosRemuneracionesDelPrpa_ElMesSumaOriginalesYActualizadas()
    {
        var meses = Meses(119, 1_000m, 1m).Select(m => RemuneracionMensual.DelPrpa(m.Anio, m.Mes, 1_000m, 1_000m)).ToList();
        meses.Add(RemuneracionMensual.DelPrpa(2025, 12, 100m, 300m));
        meses.Add(RemuneracionMensual.DelPrpa(2025, 12, 50m, 150m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        var diciembre = resultado.Detalle[^1];
        Assert.Equal(150m, diciembre.Mes.Remuneracion);
        Assert.Equal(450m, diciembre.Mes.ActualizadaInformada);
        Assert.Equal(3m, diciembre.Mes.Coeficiente);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Se usa el importe actualizado que informa ANSES", StringComparison.Ordinal));
    }

    // Caso 15 — Criterio 13.
    [Fact]
    public void Calcular_MesesAnterioresAFebrero1994_NoTienenTope()
    {
        var inicio = new DateOnly(1993, 1, 1);
        var meses = Enumerable.Range(0, 120).Select(i => inicio.AddMonths(i))
            .Select(f => new RemuneracionMensual(f.Year, f.Month, 1_000m, 3m)).ToList();

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses) { Tope = 2_500m });

        Assert.Equal(2_554.16m, resultado.Promedio);
        Assert.Equal(13, resultado.Detalle.Count(m => m.ExentoDelTope));
        Assert.Equal(107, resultado.Detalle.Count(m => m.TopeAplicado));
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("13 meses anteriores a 02/1994 superan el tope", StringComparison.Ordinal));
    }

    // Criterio 11: dos renglones iguales del mismo mes se suman (pueden ser dos empleos) pero se avisa.
    [Fact]
    public void Calcular_DosRenglonesIgualesEnUnMes_LosSumaYAvisa()
    {
        var meses = Enumerable.Range(0, 120).Select(i => new RemuneracionMensual(2016 + (i / 12), (i % 12) + 1, 1_000m, 1m)).ToList();
        meses.Add(new RemuneracionMensual(2020, 3, 1_000m, 1m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(1_008.33m, resultado.Promedio);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Revise 03/2020: tiene dos renglones iguales.", StringComparison.Ordinal));
    }

    // Criterio 11: un mes con una línea con importe del PRPA y otra con coeficiente suma las dos actualizadas.
    [Fact]
    public void Calcular_MesConImporteInformadoYCoeficiente_SumaLasDosActualizadas()
    {
        var meses = Enumerable.Range(0, 120).Select(i => new RemuneracionMensual(2016 + (i / 12), (i % 12) + 1, 1_000m, 1m)).ToList();
        meses.Add(new RemuneracionMensual(2020, 3, 100m, 2m) { ActualizadaInformada = 300m });
        meses.Add(new RemuneracionMensual(2020, 3, 200m, 2m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        var marzo = Assert.Single(resultado.Detalle, m => m.Mes.Anio == 2020 && m.Mes.Mes == 3);
        Assert.Equal(1_700m, marzo.Actualizada); // 1.000 + 300 (informada) + 200 × 2
        Assert.Equal(3, marzo.Lineas.Count);
        Assert.Null(marzo.Mes.ActualizadaInformada);
    }

    // Criterio 5: con varios meses de más quedan afuera los más viejos, con todas sus remuneraciones.
    [Fact]
    public void Calcular_125MesesConPluriempleoEnUnoViejo_DejaAfueraLosCincoMasViejos()
    {
        var meses = Meses(125, 1_000m, 1.5m);
        meses.Add(new RemuneracionMensual(2016, 2, 5_000m, 1m)); // 02/2016 con dos empleos: queda afuera entero

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Equal(1_500.00m, resultado.Promedio);
        Assert.DoesNotContain(resultado.Detalle, m => m.Lineas.Count > 1);
        Assert.Contains(resultado.Explicacion, l => l.Contains("Quedan afuera: 01/2016, 02/2016, 03/2016, 04/2016, 05/2016.", StringComparison.Ordinal));
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Se toman los 120 meses usados, de 06/2016 a 05/2026", StringComparison.Ordinal));
    }

    // Criterio 5: con más de 120 meses y un mes inválido, el problema gana y no hay promedio.
    [Fact]
    public void Calcular_121MesesConUnMesInvalido_SinPromedio()
    {
        var meses = Meses(121, 1_000m, 1.5m);
        meses.Add(new RemuneracionMensual(2020, 13, 1_000m, 1.5m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Contains("El mes 13/2020 no existe.", resultado.Problemas);
    }
}
