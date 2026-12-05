using System.Globalization;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;

namespace PrevisionAR.Web.Tests.Casos;

/// <summary>Fila de la tabla de carga: cuándo cuenta como vacía (la importación saca las filas vacías al agregar).</summary>
public class FilaPeriodoTests
{
    [Fact]
    public void EstaSinCargar_FilaNueva_EsVerdadero()
    {
        Assert.True(new FilaPeriodo().EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_EmpleadorSoloConEspacios_EsVerdadero()
    {
        Assert.True(new FilaPeriodo { Empleador = "   " }.EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_ConEmpleador_EsFalso()
    {
        Assert.False(new FilaPeriodo { Empleador = "FIRMA" }.EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_ConOtroDesde_EsFalso()
    {
        Assert.False(new FilaPeriodo { Desde = DateOnly.Parse("2001-01-01", CultureInfo.InvariantCulture) }.EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_ConHasta_EsFalso()
    {
        Assert.False(new FilaPeriodo { Hasta = DateOnly.Parse("2001-01-01", CultureInfo.InvariantCulture) }.EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_ConOtroTipo_EsFalso()
    {
        var nueva = new FilaPeriodo();
        var otroTipo = nueva.Tipo == TipoDeServicio.Autonomo ? TipoDeServicio.RelacionDeDependencia : TipoDeServicio.Autonomo;

        Assert.False(new FilaPeriodo { Tipo = otroTipo }.EstaSinCargar);
    }

    [Fact]
    public void EstaSinCargar_ConOtroOrigen_EsFalso()
    {
        var nueva = new FilaPeriodo();
        var otroOrigen = nueva.Origen == OrigenDelServicio.SinAportes ? OrigenDelServicio.ConAportes : OrigenDelServicio.SinAportes;

        Assert.False(new FilaPeriodo { Origen = otroOrigen }.EstaSinCargar);
    }
}
