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
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        Assert.All(tabla.Where(r => !r.Informativo), r => Assert.True(r.Coincide, r.Dato));
        Assert.Equal("Coincide", Renglon(tabla, "PC").Estado);
    }

    [Fact]
    public void Armar_ConPromedio_SumaLasComputadasYDiceCuantasTienenTope()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var sumatoria = Renglon(tabla, "Sumatoria de remuneraciones");
        Assert.Equal(300_000m, sumatoria.Calculado);
        Assert.Contains("2 remuneraciones", sumatoria.Formula);
        Assert.Contains("(1 con el tope)", sumatoria.Formula);
        Assert.Contains("$ 300.000,00 ÷ 2", Renglon(tabla, "Haber Rel. Dep. (promedio)").Formula);
    }

    [Fact]
    public void Armar_PcYPap_EscribenLaFormulaConLosNumerosDelCaso()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        Assert.StartsWith("1,5 % × 10 años × $ 150.000,00", Renglon(tabla, "PC").Formula);
        Assert.StartsWith("1,5 % × 20 años × $ 150.000,00", Renglon(tabla, "PAP").Formula);
        Assert.Equal("R007", Renglon(tabla, "PC").Ficha);
    }

    [Fact]
    public void Armar_PcDistinta_DiceLaDiferenciaConSigno()
    {
        var liquidacion = Liquidacion with { Pc = 22_486.20m };

        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, liquidacion, Promedio, Control, Haber(117_500m));

        var pc = Renglon(tabla, "PC");
        Assert.False(pc.Coincide);
        Assert.Equal(13.80m, pc.Diferencia);
        Assert.Equal("Difiere en + $ 13,80", pc.Estado);
    }

    [Fact]
    public void Armar_TotalImpreso_EsInformativoYCalculaLaObraSocial()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var total = Renglon(tabla, "Total impreso en el PRPA");
        Assert.True(total.Informativo);
        Assert.Equal("Solo informativo", total.Estado);
        Assert.Contains("$ 7.050,00", total.Formula);
        Assert.Contains("6 %", total.Formula);
        Assert.Equal(117_500m, Renglon(tabla, "Haber antes de obra social").Leido);
    }

    [Fact]
    public void Armar_SinLiquidacionNiCalculos_DiceQueFaltaCadaParte()
    {
        var tabla = ComparacionConElPrpa.Armar(null, null, null, null, null, null);

        Assert.All(tabla.Where(r => !r.Informativo), r => Assert.Equal("No se leyó del PRPA", r.Estado));
        Assert.Equal("Sin calcular", ComparacionConElPrpa.Armar(300_000m, null, null, null, null, null)[0].Estado);
    }

    [Fact]
    public void Armar_LiquidacionSinZonaAustral_LaComparaComoCero()
    {
        var tabla = ComparacionConElPrpa.Armar(300_000m, 150_000m, Liquidacion, Promedio, Control, Haber(117_500m));

        var zona = Renglon(tabla, "Zona austral");
        Assert.Equal(0m, zona.Leido);
        Assert.True(zona.Coincide);
    }
}
