namespace PrevisionAR.Motor.Tests;

/// <summary>Formato fijo de importes en las explicaciones del motor (disparador de docs/arquitectura.md).</summary>
public class FormatoDeTextoTests
{
    [Theory]
    [InlineData("0", "$ 0,00")]
    [InlineData("2.55", "$ 2,55")]
    [InlineData("-2.55", "$ -2,55")]
    [InlineData("1847699.19", "$ 1.847.699,19")]
    [InlineData("1000000", "$ 1.000.000,00")]
    [InlineData("999.999", "$ 1.000,00")]
    public void Pesos_Importe_UsaPuntoDeMilesYComaDecimal(string importe, string esperado)
    {
        Assert.Equal(esperado, FormatoDeTexto.Pesos(decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture)));
    }
}
