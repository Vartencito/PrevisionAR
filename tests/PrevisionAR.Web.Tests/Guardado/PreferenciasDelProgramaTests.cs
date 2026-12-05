using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0015, decisión 1: preferencias.json; sin una elección registrada, el programa no sale a internet.</summary>
public sealed class PreferenciasDelProgramaTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Theory]
    [InlineData(true, EstadoDeLasActualizaciones.Activadas)]
    [InlineData(false, EstadoDeLasActualizaciones.Desactivadas)]
    public void Cambiar_YVolverALeer_ConservaLaEleccion(bool activadas, EstadoDeLasActualizaciones esperado)
    {
        new PreferenciasDelPrograma(_carpeta).CambiarActualizacionesAutomaticas(activadas);

        var otraLectura = new PreferenciasDelPrograma(_carpeta);
        Assert.Equal(esperado, otraLectura.Leer());
        Assert.Equal(activadas, otraLectura.ActualizacionesAutomaticas());
        Assert.False(File.Exists(otraLectura.Ruta + ".nuevo"));
    }

    [Fact]
    public void Leer_SinArchivo_SinElegirYDesactivadas()
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);

        Assert.Equal(EstadoDeLasActualizaciones.SinElegir, preferencias.Leer());
        Assert.False(preferencias.ActualizacionesAutomaticas());
    }

    [Theory]
    [InlineData("{\"actualizacionesAutomaticas\": tru")]
    [InlineData("{\"actualizacionesAutomaticas\": \"true\"}")]
    [InlineData("{\"otraCosa\": true}")]
    [InlineData("[true]")]
    [InlineData("")]
    public void Leer_ArchivoDanado_IlegibleDesactivadasYElArchivoNoCambia(string contenido)
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(preferencias.Ruta, contenido);

        Assert.Equal(EstadoDeLasActualizaciones.Ilegible, preferencias.Leer());
        Assert.False(preferencias.ActualizacionesAutomaticas());
        Assert.Equal(contenido, File.ReadAllText(preferencias.Ruta));
    }

    [Fact]
    public void Cambiar_TextoEscrito_EsExactamenteElDelInstalador()
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);

        preferencias.CambiarActualizacionesAutomaticas(true);

        Assert.Equal("{\"actualizacionesAutomaticas\": true}", File.ReadAllText(preferencias.Ruta));
        Assert.Equal("{\"actualizacionesAutomaticas\": false}", PreferenciasDelPrograma.Texto(false));
    }

    [Fact]
    public void Ruta_EnDesarrollo_UsaOtroArchivo()
    {
        Assert.EndsWith(PreferenciasDelPrograma.NombreDeDesarrollo, new PreferenciasDelPrograma(_carpeta, esDesarrollo: true).Ruta, StringComparison.Ordinal);
        Assert.EndsWith(PreferenciasDelPrograma.NombreDelArchivo, new PreferenciasDelPrograma(_carpeta).Ruta, StringComparison.Ordinal);
    }
}
