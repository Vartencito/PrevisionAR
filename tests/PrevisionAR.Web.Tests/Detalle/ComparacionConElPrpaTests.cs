using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Tabla "Lo que dice el PRPA y lo que calcula el programa" (ADR 0027). Datos ficticios.</summary>
public class ComparacionConElPrpaTests
{
    // Dos meses ficticios: 100.000 + 200.000 = 300.000; promedio 150.000.
    private static readonly ResultadoDelPromedio Promedio = new(
        150_000m, 150_000m,
        [
            new MesActualizado(new RemuneracionMensual(2020, 1, 100_000m, 1m), 100_000m, 100_000m, false),
            new MesActualizado(new RemuneracionMensual(2020, 2, 250_000m, 1m), 250_000m, 200_000m, true),
        ],
        [], []);

    private static readonly ResultadoControlDelDetalle Control = new(
        false, null,
        new PrestacionRecalculada("PC", 120, 10, 10, 150_000m, 22_500m, null, 22_500m, 22_500m, false),
        new PrestacionRecalculada("PAP", 240, 20, 20, 150_000m, 45_000m, null, 45_000m, 45_000m, false),
        []);

    private static HaberAlPagoCalculado Haber(decimal antesDeObraSocial) => new(
        new DatosDelHaberEnEdicion { PrimerMes = new DateOnly(2026, 1, 1), Pbu = 50_000m, ZonaAustral = false },
        new ResultadoDelHaberMensual(117_500m, 0m, 0m, 900_000m, 0m, antesDeObraSocial, []),
        null, null, null);

    private static readonly LiquidacionLeida Liquidacion = new(50_000m, 22_500m, 45_000m, null, null, 110_450m, true, null);

    private static RenglonDeLaComparacion Renglon(IReadOnlyList<RenglonDeLaComparacion> tabla, string dato) =>
        tabla.Single(r => r.Dato == dato);

