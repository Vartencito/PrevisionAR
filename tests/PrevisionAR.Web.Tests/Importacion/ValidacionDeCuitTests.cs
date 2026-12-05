using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>Dígito verificador de CUIT/CUIL (extraído del importador para el detector del ADR 0016). Números inventados.</summary>
public class ValidacionDeCuitTests
{
    [Theory]
    [InlineData("20123456786", true)]
    [InlineData("30111111118", true)]
    [InlineData("20123456785", false)]
    [InlineData("2012345678", false)]
    [InlineData("2012345678a", false)]
    [InlineData("", false)]
    public void EsValido_Numero_DevuelveSiElVerificadorCoincide(string numero, bool esperado)
    {
        Assert.Equal(esperado, ValidacionDeCuit.EsValido(numero));
    }
}
