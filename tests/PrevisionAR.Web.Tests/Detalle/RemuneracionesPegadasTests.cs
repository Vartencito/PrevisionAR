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
    [InlineData("125.000", "125000")]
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
    [InlineData("")]
    public void Importe_TextoQueNoEsUnNumero_EsNulo(string texto)
    {
        Assert.Null(RemuneracionesPegadas.Importe(texto));
    }

    [Fact]
    public void Leer_TextoNulo_SinMeses()
    {
        var leidas = RemuneracionesPegadas.Leer(null);

        Assert.Empty(leidas.Meses);
        Assert.Empty(leidas.NoLeidas);
    }
}
