using PrevisionAR.Web.Actualizaciones;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>ADR 0015, decisión 2: solo el programa instalado (no el .zip ni el desarrollo) busca versiones nuevas.</summary>
public class ModoDeEjecucionTests
{
    private const string Local = @"C:\Users\ana\AppData\Local";

    [Theory]
    [InlineData(@"C:\Users\ana\AppData\Local\Programs\PrevisionAR")]
    [InlineData(@"C:\Users\ana\AppData\Local\Programs\PrevisionAR\")]
    [InlineData(@"c:\users\ANA\appdata\local\programs\previsionar\")]
    public void Detectar_CarpetaDelInstalador_EsInstalado(string carpetaDelPrograma)
    {
        Assert.Equal(ModoDeEjecucion.Instalado, ModosDeEjecucion.Detectar(false, carpetaDelPrograma, Local));
    }

    [Theory]
    [InlineData(@"C:\Users\ana\Descargas\PrevisionAR")]
    [InlineData(@"C:\Users\ana\AppData\Local\Programs\PrevisionAR\otra")]
    [InlineData(@"C:\Users\ana\AppData\Local\PrevisionAR")]
    public void Detectar_OtraCarpeta_EsZip(string carpetaDelPrograma)
    {
        Assert.Equal(ModoDeEjecucion.Zip, ModosDeEjecucion.Detectar(false, carpetaDelPrograma, Local));
    }

    [Fact]
    public void Detectar_Desarrollo_EsDesarrolloAunqueEsteEnLaCarpetaDelInstalador()
    {
        Assert.Equal(ModoDeEjecucion.Desarrollo, ModosDeEjecucion.Detectar(true, @"C:\Users\ana\AppData\Local\Programs\PrevisionAR", Local));
    }
}
