using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Movilidad mensual del haber (ficha R013), con una tabla ficticia de 2030. El caso 5 (CD-001) está en Web.Tests.</summary>
public class MovilidadDelHaberTests
{
    private static ValoresDelMes Mes(int mes, decimal movilidad, decimal pbu, int anio = 2030) =>
        new(anio, mes, movilidad, 200_000m, 2_000_000m, pbu, 50_000m, 3_000_000m, $"Res. ficticia {mes}/{anio}", "https://www.argentina.gob.ar/ficticia");

    private static readonly TablaDeValoresMensuales Tabla = new([Mes(1, 0m, 100_000m), Mes(2, 10m, 110_000m), Mes(3, 10m, 121_000m)]);

    private static ResultadoDeMovilidad Calcular(decimal pc, decimal pap, int mesInicial = 1, int mesFinal = 3) =>
        MovilidadDelHaber.Calcular(
            new DatosDeMovilidad(pc, pap, AnioInicial: 2030, MesInicial: mesInicial, AnioFinal: 2030, MesFinal: mesFinal, ZonaAustral: false), Tabla);

    private static readonly TablaDeValoresMensuales TablaQueCruzaElAnio = new(
        [Mes(11, 0m, 100_000m), Mes(12, 10m, 110_000m), Mes(1, 10m, 121_000m, anio: 2031), Mes(2, 10m, 133_100m, anio: 2031)]);

    private static ResultadoDeMovilidad CalcularCruzando(int anioInicial, int mesInicial, int anioFinal, int mesFinal) =>
        MovilidadDelHaber.Calcular(
            new DatosDeMovilidad(100_000m, 0m, AnioInicial: anioInicial, MesInicial: mesInicial, AnioFinal: anioFinal, MesFinal: mesFinal, ZonaAustral: false),
            TablaQueCruzaElAnio);

    [Fact]
    public void Calcular_TresMeses_AplicaElCoeficienteAcumulado()
    {
        // Caso 1 (Criterios 1, 2, 3 y 4)
        var r = Calcular(300_000m, 400_000m);

        Assert.Null(r.Motivo);
        Assert.Equal([1m, 1.1m, 1.21m], r.Meses.Select(m => m.Coeficiente));
        Assert.Equal([300_000m, 330_000m, 363_000m], r.Meses.Select(m => m.Pc));
        Assert.Equal([400_000m, 440_000m, 484_000m], r.Meses.Select(m => m.Pap));
        Assert.Equal([100_000m, 110_000m, 121_000m], r.Meses.Select(m => m.Valores.Pbu));
        Assert.Equal([800_000m, 880_000m, 968_000m], r.Meses.Select(m => m.Haber.HaberAntesDeObraSocial));
    }

    [Fact]
    public void Calcular_Centavos_RedondeaSobreElAcumuladoSinEncadenar()
    {
        // Caso 2 (Criterio 2): 100,05 × 1,21 = 121,0605 → 121,06; encadenado daría 121,07.
        var r = Calcular(100.05m, 0m);

        Assert.Equal(121.06m, r.Meses[2].Pc);
    }

