using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Lectura de las remuneraciones pegadas para R009 (datos ficticios).</summary>
public class RemuneracionesPegadasTests
{
    [Fact]
    public void Leer_LineasConEspaciosTabsYPuntoYComa_LeeCadaMes()
    {
        var texto = "03/2020 125.000,50 1,234567\n04/2020\t130.000,00\t1,2\n5/2020;1000;2";

        var leidas = RemuneracionesPegadas.Leer(texto);

        Assert.Empty(leidas.NoLeidas);
        Assert.Equal(
            [
                new RemuneracionMensual(2020, 3, 125_000.50m, 1.234567m),
                new RemuneracionMensual(2020, 4, 130_000.00m, 1.2m),
                new RemuneracionMensual(2020, 5, 1_000m, 2m),
            ],
            leidas.Meses);
    }

    [Fact]
    public void Leer_LineasVaciasYFinDeLineaDeWindows_LasIgnora()
    {
        var leidas = RemuneracionesPegadas.Leer("\r\n03/2020 1.000,00 1,5\r\n\r\n");

        Assert.Single(leidas.Meses);
        Assert.Empty(leidas.NoLeidas);
    }

    [Theory]
    [InlineData("Mes Remuneración Coeficiente")]
    [InlineData("03/2020 1.000,00")]
    [InlineData("03/2020 1.000,00 1,5 1.500,00")]
    [InlineData("2020-03 1.000,00 1,5")]
    [InlineData("03/2020 mil 1,5")]
    public void Leer_LineaQueNoEsUnMes_LaInformaConSuNumero(string linea)
    {
        var leidas = RemuneracionesPegadas.Leer("03/2020 1.000,00 1,5\n" + linea);

        Assert.Single(leidas.Meses);
        var aviso = Assert.Single(leidas.NoLeidas);
        Assert.StartsWith($"Línea 2: \"{linea}\"", aviso, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("125.000,50", "125000.50")]
    [InlineData("$ 125.000,50", "125000.50")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("125.000,00", "125000")]
    [InlineData("125,000.50", "125000.50")]
    [InlineData("1,234,567", "1234567")]
    [InlineData("1,1250", "1.1250")]
    [InlineData("1,234567", "1.234567")]
    [InlineData("1.234567", "1.234567")]
    [InlineData("1.5", "1.5")]
    [InlineData("1500", "1500")]
    public void Importe_FormatoArgentinoOConPunto_LoLeeBien(string texto, string esperado)
    {
        Assert.Equal(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), RemuneracionesPegadas.Importe(texto));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1,2,3")]
    [InlineData("1.25.000")]
    [InlineData("1.125")]
    [InlineData("2.500")]
    [InlineData("125,000")]
    [InlineData("")]
    public void Importe_TextoQueNoEsUnNumero_EsNulo(string texto)
    {
        Assert.Null(RemuneracionesPegadas.Importe(texto));
    }

    [Theory]
    [InlineData("1.125")]
    [InlineData("2.500")]
    [InlineData("125,000")]
    public void Leer_NumeroAmbiguo_NoLoLeeYExplicaComoEscribirlo(string importe)
    {
        var leidas = RemuneracionesPegadas.Leer($"03/2020 1.000,00 {importe}\n04/2020 {importe} 1,5");

        Assert.Empty(leidas.Meses);
        Assert.Equal(2, leidas.NoLeidas.Count);
        Assert.All(leidas.NoLeidas, aviso => Assert.Contains($"\"{importe}\" puede leerse de dos maneras", aviso, StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_LineaConSignoPesosSeparado_LaLeeEntera()
    {
        var leidas = RemuneracionesPegadas.Leer("03/2020 $ 125.000,50 1,5\n04/2020 $130.000,00 1,2");

        Assert.Empty(leidas.NoLeidas);
        Assert.Equal(
            [new RemuneracionMensual(2020, 3, 125_000.50m, 1.5m), new RemuneracionMensual(2020, 4, 130_000m, 1.2m)],
            leidas.Meses);
    }

    [Fact]
    public void Leer_TextoNulo_SinMeses()
    {
        var leidas = RemuneracionesPegadas.Leer(null);

        Assert.Empty(leidas.Meses);
        Assert.Empty(leidas.NoLeidas);
    }

    [Fact]
    public void Leer_LineasDelPrpaTalCual_UsaElImporteActualizado()
    {
        var texto = "2015 01.12.2015 31.12.2015 1 PESOS 30000,120000 3000000,1234\n" +
                    "2016   01.01.2016   31.01.2016   1   PESOS   31000,500000   3100000,5000";

        var leidas = RemuneracionesPegadas.Leer(texto);

        Assert.Empty(leidas.NoLeidas);
        Assert.Equal(
            [
                RemuneracionMensual.DelPrpa(2015, 12, 30_000.12m, 3_000_000.1234m),
                RemuneracionMensual.DelPrpa(2016, 1, 31_000.50m, 3_100_000.50m),
            ],
            leidas.Meses);
        Assert.Equal(3_000_000.1234m, leidas.Meses[0].ActualizadaInformada);
    }

    [Theory]
    [InlineData("2016 01.01.2016 29.02.2016 2 PESOS 31000,500000 3100000,5000", "abarca 2 meses")]
    [InlineData("2017 01.01.2016 31.01.2016 1 PESOS 31000,500000 3100000,5000", "no coincide con la fecha desde")]
    [InlineData("2016 01.01.2016 31.01.2016 1 PESOS 31,500 3100000,5000", "puede leerse de dos maneras")]
    public void Leer_LineaDelPrpaConProblema_LoExplica(string linea, string aviso)
    {
        var leidas = RemuneracionesPegadas.Leer(linea);

        Assert.Empty(leidas.Meses);
        Assert.Contains(aviso, Assert.Single(leidas.NoLeidas), StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_MezclaDeLineasDelPrpaYDePlanilla_LeeAmbas()
    {
        var leidas = RemuneracionesPegadas.Leer("2016 01.01.2016 31.01.2016 01 PESOS 100000,000000 1250000,5000\n02/2016 1.000,00 1,5");

        Assert.Empty(leidas.NoLeidas);
        Assert.Equal(
            [RemuneracionMensual.DelPrpa(2016, 1, 100_000m, 1_250_000.50m), new RemuneracionMensual(2016, 2, 1_000m, 1.5m)],
            leidas.Meses);
    }

    [Fact]
    public void Leer_LineaDelPrpaConOtraMoneda_LaLee()
    {
        var leidas = RemuneracionesPegadas.Leer("2016 01.01.2016 31.01.2016 1 $ 100000,000000 1250000,5000");

        Assert.Empty(leidas.NoLeidas);
        Assert.Equal(1_250_000.50m, Assert.Single(leidas.Meses).ActualizadaInformada);
    }

    [Fact]
    public void Leer_LineaQueEmpiezaComoDelPrpaPeroIncompleta_DiceQueParecePrpa()
    {
        var leidas = RemuneracionesPegadas.Leer("2016 01.01.2016 31.01.2016 1 PESOS 100000,000000");

        Assert.Contains("Parece una línea del PRPA pero no se entiende", Assert.Single(leidas.NoLeidas), StringComparison.Ordinal);
    }
}
