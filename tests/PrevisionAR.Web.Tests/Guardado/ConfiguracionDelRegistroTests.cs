using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0020: las opciones del registro se guardan en registro.json; sin archivo o ilegible, las de por defecto.</summary>
public sealed class ConfiguracionDelRegistroTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Fact]
    public void Leer_SinArchivo_ActivadoYNoDetallado()
    {
        Assert.Equal(new OpcionesDelRegistro(true, false), new ConfiguracionDelRegistro(_carpeta).Leer());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void GuardarYLeer_IdaYVuelta_MismasOpciones(bool activado, bool detallado)
    {
        new ConfiguracionDelRegistro(_carpeta).Guardar(new OpcionesDelRegistro(activado, detallado));

        Assert.Equal(new OpcionesDelRegistro(activado, detallado), new ConfiguracionDelRegistro(_carpeta).Leer());
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("[]")]
    [InlineData("{\"activado\":\"no\"}")]
    public void Leer_Ilegible_PorDefecto(string contenido)
    {
        var configuracion = new ConfiguracionDelRegistro(_carpeta);
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(configuracion.Ruta, contenido);

        Assert.Equal(OpcionesDelRegistro.PorDefecto, configuracion.Leer());
    }

    [Fact]
    public void Ruta_EnDesarrollo_OtroArchivo()
    {
        Assert.EndsWith("registro-desarrollo.json", new ConfiguracionDelRegistro(_carpeta, esDesarrollo: true).Ruta, StringComparison.Ordinal);
    }
}