    [Fact]
    public void Calcular_MesFueraDeLaTabla_DevuelveLosAnterioresYElMotivo()
    {
        // Caso 3 (Criterio 5)
        var r = Calcular(300_000m, 400_000m, mesInicial: 2, mesFinal: 5);

        Assert.Equal(["02/2030", "03/2030"], r.Meses.Select(m => m.MesYAnio));
        Assert.Contains("tiene hasta 03/2030", r.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_DeNoviembreAFebrero_CruzaElAnio()
    {
        // Caso 6a (Criterios 1 y 2)
        var r = CalcularCruzando(2030, 11, 2031, 2);

        Assert.Equal(["11/2030", "12/2030", "01/2031", "02/2031"], r.Meses.Select(m => m.MesYAnio));
        Assert.Equal(1.331m, r.Meses[3].Coeficiente);
        Assert.Equal(133_100m, r.Meses[3].Pc);
    }

    [Fact]
    public void Calcular_UnSoloMes_CoeficienteUno()
    {
        // Caso 6b (Criterio 1)
        var r = CalcularCruzando(2030, 12, 2030, 12);

        Assert.Equal(1m, Assert.Single(r.Meses).Coeficiente);
    }

    [Fact]
    public void Calcular_PrimerMesAntesDeLaTabla_NingunMesYElMotivo()
    {
        // Caso 6c (Criterio 5)
        var r = CalcularCruzando(2030, 10, 2030, 12);

        Assert.Empty(r.Meses);
        Assert.Contains("tiene valores desde 11/2030", r.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_MovilidadNegativaEnLaTabla_SeCortaYLoAvisa()
    {
        // Caso 7 (Criterio 8)
        var tabla = new TablaDeValoresMensuales([Mes(1, 0m, 100_000m), Mes(2, -1m, 100_000m)]);

        var r = MovilidadDelHaber.Calcular(
            new DatosDeMovilidad(300_000m, 0m, AnioInicial: 2030, MesInicial: 1, AnioFinal: 2030, MesFinal: 2, ZonaAustral: false), tabla);

        Assert.Single(r.Meses);
        Assert.Contains("no puede bajar el haber", r.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_AnioFueraDeRango_LoRechazaConMensajeClaro()
    {
        // Criterio 6
        var error = Assert.Throws<DatosDelHaberMensualInvalidosException>(() => CalcularCruzando(1800, 1, 2030, 12));

        Assert.StartsWith("El año va de", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(300_000, 3, 1, "anterior al primero")]
    [InlineData(-1, 1, 3, "no pueden ser negativas")]
    public void Calcular_DatosImposibles_LosRechaza(int pc, int mesInicial, int mesFinal, string mensaje)
    {
        // Caso 4 (Criterio 6)
        var error = Assert.Throws<DatosDelHaberMensualInvalidosException>(() => Calcular(pc, 0m, mesInicial, mesFinal));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_Siempre_IndicaLaReglaYLaResolucionDeCadaMes()
    {
        // Criterio 7
        var r = Calcular(300_000m, 400_000m);

        Assert.Equal("R013", r.Regla);
        Assert.Equal("hasta 03/2030 (Res. ficticia 3/2030)", r.VersionDeLaTabla);
        Assert.Equal("Res. ficticia 2/2030", r.Meses[1].Valores.Norma);
    }

    private static readonly decimal[] DescuentosConMaximoBajo = [300_000m, 380_000m, 468_000m];
    private static readonly decimal[] SinDescuentos = [0m, 0m, 0m];

    [Theory]
    [InlineData(true, 500_000, 500_000, 500_000)]
    [InlineData(false, 800_000, 880_000, 968_000)]
    public void Calcular_ConOSinElHaberMaximo_UsaR012ConEsaEleccion(bool aplicarHaberMaximo, int enero, int febrero, int marzo)
    {
        // Caso 8 (Criterio 9): la tabla del caso 1 con máximo 500.000.
        var conMaximoBajo = new TablaDeValoresMensuales(
            [Mes(1, 0m, 100_000m) with { HaberMaximo = 500_000m }, Mes(2, 10m, 110_000m) with { HaberMaximo = 500_000m },
             Mes(3, 10m, 121_000m) with { HaberMaximo = 500_000m }]);
        var datos = new DatosDeMovilidad(300_000m, 400_000m, 2030, 1, 2030, 3, ZonaAustral: false) { AplicarHaberMaximo = aplicarHaberMaximo };

        var r = MovilidadDelHaber.Calcular(datos, conMaximoBajo);

        Assert.Equal(new decimal[] { enero, febrero, marzo }, r.Meses.Select(m => m.Haber.HaberAntesDeObraSocial));
        Assert.Equal(aplicarHaberMaximo ? DescuentosConMaximoBajo : SinDescuentos, r.Meses.Select(m => m.Haber.DescuentoTopeMaximo));
    }
}
