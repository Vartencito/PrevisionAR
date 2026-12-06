using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0019: lectura.json en una carpeta temporal propia de cada test.</summary>
public sealed class ConfiguracionDeLecturaTests : IDisposable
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
    public void Leer_SinArchivo_OpcionAPorDefecto()
    {
        var lectura = new ConfiguracionDeLectura(_carpeta).Leer();

        Assert.False(lectura.Ilegible);
        Assert.Equal(LectorElegido.A, lectura.Preferencia.Lector);
        Assert.Equal(string.Empty, lectura.Preferencia.ModeloB);
    }

    [Fact]
    public void GuardarYLeer_IdaYVuelta_MismosValores()
    {
        var configuracion = new ConfiguracionDeLectura(_carpeta);
        var preferencia = new PreferenciaDeLectura(LectorElegido.B, new Uri("http://localhost:11434/v1"), "modelo-ficticio:7b", 12);

        configuracion.Guardar(preferencia);

        Assert.Equal(preferencia, configuracion.Leer().Preferencia);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("{\"lector\":\"Z\",\"direccionB\":\"http://127.0.0.1:11434/v1\",\"modeloB\":\"\",\"minutosPorPaginaB\":10}")]
    [InlineData("{\"lector\":\"B\",\"direccionB\":\"https://nube.example.com/v1\",\"modeloB\":\"m\",\"minutosPorPaginaB\":10}")]
    public void Leer_ArchivoRotoOInvalido_OpcionASinPisarlo(string contenido)
    {
        Directory.CreateDirectory(_carpeta);
        var configuracion = new ConfiguracionDeLectura(_carpeta);
        File.WriteAllText(configuracion.Ruta, contenido);

        var lectura = configuracion.Leer();

        Assert.True(lectura.Ilegible);
        Assert.Equal(LectorElegido.A, lectura.Preferencia.Lector);
        Assert.Equal(contenido, File.ReadAllText(configuracion.Ruta));
    }

    [Fact]
    public void GuardarYLeer_OpcionCompleta_MismosValoresConLaClaveCifrada()
    {
        var configuracion = new ConfiguracionDeLectura(_carpeta);
        var preferencia = PreferenciaDeLectura.PorDefecto with
        {
            Lector = LectorElegido.C,
            DireccionC = new Uri("https://nube.example.com/v1"),
            ModeloC = "vision-ficticio",
            ClaveCifradaC = "Q0lGUkFEQQ==",
            AvisoAceptadoC = true,
        };

        configuracion.Guardar(preferencia);
        var leida = configuracion.Leer();

        Assert.False(leida.Ilegible);
        Assert.Equal(LectorElegido.C, leida.Preferencia.Lector);
        Assert.Equal(preferencia.DireccionC, leida.Preferencia.DireccionC);
        Assert.Equal("Q0lGUkFEQQ==", leida.Preferencia.ClaveCifradaC);
        Assert.True(leida.Preferencia.NubeConfigurada);
    }

    [Fact]
    public void Leer_OpcionCSinAviso_VuelveALaOpcionA()
    {
        Directory.CreateDirectory(_carpeta);
        var configuracion = new ConfiguracionDeLectura(_carpeta);
        File.WriteAllText(configuracion.Ruta,
            "{\"lector\":\"C\",\"direccionB\":\"http://127.0.0.1:11434/v1\",\"modeloB\":\"\",\"minutosPorPaginaB\":10," +
            "\"direccionC\":\"https://nube.example.com/v1\",\"modeloC\":\"m\",\"claveC\":\"x\",\"avisoC\":false}");

        var leida = configuracion.Leer();

        Assert.True(leida.Ilegible);
        Assert.Equal(LectorElegido.A, leida.Preferencia.Lector);
    }

    [Fact]
    public void Leer_ArchivoDeVersionAnteriorSinDatosDeC_SeLeeIgual()
    {
        Directory.CreateDirectory(_carpeta);
        var configuracion = new ConfiguracionDeLectura(_carpeta);
        File.WriteAllText(configuracion.Ruta, "{\"lector\":\"A\",\"direccionB\":\"http://127.0.0.1:11434/v1\",\"modeloB\":\"\",\"minutosPorPaginaB\":10}");

        var leida = configuracion.Leer();

        Assert.False(leida.Ilegible);
        Assert.False(leida.Preferencia.NubeConfigurada);
    }

    [Theory]
    [InlineData("http://nube.example.com/v1", "m", true, true, "https://")]
    [InlineData("https://127.0.0.1/v1", "m", true, true, "opción B")]
    [InlineData("https://nube.example.com/v1", " ", true, true, "modelo")]
    [InlineData("https://nube.example.com/v1", "m", true, false, "clave")]
    [InlineData("https://nube.example.com/v1", "m", false, true, "aviso")]
    public void ValidarNube_DatoInvalido_Mensaje(string direccion, string modelo, bool aviso, bool clave, string palabra)
    {
        var mensaje = ConfiguracionDeLectura.ValidarNube(direccion, modelo, aviso, clave, out var uri);

        Assert.Null(uri);
        Assert.Contains(palabra, mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ruta_EnDesarrollo_OtroArchivo() =>
        Assert.EndsWith("lectura-desarrollo.json", new ConfiguracionDeLectura(_carpeta, esDesarrollo: true).Ruta);

    [Theory]
    [InlineData("Z", "http://127.0.0.1:11434/v1", "", 10, "Elija")]
    [InlineData("B", "ftp://127.0.0.1", "m", 10, "http://")]
    [InlineData("B", "https://nube.example.com/v1", "m", 10, "de esta PC")]
    [InlineData("B", "http://127.0.0.1:11434/v1", " ", 10, "modelo")]
    [InlineData("B", "http://127.0.0.1:11434/v1", "m", 0, "minutos")]
    [InlineData("B", "http://127.0.0.1:11434/v1", "m", 31, "minutos")]
    public void Validar_DatoInvalido_MensajeSinPreferencia(string lector, string direccion, string modelo, int minutos, string palabra)
    {
        var mensaje = ConfiguracionDeLectura.Validar(lector, direccion, modelo, minutos, out var preferencia);

        Assert.Null(preferencia);
        Assert.Contains(palabra, mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("http://localhost:11434/v1")]
    [InlineData("http://[::1]:11434/v1")]
    [InlineData("https://127.0.0.1:8443/v1")]
    public void Validar_DireccionesDeEstaPc_Validas(string direccion)
    {
        Assert.Null(ConfiguracionDeLectura.Validar("B", direccion, "m", 10, out _));
    }

    [Fact]
    public void Validar_OpcionAConDireccionRara_UsaLaDireccionPorDefecto()
    {
        Assert.Null(ConfiguracionDeLectura.Validar("A", "https://nube.example.com/v1", "", 10, out var preferencia));
        Assert.Equal(PreferenciaDeLectura.PorDefecto.DireccionB, preferencia!.DireccionB);
    }

    [Fact]
    public void Validar_OpcionASinModelo_Valida()
    {
        Assert.Null(ConfiguracionDeLectura.Validar("A", "http://127.0.0.1:11434/v1", "", 10, out var preferencia));
        Assert.Equal(LectorElegido.A, preferencia!.Lector);
    }
}
