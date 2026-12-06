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
    public void Calcular_121Meses_SinPromedio()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Meses(121, 1_000m, 1.5m)));

        Assert.Null(resultado.Promedio);
        Assert.Equal("Hay 121 meses; el promedio usa 120.", Assert.Single(resultado.Problemas));
    }

    // Caso 6 — Criterio 5.
    [Fact]
    public void Calcular_MesRepetido_SinPromedioYDiceCual()
    {
        var meses = Meses(119, 1_000m, 1.5m);
        meses.Add(new RemuneracionMensual(2020, 3, 1_000m, 1.5m));

        var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

        Assert.Null(resultado.Promedio);
        Assert.Contains("03/2020 está repetido.", resultado.Problemas);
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
        Assert.Contains("Res. SSS 6/2009, art. 14", explicacion, StringComparison.Ordinal);
        Assert.Contains("aguinaldo", explicacion, StringComparison.Ordinal);
    }
}
