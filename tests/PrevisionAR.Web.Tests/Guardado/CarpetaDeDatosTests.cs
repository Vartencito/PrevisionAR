using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>Dónde queda la base de casos (ADR 0012, decisión 4).</summary>
public class CarpetaDeDatosTests
{
    private static readonly string Local = Path.Combine(Path.GetTempPath(), "local-ficticio");

    [Fact]
    public void RutaDeLaBase_PorDefecto_QuedaEnPrevisionARDentroDeLaCarpetaLocal()
    {
        var ruta = CarpetaDeDatos.RutaDeLaBase(null, Local, esDesarrollo: false);

        Assert.Equal(Path.GetFullPath(Path.Combine(Local, "PrevisionAR", "casos.db")), ruta);
    }

    [Fact]
    public void RutaDeLaBase_EnDesarrollo_UsaOtroArchivo()
    {
        Assert.EndsWith("casos-desarrollo.db", CarpetaDeDatos.RutaDeLaBase(null, Local, esDesarrollo: true), StringComparison.Ordinal);
    }

    [Fact]
    public void RutaDeLaBase_ConCarpetaConfigurada_LaUsa()
    {
        var otra = Path.Combine(Path.GetTempPath(), "portatil-ficticio");

        Assert.Equal(Path.GetFullPath(Path.Combine(otra, "casos.db")), CarpetaDeDatos.RutaDeLaBase(otra, Local, esDesarrollo: false));
    }

    [Fact]
    public void RutaDeLaBase_PorDefecto_NoQuedaDentroDeLaCarpetaDelPrograma()
    {
        // La carpeta del programa del instalador (ADR 0013) es %LOCALAPPDATA%\Programs\PrevisionAR: otra carpeta.
        var programa = Path.Combine(Local, "Programs", "PrevisionAR");

        Assert.False(CarpetaDeDatos.EstaDentroDe(CarpetaDeDatos.RutaDeLaBase(null, Local, esDesarrollo: false), programa));
    }

    [Fact]
    public void EstaDentroDe_RutaDentroDelPrograma_EsVerdadero()
    {
        var programa = Path.Combine(Local, "Programs", "PrevisionAR");

        Assert.True(CarpetaDeDatos.EstaDentroDe(Path.Combine(programa, "datos", "casos.db"), programa));
    }

    [Fact]
    public void EstaDentroDe_CarpetaHermanaConElMismoPrefijo_EsFalso()
    {
        var programa = Path.Combine(Local, "PrevisionAR");

        Assert.False(CarpetaDeDatos.EstaDentroDe(Path.Combine(Local, "PrevisionAR2", "casos.db"), programa));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RutaDeLaBase_CarpetaConfiguradaVacia_UsaLaDeSiempre(string configurada)
    {
        Assert.Equal(CarpetaDeDatos.RutaDeLaBase(null, Local, esDesarrollo: false), CarpetaDeDatos.RutaDeLaBase(configurada, Local, esDesarrollo: false));
    }
}
