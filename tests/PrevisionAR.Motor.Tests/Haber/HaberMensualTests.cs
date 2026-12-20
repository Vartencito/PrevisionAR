using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Haber mensual al pago (ficha R012). Todos los casos son ficticios; CD-001 (datos fuera del repo) está en CasosDoradosTests.</summary>
public class HaberMensualTests
{
    private static ResultadoDelHaberMensual Calcular(decimal pbu, decimal pc, decimal pap, bool zonaAustral = false,
        decimal minimo = 300_000m, decimal maximo = 2_000_000m) =>
        HaberMensual.Calcular(new DatosDelHaberMensual(pbu, pc, pap, minimo, maximo, zonaAustral));

    [Fact]
    public void Calcular_SinTopesNiZonaAustral_EsLaSuma()
    {
        // Caso 1 (Criterio 1)
        var r = Calcular(100_000m, 300_000m, 400_000m);

        Assert.Equal(800_000m, r.HaberPuro);
        Assert.Equal(0m, r.ComplementoAlMinimo);
        Assert.Equal(0m, r.DescuentoTopeMaximo);
        Assert.Equal(800_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_MenorQueElMinimo_LoCompleta()
    {
        // Caso 2 (Criterio 2)
        var r = Calcular(100_000m, 50_000m, 50_000m);

        Assert.Equal(100_000m, r.ComplementoAlMinimo);
        Assert.Equal(300_000m, r.HaberAntesDeObraSocial);
        Assert.Contains(r.Explicacion, p => p.Contains("art. 125", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_SuperaElMaximo_DescuentaElExcedente()
    {
        // Caso 3 (Criterio 5)
        var r = Calcular(100_000m, 900_000m, 1_500_000m);

        Assert.Equal(500_000m, r.DescuentoTopeMaximo);
        Assert.Equal(2_000_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_ZonaAustral_Suma40PorCientoYSubeElMaximo()
    {
        // Caso 4 (Criterios 3 y 4)
        var r = Calcular(100_000m, 300_000m, 400_000m, zonaAustral: true);

        Assert.Equal(320_000m, r.BonificacionZonaAustral);
        Assert.Equal(2_800_000m, r.HaberMaximoAlPago);
        Assert.Equal(1_120_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_ZonaAustralConHaberSobreElMaximo_LaTomaSobreElMaximo()
    {
        // Caso 5 (Criterios 3, 4 y 5)
        var r = Calcular(100_000m, 900_000m, 1_500_000m, zonaAustral: true);

        Assert.Equal(800_000m, r.BonificacionZonaAustral);
        Assert.Equal(500_000m, r.DescuentoTopeMaximo);
        Assert.Equal(2_800_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_Enero2026ConZonaAustralYMaximo_TopeaYSumaLaBonificacionSobreElMaximo()
    {
        // Caso 6: PBU, mínimo y máximo oficiales de 01/2026 (Res. ANSES 381/2025); PC y PAP ficticias que pasan el máximo.
        var r = Calcular(159_788.50m, 787_500.00m, 1_575_000.00m, zonaAustral: true, minimo: 349_299.32m, maximo: 2_350_453.70m);

        Assert.Equal(2_522_288.50m, r.HaberPuro);                // 159.788,50 + 787.500 + 1.575.000
        Assert.Equal(940_181.48m, r.BonificacionZonaAustral);    // 40 % del máximo
        Assert.Equal(171_834.80m, r.DescuentoTopeMaximo);        // 2.522.288,50 − 2.350.453,70
        Assert.Equal(3_290_635.18m, r.HaberAntesDeObraSocial);   // máximo + bonificación
    }

    [Theory]
    [InlineData(-1, 0, 0, 300_000, 2_000_000, "La PBU no puede ser negativa.")]
    [InlineData(0, -1, 0, 300_000, 2_000_000, "La PC no puede ser negativa.")]
    [InlineData(0, 0, -1, 300_000, 2_000_000, "La PAP no puede ser negativa.")]
    [InlineData(0, 0, 0, 0, 2_000_000, "tienen que ser mayores que cero")]
    [InlineData(0, 0, 0, 300_000, 200_000, "no puede ser menor que el mínimo")]
    public void Calcular_DatosImposibles_LosRechaza(int pbu, int pc, int pap, int minimo, int maximo, string mensaje)
    {
        // Caso 7 (Criterio 6)
        var error = Assert.Throws<DatosDelHaberMensualInvalidosException>(() => Calcular(pbu, pc, pap, minimo: minimo, maximo: maximo));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_MinimoYZonaAustral_LaBonificacionIncluyeElComplemento()
    {
        // Caso 8 (Criterio 3)
        var r = Calcular(100_000m, 50_000m, 50_000m, zonaAustral: true);

        Assert.Equal(100_000m, r.ComplementoAlMinimo);
        Assert.Equal(120_000m, r.BonificacionZonaAustral);
        Assert.Equal(420_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_ZonaAustralConMilesimos_TruncaACentavos()
    {
        // Caso 9 (Criterios 3 y 4): 800.000,01 × 0,40 = 320.000,004 y 2.000.000,03 × 1,40 = 2.800.000,042.
        var r = Calcular(100_000.01m, 300_000m, 400_000m, zonaAustral: true, maximo: 2_000_000.03m);

        Assert.Equal(320_000.00m, r.BonificacionZonaAustral);
        Assert.Equal(2_800_000.04m, r.HaberMaximoAlPago);
        Assert.Equal(1_120_000.01m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_MaximoConZonaAustral_LoRedondea()
    {
        // Caso 11 (Criterio 4): 2.000.000,04 × 1,40 = 2.800.000,056 → 2.800.000,06.
        var r = Calcular(0m, 0m, 0m, zonaAustral: true, maximo: 2_000_000.04m);

        Assert.Equal(2_800_000.06m, r.HaberMaximoAlPago);
    }

    [Fact]
    public void Calcular_BordesExactos_SinComplementoNiDescuento()
    {
        // Caso 10 (Criterios 2 y 5): puro igual al mínimo; haber con zona austral igual al máximo al pago.
        var igualAlMinimo = Calcular(100_000m, 100_000m, 100_000m);
        var igualAlMaximo = Calcular(0m, 0m, 2_000_000m, zonaAustral: true);

        Assert.Equal(0m, igualAlMinimo.ComplementoAlMinimo);
        Assert.Equal(0m, igualAlMaximo.DescuentoTopeMaximo);
        Assert.Equal(2_800_000m, igualAlMaximo.HaberAntesDeObraSocial);
        Assert.Contains(igualAlMaximo.Explicacion, p => p.StartsWith("No supera el haber máximo al pago", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_MaximoIgualAlMinimo_SeAcepta()
    {
        // Criterio 6: solo se rechaza un máximo menor que el mínimo.
        var r = Calcular(0m, 0m, 0m, minimo: 300_000m, maximo: 300_000m);

        Assert.Equal(300_000m, r.HaberAntesDeObraSocial);
    }

    [Fact]
    public void Calcular_SinZonaAustral_NoMuestraElTruncado()
    {
        // Criterio 7: el truncado solo se usa con zona austral.
        var r = Calcular(100_000m, 300_000m, 400_000m);

        Assert.DoesNotContain(r.Explicacion, p => p.Contains("P-35", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_Siempre_IndicaLaReglaYExplicaLosPuntosAValidar()
    {
        // Criterio 7
        var r = Calcular(100_000m, 900_000m, 1_500_000m, zonaAustral: true);

        Assert.Equal("R012", r.Regla);
        Assert.Contains(r.Explicacion, p => p.Contains("Ley 19.485", StringComparison.Ordinal) && p.Contains("A VALIDAR", StringComparison.Ordinal));
        Assert.Contains(r.Explicacion, p => p.Contains("Ley 24.463, art. 9, inc. 3", StringComparison.Ordinal));
        Assert.Contains(r.Explicacion, p => p.Contains("REA-10", StringComparison.Ordinal));
    }

    private static ResultadoDelHaberMensual CalcularSinMaximo(decimal pbu, decimal pc, decimal pap, bool zonaAustral,
        decimal minimo = 300_000m, decimal maximo = 2_000_000m) =>
        HaberMensual.Calcular(new DatosDelHaberMensual(pbu, pc, pap, minimo, maximo, zonaAustral) { AplicarHaberMaximo = false });

    [Fact]
    public void Calcular_SinElHaberMaximo_NoDescuentaYLaZonaAustralNoTieneLimite()
    {
        // Caso 12 (Criterio 8)
        var conZona = CalcularSinMaximo(100_000m, 900_000m, 1_500_000m, zonaAustral: true);
        var sinZona = CalcularSinMaximo(100_000m, 900_000m, 1_500_000m, zonaAustral: false);

        Assert.Equal(1_000_000m, conZona.BonificacionZonaAustral);
        Assert.Equal(2_800_000m, conZona.HaberMaximoAlPago);
        Assert.Equal(0m, conZona.DescuentoTopeMaximo);
        Assert.Equal(3_500_000m, conZona.HaberAntesDeObraSocial);
        Assert.Contains(conZona.Explicacion, p => p.StartsWith("El abogado eligió no aplicar el haber máximo", StringComparison.Ordinal));
        Assert.Equal(2_500_000m, sinZona.HaberAntesDeObraSocial);
        Assert.Equal(0m, sinZona.DescuentoTopeMaximo);
    }

    [Fact]
    public void Calcular_HaberReclamadoSinMaximo_TruncaLosCentavosDeLaBonificacion()
    {
        // Caso 13 (Criterio 8): la bonificación de 40 % da 1.089.915,456 y se trunca (P-35); redondeando daría ,46.
        var r = CalcularSinMaximo(159_788.50m, 855_000.00m, 1_710_000.14m, zonaAustral: true, minimo: 349_299.32m, maximo: 2_350_453.70m);

        Assert.Equal(2_724_788.64m, r.HaberPuro);
        Assert.Equal(1_089_915.45m, r.BonificacionZonaAustral);
        Assert.Equal(3_814_704.09m, r.HaberAntesDeObraSocial);
    }
}
