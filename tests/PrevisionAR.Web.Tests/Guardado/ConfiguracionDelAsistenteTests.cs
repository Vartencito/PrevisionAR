using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0017, decisión 5 y PR 4: asistente.json en una carpeta temporal propia de cada test.</summary>
public sealed class ConfiguracionDelAsistenteTests : IDisposable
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
    public void Leer_SinArchivo_ValoresPorDefecto()
    {
        var lectura = new ConfiguracionDelAsistente(_carpeta).Leer();

        Assert.False(lectura.Ilegible);
        Assert.Equal(new Uri("http://127.0.0.1:11434/v1"), lectura.Configuracion.Direccion);
        Assert.Equal("llama3.2:3b", lectura.Configuracion.Modelo);
        Assert.Equal(4096, lectura.Configuracion.VentanaEnTokens);
        Assert.Equal(TimeSpan.FromMinutes(5), lectura.Configuracion.TiempoMaximo);
    }

    [Fact]
    public void GuardarYLeer_IdaYVuelta_MismosValores()
    {
        var configuracion = new ConfiguracionDelAsistente(_carpeta);
        Assert.Null(ConfiguracionDelAsistente.Validar("http://localhost:1234/v1", "qwen2.5:7b", 8192, 10, out var elegida));

        configuracion.Guardar(elegida!);
        var lectura = new ConfiguracionDelAsistente(_carpeta).Leer();

        Assert.False(lectura.Ilegible);
        Assert.Equal(elegida, lectura.Configuracion);
        Assert.False(File.Exists(configuracion.Ruta + ".nuevo"));
    }

    [Fact]
    public void Guardar_NoTocaPreferencias()
    {
        // El instalador reescribe preferencias.json entero: la configuración del asistente vive en otro archivo.
        var preferencias = new PreferenciasDelPrograma(_carpeta);
        preferencias.CambiarActualizacionesAutomaticas(true);
        var configuracion = new ConfiguracionDelAsistente(_carpeta);

        configuracion.Guardar(ConfiguracionDelProveedor.PorDefecto with { Modelo = "otro" });
        File.WriteAllText(preferencias.Ruta, PreferenciasDelPrograma.Texto(false)); // lo que hace el instalador

        Assert.NotEqual(preferencias.Ruta, configuracion.Ruta);
        Assert.Equal("otro", configuracion.Leer().Configuracion.Modelo);
    }

    [Theory]
    [InlineData("esto no es JSON")]
    [InlineData("""{"direccion":"ftp://x","modelo":"m","ventanaEnTokens":4096,"tiempoMaximoEnMinutos":5}""")]
    [InlineData("""{"direccion":"http://127.0.0.1:11434/v1","modelo":"m","ventanaEnTokens":"mucho","tiempoMaximoEnMinutos":5}""")]
    [InlineData("""{"modelo":"m"}""")]
    [InlineData("[]")]
    public void Leer_ArchivoRoto_ValoresPorDefectoSinPisarlo(string contenido)
    {
        Directory.CreateDirectory(_carpeta);
        var configuracion = new ConfiguracionDelAsistente(_carpeta);
        File.WriteAllText(configuracion.Ruta, contenido);

        var lectura = configuracion.Leer();

        Assert.True(lectura.Ilegible);
        Assert.Equal(ConfiguracionDelProveedor.PorDefecto, lectura.Configuracion);
        Assert.Equal(contenido, File.ReadAllText(configuracion.Ruta));
    }

    [Fact]
    public void Ruta_EnDesarrollo_OtroArchivo() =>
        Assert.EndsWith("asistente-desarrollo.json", new ConfiguracionDelAsistente(_carpeta, esDesarrollo: true).Ruta, StringComparison.Ordinal);

    [Theory]
    [InlineData("127.0.0.1:11434", "llama3.2:3b", 4096, 5, "http://")]
    [InlineData("ftp://localhost/v1", "llama3.2:3b", 4096, 5, "http://")]
    [InlineData("http://127.0.0.1:11434/v1", " ", 4096, 5, "modelo")]
    [InlineData("http://127.0.0.1:11434/v1", "llama3.2:3b", 512, 5, "ventana")]
    [InlineData("http://127.0.0.1:11434/v1", "llama3.2:3b", 4096, 0, "tiempo")]
    [InlineData("http://127.0.0.1:11434/v1", "llama3.2:3b", 4096, 61, "tiempo")]
    public void Validar_DatoInvalido_MensajeSinConfiguracion(string direccion, string modelo, int ventana, int minutos, string palabra)
    {
        var error = ConfiguracionDelAsistente.Validar(direccion, modelo, ventana, minutos, out var configuracion);

        Assert.Null(configuracion);
        Assert.Contains(palabra, error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validar_DireccionExterna_SeGuardaPeroElProveedorNoEnvia()
    {
        Assert.Null(ConfiguracionDelAsistente.Validar("http://192.168.0.10:11434/v1", "llama3.2:3b", 4096, 5, out var configuracion));
        using var proveedor = ProveedorCompatibleConOpenAI.Crear(configuracion!);

        Assert.True(proveedor.EsExterno);
    }
}
