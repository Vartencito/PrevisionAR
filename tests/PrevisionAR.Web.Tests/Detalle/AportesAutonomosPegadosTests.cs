using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Renglones del "Detalle de aportes autónomos" del PRPA para la ficha R022. Datos ficticios.</summary>
public class AportesAutonomosPegadosTests
{
    [Fact]
    public void Leer_RenglonesDelPrpa_DevuelveLosPeriodos()
    {
        var leidos = AportesAutonomosPegados.Leer("03-2001 08-2004 B 42 12345,67\r\n\r\n05/2017 10/2019 01 30 23.456,78\n02-2022 06-2022 B' 5 300,00");

        Assert.Empty(leidos.NoLeidas);
        Assert.Equal(
            [
                new PeriodoDeAportesAutonomos(2001, 3, 2004, 8, "B", 42, 12_345.67m),
                new PeriodoDeAportesAutonomos(2017, 5, 2019, 10, "01", 30, 23_456.78m),
                new PeriodoDeAportesAutonomos(2022, 2, 2022, 6, "B'", 5, 300m),
            ],
            leidos.Periodos);
    }

    [Theory]
    [InlineData("03-2001 08-2004 B 42")]
    [InlineData("03-2001 B 42 12345,67")]
    [InlineData("Detalle de aportes autonomos")]
    public void Leer_RenglonIncompleto_LoInformaConSuNumeroDeLinea(string renglon)
    {
        var leidos = AportesAutonomosPegados.Leer("03-2001 08-2004 B 42 12345,67\n" + renglon);

        Assert.Single(leidos.Periodos);
        var aviso = Assert.Single(leidos.NoLeidas);
        Assert.StartsWith("Autónomos, línea 2:", aviso, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_Vacio_SinPeriodosNiAvisos()
    {
        var leidos = AportesAutonomosPegados.Leer(null);

        Assert.Empty(leidos.Periodos);
        Assert.Empty(leidos.NoLeidas);
    }

    [Fact]
    public void EsRenglon_RemuneracionDeDependencia_NoEsDeAutonomos()
    {
        Assert.False(AportesAutonomosPegados.EsRenglon("2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1000000,0000"));
        Assert.True(AportesAutonomosPegados.EsRenglon("  03-2001 08-2004 B 42 12345,67 "));
    }
}
