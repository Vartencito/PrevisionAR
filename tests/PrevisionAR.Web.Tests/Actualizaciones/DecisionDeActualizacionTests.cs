using PrevisionAR.Web.Actualizaciones;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>ADR 0015, decisiones 2 y 3: cuándo se consulta y qué versión se toma.</summary>
public class DecisionDeActualizacionTests
{
    private static readonly VersionPublicada Actual = new(0, 4, 1);

    [Theory]
    [InlineData(ModoDeEjecucion.Desarrollo, "0.4.1", true)]
    [InlineData(ModoDeEjecucion.Zip, "0.4.1", true)]
    [InlineData(ModoDeEjecucion.Zip, "0.4.1", false)]
    [InlineData(ModoDeEjecucion.Instalado, "0.4.1", false)]
    [InlineData(ModoDeEjecucion.Instalado, "0.0.0-prueba.12", true)]
    [InlineData(ModoDeEjecucion.Instalado, "desconocida", true)]
    public void AntesDeConsultar_SinTodasLasCondiciones_NoConsulta(ModoDeEjecucion modo, string version, bool activadas)
    {
        Assert.IsType<DecisionDeActualizacion.NoConsultar>(DecisionDeActualizacion.AntesDeConsultar(modo, version, activadas));
    }

    [Fact]
    public void AntesDeConsultar_InstaladoConVersionPublicadaYActivadas_Consulta()
    {
        var decision = DecisionDeActualizacion.AntesDeConsultar(ModoDeEjecucion.Instalado, "0.4.1", activadas: true);

        Assert.Equal(new DecisionDeActualizacion.Consultar(Actual), decision);
    }

    [Fact]
    public void ConVersiones_VariasMayores_EligeLaMayorValida()
    {
        var decision = DecisionDeActualizacion.ConVersiones(Actual, [Completa("v0.4.2"), Completa("v0.5.0"), Completa("v0.4.3")]);

        var descargar = Assert.IsType<DecisionDeActualizacion.Descargar>(decision);
        Assert.Equal(new VersionPublicada(0, 5, 0), descargar.Version);
        Assert.Equal("PrevisionAR-v0.5.0-instalador-windows.exe", descargar.Instalador.Nombre);
        Assert.Equal(HuellasPublicadas.NombreDelArchivo, descargar.Huellas.Nombre);
    }

    [Fact]
    public void ConVersiones_SoloIgualesOMenores_SinNovedades()
    {
        var decision = DecisionDeActualizacion.ConVersiones(Actual, [Completa("v0.4.1"), Completa("v0.4.0"), Completa("v0.3.9")]);

        Assert.IsType<DecisionDeActualizacion.SinNovedades>(decision);
    }

    [Fact]
    public void ConVersiones_MayorConSufijo_LaSalta()
    {
        var decision = DecisionDeActualizacion.ConVersiones(Actual, [Completa("v0.5.0-rc.1"), Completa("v0.4.2")]);

        Assert.Equal(new VersionPublicada(0, 4, 2), Assert.IsType<DecisionDeActualizacion.Descargar>(decision).Version);
    }

    [Fact]
    public void ConVersiones_EtiquetaSinV_LaSalta()
    {
        Assert.IsType<DecisionDeActualizacion.SinNovedades>(DecisionDeActualizacion.ConVersiones(Actual, [Completa("0.5.0", etiqueta: "0.5.0")]));
    }

    [Fact]
    public void ConVersiones_MayorSinInstaladorOSinHuellas_LaSaltaYTomaLaSiguiente()
    {
        var sinInstalador = new VersionEnGitHub("v0.6.0", [Archivo(HuellasPublicadas.NombreDelArchivo)]);
        var sinHuellas = new VersionEnGitHub("v0.5.0", [Archivo("PrevisionAR-v0.5.0-instalador-windows.exe")]);

        var decision = DecisionDeActualizacion.ConVersiones(Actual, [sinInstalador, sinHuellas, Completa("v0.4.2")]);

        Assert.Equal(new VersionPublicada(0, 4, 2), Assert.IsType<DecisionDeActualizacion.Descargar>(decision).Version);
    }

    [Fact]
    public void ConVersiones_InstaladorDeOtraVersion_NoLoToma()
    {
        var mezclada = new VersionEnGitHub("v0.5.0", [Archivo("PrevisionAR-v0.4.9-instalador-windows.exe"), Archivo(HuellasPublicadas.NombreDelArchivo)]);

        Assert.IsType<DecisionDeActualizacion.SinNovedades>(DecisionDeActualizacion.ConVersiones(Actual, [mezclada]));
    }

    [Fact]
    public void ConVersiones_MayorIncompletaYMenorCompleta_NuncaBajaDeVersion()
    {
        var sinInstalador = new VersionEnGitHub("v0.6.0", [Archivo(HuellasPublicadas.NombreDelArchivo)]);

        Assert.IsType<DecisionDeActualizacion.SinNovedades>(DecisionDeActualizacion.ConVersiones(Actual, [sinInstalador, Completa("v0.4.0")]));
    }

    [Fact]
    public void ConVersiones_InstaladorRepetidoEnLaMismaVersion_LaSalta()
    {
        var instalador = DecisionDeActualizacion.NombreDelInstalador(new VersionPublicada(0, 5, 0));
        var repetida = new VersionEnGitHub("v0.5.0", [Archivo(instalador), Archivo(instalador), Archivo(HuellasPublicadas.NombreDelArchivo)]);

        Assert.IsType<DecisionDeActualizacion.SinNovedades>(DecisionDeActualizacion.ConVersiones(Actual, [repetida]));
    }

    [Fact]
    public void ConVersiones_SinVersiones_SinNovedades()
    {
        Assert.IsType<DecisionDeActualizacion.SinNovedades>(DecisionDeActualizacion.ConVersiones(Actual, []));
    }

    private static VersionEnGitHub Completa(string version, string? etiqueta = null)
    {
        var nombre = VersionPublicada.TryLeer(version, out var v) ? DecisionDeActualizacion.NombreDelInstalador(v) : "x.exe";
        return new VersionEnGitHub(etiqueta ?? version, [Archivo(nombre), Archivo(HuellasPublicadas.NombreDelArchivo), Archivo("PrevisionAR-windows.zip")]);
    }

    private static ArchivoPublicado Archivo(string nombre) =>
        new(nombre, new Uri($"https://github.com/Vartencito/PrevisionAR/releases/download/x/{nombre}"), 1000);
}
