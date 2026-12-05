using System.Security.Cryptography;
using System.Text;
using PrevisionAR.Web.Actualizaciones;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>ADR 0015, decisiones 4, 5 y 8: descargar, verificar, dejar pendiente e instalar al cerrar. Sin red ni procesos.</summary>
public sealed class ActualizadorTests : IDisposable
{
    private const string Instalador = "PrevisionAR-v0.5.0-instalador-windows.exe";
    private static readonly byte[] Contenido = Encoding.UTF8.GetBytes("instalador ficticio de la 0.5.0");

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));
    private readonly List<(string Ruta, IReadOnlyList<string> Argumentos)> _lanzados = [];
    private int _clientesCreados;

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    private string CarpetaDeActualizacion => Path.Combine(_carpeta, Actualizador.NombreDeLaCarpeta);

    [Fact]
    public async Task Comprobar_HuellaCorrecta_QuedaPendienteConElNombreFinal()
    {
        var actualizador = Crear(HuellaDe(Contenido));

        await actualizador.Comprobar(CancellationToken.None);

        var pendiente = Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);
        Assert.Equal(new VersionPublicada(0, 5, 0), pendiente.Version);
        Assert.Equal(Contenido, File.ReadAllBytes(Path.Combine(CarpetaDeActualizacion, Instalador)));
        Assert.Empty(Directory.GetFiles(CarpetaDeActualizacion, "*.parcial"));
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task Comprobar_HuellaDistinta_NoQuedaNingunArchivoYAvisa()
    {
        var actualizador = Crear(HuellaDe(Encoding.UTF8.GetBytes("otro contenido")));

        await actualizador.Comprobar(CancellationToken.None);

        var fallo = Assert.IsType<EstadoDeLaActualizacion.Fallo>(actualizador.Estado);
        Assert.True(fallo.Aviso);
        Assert.Empty(Directory.GetFiles(CarpetaDeActualizacion));
        actualizador.AlCerrar();
        Assert.Empty(_lanzados);
    }

    [Theory]
    [InlineData(false, ModoDeEjecucion.Instalado)]
    [InlineData(true, ModoDeEjecucion.Zip)]
    [InlineData(true, ModoDeEjecucion.Desarrollo)]
    public async Task Comprobar_DesactivadasOSinInstalar_NoCreaNingunClienteDeRed(bool activadas, ModoDeEjecucion modo)
    {
        var actualizador = Crear(HuellaDe(Contenido), activadas, modo);

        await actualizador.Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDeLaActualizacion.NoConsulta>(actualizador.Estado);
        Assert.Equal(0, _clientesCreados);
    }

    [Fact]
    public async Task Comprobar_SinVersionesNuevas_SinNovedades()
    {
        var actualizador = Crear(HuellaDe(Contenido), versionActual: "0.5.0");

        await actualizador.Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(actualizador.Estado);
    }

    [Fact]
    public async Task Desactivar_ConPendiente_BorraLoPendienteYNoInstalaAlCerrar()
    {
        var actualizador = Crear(HuellaDe(Contenido));
        await actualizador.Comprobar(CancellationToken.None);

        new PreferenciasDelPrograma(_carpeta).CambiarActualizacionesAutomaticas(false);
        actualizador.Desactivar();
        actualizador.AlCerrar();

        Assert.False(File.Exists(Path.Combine(CarpetaDeActualizacion, Instalador)));
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task AlCerrar_ConPendiente_LanzaElInstaladorSilenciosoSinVolverAAbrir()
    {
        var actualizador = Crear(HuellaDe(Contenido));
        await actualizador.Comprobar(CancellationToken.None);

        actualizador.AlCerrar();
        actualizador.AlCerrar();

        var (ruta, argumentos) = Assert.Single(_lanzados);
        Assert.Equal(Path.Combine(CarpetaDeActualizacion, Instalador), ruta);
        Assert.Contains("/VERYSILENT", argumentos);
        Assert.Contains("/CURRENTUSER", argumentos);
        Assert.Contains("/SUPPRESSMSGBOXES", argumentos);
        Assert.DoesNotContain("/ABRIRALTERMINAR", argumentos);
        Assert.Contains(argumentos, a => a.StartsWith("/LOG=", StringComparison.Ordinal) && a.EndsWith(Actualizador.NombreDelRegistro, StringComparison.Ordinal));
    }

    [Fact]
    public async Task InstalarAhora_ConPendiente_LanzaConAbrirAlTerminarYNoVuelveALanzarAlCerrar()
    {
        var actualizador = Crear(HuellaDe(Contenido));
        await actualizador.Comprobar(CancellationToken.None);

        Assert.True(actualizador.InstalarAhora());
        actualizador.AlCerrar();

        Assert.Contains("/ABRIRALTERMINAR", Assert.Single(_lanzados).Argumentos);
    }

    [Fact]
    public void InstalarAhora_SinPendiente_NoLanzaNada()
    {
        Assert.False(Crear(HuellaDe(Contenido)).InstalarAhora());
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task InstalarPendienteAlArrancar_PendienteMasNuevo_LoLanzaYSoloReintentaUnaVez()
    {
        await Crear(HuellaDe(Contenido)).Comprobar(CancellationToken.None);

        var primero = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();
        var segundo = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();

        Assert.Equal(new VersionPublicada(0, 5, 0), primero);
        Assert.Null(segundo);
        Assert.Contains("/ABRIRALTERMINAR", Assert.Single(_lanzados).Argumentos);
        Assert.False(File.Exists(Path.Combine(CarpetaDeActualizacion, Instalador)));

        // Esa versión queda omitida: no se vuelve a descargar.
        var otro = Crear(HuellaDe(Contenido));
        await otro.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(otro.Estado);
    }

    [Fact]
    public async Task InstalarPendienteAlArrancar_YaEnLaVersionNueva_LimpiaYConservaElRegistro()
    {
        await Crear(HuellaDe(Contenido)).Comprobar(CancellationToken.None);
        File.WriteAllText(Path.Combine(CarpetaDeActualizacion, Actualizador.NombreDelRegistro), "registro");

        var resultado = Crear(HuellaDe(Contenido), versionActual: "0.5.0").InstalarPendienteAlArrancar();

        Assert.Null(resultado);
        Assert.Empty(_lanzados);
        Assert.Equal([Actualizador.NombreDelRegistro], Directory.GetFiles(CarpetaDeActualizacion).Select(Path.GetFileName));
    }

    [Fact]
    public async Task InstalarPendienteAlArrancar_EnDesarrollo_NoTocaLaCarpeta()
    {
        await Crear(HuellaDe(Contenido)).Comprobar(CancellationToken.None);

        var resultado = Crear(HuellaDe(Contenido), modo: ModoDeEjecucion.Desarrollo).InstalarPendienteAlArrancar();

        Assert.Null(resultado);
        Assert.True(File.Exists(Path.Combine(CarpetaDeActualizacion, Instalador)));
    }

    private static string HuellaDe(byte[] contenido) => Convert.ToHexStringLower(SHA256.HashData(contenido));

    private Actualizador Crear(string huellaPublicada, bool activadas = true, ModoDeEjecucion modo = ModoDeEjecucion.Instalado, string versionActual = "0.4.1")
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);
        preferencias.CambiarActualizacionesAutomaticas(activadas);
        return new Actualizador(
            () =>
            {
                _clientesCreados++;
                return new ClienteDeGitHub(new ManejadorFalso(GitHubFalso(huellaPublicada)), versionActual);
            },
            preferencias,
            new EjecucionDelPrograma(modo, versionActual),
            _carpeta,
            (ruta, argumentos) => _lanzados.Add((ruta, argumentos)));
    }

    private static Func<HttpRequestMessage, HttpResponseMessage> GitHubFalso(string huellaPublicada) => pedido =>
    {
        var direccion = pedido.RequestUri!.AbsoluteUri;
        if (pedido.RequestUri == ClienteDeGitHub.DireccionDeLasVersiones)
        {
            return ManejadorFalso.Texto($$"""
                [{"tag_name": "v0.5.0", "assets": [
                  {"name": "{{Instalador}}", "browser_download_url": "https://github.com/Vartencito/PrevisionAR/releases/download/v0.5.0/{{Instalador}}", "size": {{Contenido.Length}}},
                  {"name": "SHA256SUMS.txt", "browser_download_url": "https://github.com/Vartencito/PrevisionAR/releases/download/v0.5.0/SHA256SUMS.txt", "size": 100}]}]
                """);
        }

        return direccion.EndsWith("SHA256SUMS.txt", StringComparison.Ordinal)
            ? ManejadorFalso.Texto($"{huellaPublicada}  {Instalador}\n")
            : ManejadorFalso.Bytes(Contenido);
    };
}