    [Fact]
    public void Armar_TodoIgualAlPrpa_CoincidenTodosLosComparables()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        Assert.All(tabla.Where(r => r.SinComparar is null), r => Assert.True(r.Coincide, r.Dato));
        Assert.Equal("Coincide", Renglon(tabla, "PC").Estado);
    }

    [Fact]
    public void Armar_ConPromedio_SumaLasComputadasYDiceCuantasTienenTope()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var sumatoria = Renglon(tabla, "Sumatoria de remuneraciones");
        Assert.Equal(300_000m, sumatoria.Calculado);
        Assert.Contains("2 remuneraciones", sumatoria.Formula);
        Assert.Contains("(1 con el tope)", sumatoria.Formula);
        Assert.Contains("$ 300.000,00 ÷ 2", Renglon(tabla, "Haber Rel. Dep. (promedio)").Formula);
    }

    [Fact]
    public void Armar_PcYPap_EscribenLaFormulaConLosNumerosDelCaso()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        Assert.StartsWith("1,5 % × 10 años × $ 150.000,00", Renglon(tabla, "PC").Formula);
        Assert.StartsWith("1,5 % × 20 años × $ 150.000,00", Renglon(tabla, "PAP").Formula);
        Assert.Equal("R007", Renglon(tabla, "PC").Ficha);
    }

    [Fact]
    public void Armar_PcDistinta_DiceLaDiferenciaConSigno()
    {
        var liquidacion = Liquidacion with { Pc = 22_486.20m };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_486.20m, 45_000m, liquidacion, Promedio, Control, Haber(117_500m));

        var pc = Renglon(tabla, "PC");
        Assert.False(pc.Coincide);
        Assert.Equal(13.80m, pc.Diferencia);
        Assert.Equal("Difiere en + $ 13,80", pc.Estado);
    }

    [Fact]
    public void Armar_TotalImpreso_EsInformativoYCalculaLaObraSocial()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var total = Renglon(tabla, "Total impreso en el PRPA");
        Assert.Equal(ComparacionConElPrpa.SoloInformativo, total.Estado);
        Assert.False(total.Coincide);
        Assert.Contains("$ 7.050,00", total.Formula);
        Assert.Contains("6 %", total.Formula);
        Assert.Equal(117_500m, Renglon(tabla, "Haber antes de obra social").Leido);
    }

    [Fact]
    public void Armar_SinLiquidacionNiCalculos_DiceQueFaltaCadaParte()
    {
        var tabla = ComparacionConElPrpa.Armar(null, null, null, null, null, null, null, null);

        Assert.All(tabla.Where(r => r.SinComparar is null), r => Assert.Equal("No se leyó del PRPA", r.Estado));
    }

    [Fact]
    public void Armar_LeidoSinCalculo_DiceSinCalcular()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, null, null, null, null, null, null, null);

        Assert.Equal("Sin calcular", Renglon(tabla, "Sumatoria de remuneraciones").Estado);
    }

    [Fact]
    public void Armar_LiquidacionQueNoCierraSinZonaAustral_NoDiceCoincide()
    {
        var liquidacion = Liquidacion with { CierraConElTotal = false };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, liquidacion, Promedio, Control, Haber(117_500m));

        Assert.Equal(ComparacionConElPrpa.NoCierra, Renglon(tabla, "Zona austral").Estado);
        Assert.False(Renglon(tabla, "Zona austral").Coincide);
        Assert.False(Renglon(tabla, "Descuento por el haber máximo (Ley 24.463)").Coincide);
        Assert.False(Renglon(tabla, "Haber antes de obra social").Coincide);
        Assert.True(Renglon(tabla, "PC").Coincide);
    }

    [Fact]
    public void Armar_PapCompletadaConElTotal_NoDiceCoincide()
    {
        var liquidacion = Liquidacion with { Completado = "PAP" };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, liquidacion, Promedio, Control, Haber(117_500m));

        Assert.Equal(ComparacionConElPrpa.Completado, Renglon(tabla, "PAP").Estado);
        Assert.False(Renglon(tabla, "PAP").Coincide);
        Assert.Equal(ComparacionConElPrpa.Completado, Renglon(tabla, "Haber antes de obra social").Estado);
        Assert.True(Renglon(tabla, "PC").Coincide);
        Assert.DoesNotContain("% del haber", Renglon(tabla, "Total impreso en el PRPA").Formula);
    }

    [Fact]
    public void Armar_PcCorregidaPorElAbogado_ComparaLaDelCampo()
    {
        var liquidacion = Liquidacion with { Pc = 99_999m };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, liquidacion, Promedio, Control, Haber(117_500m));

        Assert.Equal(22_500m, Renglon(tabla, "PC").Leido);
        Assert.True(Renglon(tabla, "PC").Coincide);
    }

    [Fact]
    public void Armar_SumatoriaConDecimalesDeMas_NoRedondeaParaCoincidir()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000.005m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var sumatoria = Renglon(tabla, "Sumatoria de remuneraciones");
        Assert.False(sumatoria.Coincide);
        Assert.Equal(-0.005m, sumatoria.Diferencia);
    }

    [Fact]
    public void Armar_SumaConMasDeDosDecimales_LaTruncaComoR009YCoincide()
    {
        // Como CD-001: ANSES imprime "…,6400" cuando la suma exacta es "…,6447".
        var promedio = Promedio with
        {
            Detalle =
            [
                new MesActualizado(new RemuneracionMensual(2020, 1, 100_000m, 1m), 100_000.3247m, 100_000.3247m, false),
                new MesActualizado(new RemuneracionMensual(2020, 2, 250_000m, 1m), 250_000m, 200_000.32m, true),
            ],
        };

        var tabla = ComparacionConElPrpa.Armar(300_000.64m, 150_000m, 22_500m, 45_000m, Liquidacion, promedio, Control, Haber(117_500m));

        var sumatoria = Renglon(tabla, "Sumatoria de remuneraciones");
        Assert.Equal(300_000.64m, sumatoria.Calculado);
        Assert.True(sumatoria.Coincide);
    }

    [Fact]
    public void Armar_DescuentoLeidoConSigno_LoComparaSinSigno()
    {
        var liquidacion = Liquidacion with { DescuentoLey24463 = -1_000m, Total = 109_450m };
        var haber = Haber(116_500m) with { PrimerMes = new ResultadoDelHaberMensual(117_500m, 0m, 0m, 116_500m, 1_000m, 116_500m, []) };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, liquidacion, Promedio, Control, haber);

        Assert.True(Renglon(tabla, "Descuento por el haber máximo (Ley 24.463)").Coincide);
        Assert.True(Renglon(tabla, "Haber antes de obra social").Coincide);
    }

    [Fact]
    public void Armar_TotalMayorQueElHaber_NoMuestraDescuentosNegativos()
    {
        var liquidacion = Liquidacion with { Total = 200_000m };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, liquidacion, Promedio, Control, Haber(117_500m));

        Assert.DoesNotContain("$ -", Renglon(tabla, "Total impreso en el PRPA").Formula);
        Assert.DoesNotContain("% del haber", Renglon(tabla, "Total impreso en el PRPA").Formula);
    }

    [Fact]
    public void Armar_LiquidacionSinZonaAustral_LaComparaComoCero()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var zona = Renglon(tabla, "Zona austral");
        Assert.Equal(0m, zona.Leido);
        Assert.True(zona.Coincide);
    }

    [Fact]
    public void Resumen_TodoIgual_DiceQueCoincidenTodos()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var (todo, texto) = ComparacionConElPrpa.Resumen(tabla);

        Assert.True(todo);
        Assert.Equal("Los 8 valores comparados coinciden al centavo con los del PRPA.", texto);
    }

    [Fact]
    public void Resumen_PapCompletadaSinDiferencias_NoPideRevisarDiferenciasPeroSiLoSinVerificar()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_500m, 45_000m, Liquidacion with { Completado = "PAP" }, Promedio, Control, Haber(117_500m));

        var (todo, texto) = ComparacionConElPrpa.Resumen(tabla);

        Assert.False(todo);
        Assert.Equal("Los 6 valores comparados coinciden al centavo con los del PRPA. 2 sin verificar contra el total impreso: revíselos contra el PDF.", texto);
    }

    [Fact]
    public void Resumen_UnaDiferencia_LaCuentaYPideRevisarla()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, 22_486.20m, 45_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var (todo, texto) = ComparacionConElPrpa.Resumen(tabla);

        Assert.False(todo);
        Assert.StartsWith("Coinciden al centavo 7 de 8 valores. 1 difiere:", texto);
    }
}
