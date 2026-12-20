using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>El formulario del detalle del beneficio (R007) traslada los datos al motor sin cambiarlos.</summary>
public class DetalleEnEdicionTests
{
    [Fact]
    public void ADetalle_FormularioCompleto_TrasladaCadaCampo()
    {
        var edicion = new DetalleEnEdicion
        {
            FechaDeSolicitud = new DateOnly(2025, 8, 15),
            PromedioDependencia = 1_000_000.50m,
            PromedioAutonomos = 300_000m,
            PcLiquidada = 100m,
            PapLiquidada = 200m,
            HaberMinimo = 300m,
        };
        edicion.HastaJunio1994.DependenciaAnios = 10;
        edicion.HastaJunio1994.DependenciaMeses = 3;
        edicion.HastaJunio1994.AutonomosAnios = 2;
        edicion.HastaJunio1994.AutonomosMeses = 1;
        edicion.DesdeJulio1994.SimultaneosAnios = 4;
        edicion.DesdeJulio1994.SimultaneosMeses = 11;

        var detalle = edicion.ADetalle();

        Assert.Equal(new DateOnly(2025, 8, 15), detalle.FechaDeSolicitud);
        Assert.Equal(new TiempoDelDetalle(new AniosYMeses(10, 3), new AniosYMeses(2, 1), AniosYMeses.Cero), detalle.HastaJunio1994);
        Assert.Equal(TiempoDelDetalle.Vacio with { Simultaneos = new AniosYMeses(4, 11) }, detalle.DesdeJulio1994);
        Assert.Equal(1_000_000.50m, detalle.PromedioDependencia);
        Assert.Equal(300_000m, detalle.PromedioAutonomos);
        Assert.Equal(100m, detalle.PcLiquidada);
        Assert.Equal(200m, detalle.PapLiquidada);
        Assert.Equal(300m, detalle.HaberMinimo);
    }

    [Fact]
    public void ADetalle_CamposVacios_TiempoEnCeroEImportesSinInformar()
    {
        var detalle = new DetalleEnEdicion { FechaDeSolicitud = new DateOnly(2025, 8, 15) }.ADetalle();

        Assert.Equal(TiempoDelDetalle.Vacio, detalle.HastaJunio1994);
        Assert.Equal(TiempoDelDetalle.Vacio, detalle.DesdeJulio1994);
        Assert.Null(detalle.PromedioDependencia);
        Assert.Null(detalle.PromedioAutonomos);
        Assert.Null(detalle.PcLiquidada);
        Assert.Null(detalle.PapLiquidada);
        Assert.Null(detalle.HaberMinimo);
    }

    [Fact]
    public void ADetalle_MesesFueraDeRango_LosPasaTalCualParaQueElMotorLosRechace()
    {
        // La Web no corrige datos: el motor valida y explica el error (R007, validación).
        var edicion = new DetalleEnEdicion { FechaDeSolicitud = new DateOnly(2025, 8, 15), PromedioDependencia = 1m };
        edicion.DesdeJulio1994.DependenciaAnios = 1;
        edicion.DesdeJulio1994.DependenciaMeses = 14;

        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(edicion.ADetalle()));
    }
}
