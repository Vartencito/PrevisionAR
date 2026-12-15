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
    public async Task VolverAComprobarSiCorresponde_RecienComprobado_NoConsultaDeNuevo()
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        var actualizador = Crear(HuellaDe(Contenido), versionActual: "0.5.0", reloj: reloj);
        await actualizador.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(actualizador.Estado);

        reloj.Ahora += TimeSpan.FromMinutes(9);
        await actualizador.VolverAComprobarSiCorresponde(CancellationToken.None);

        Assert.False(actualizador.CorrespondeVolverAComprobar());
        Assert.Equal(1, _clientesCreados);
    }

    [Fact]
    public async Task VolverAComprobarSiCorresponde_ProgramaAbiertoYSaleUnaVersion_LaDescarga()
    {
        // El caso del responsable (14/12/2026): el programa quedó abierto desde antes de publicar la versión nueva.
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        string[] publicadas = ["v0.4.1"];
        var actualizador = Crear(HuellaDe(Contenido), reloj: reloj, versiones: publicadas);
        await actualizador.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(actualizador.Estado);

        publicadas[0] = "v0.5.0";
        reloj.Ahora += TimeSpan.FromMinutes(35);
        await actualizador.VolverAComprobarSiCorresponde(CancellationToken.None);

        var pendiente = Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);
        Assert.Equal(new VersionPublicada(0, 5, 0), pendiente.Version);
    }

    [Fact]
    public async Task VolverAComprobarSiCorresponde_PasadaLaEspera_ConsultaOtraVez()
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        var actualizador = Crear(HuellaDe(Contenido), versionActual: "0.5.0", reloj: reloj);
        await actualizador.Comprobar(CancellationToken.None);

        reloj.Ahora += Actualizador.EsperaEntreComprobaciones;
        Assert.True(actualizador.CorrespondeVolverAComprobar());
        await actualizador.VolverAComprobarSiCorresponde(CancellationToken.None);

        Assert.Equal(2, _clientesCreados);
        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(actualizador.Estado);
    }

    [Fact]
    public async Task VolverAComprobarSiCorresponde_ConUnaVersionPendiente_NoConsulta()
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        var actualizador = Crear(HuellaDe(Contenido), reloj: reloj);
        await actualizador.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);

        reloj.Ahora += TimeSpan.FromHours(7);

        Assert.False(actualizador.CorrespondeVolverAComprobar());
    }

    [Fact]
    public async Task VolverAComprobarSiCorresponde_FalloSinAvisoPasadaLaEspera_ConsultaOtraVez()
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        var actualizador = Crear(HuellaDe(Contenido), versionActual: "0.5.0", reloj: reloj, jsonDeVersiones: "esto no es JSON");
        await actualizador.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.Fallo>(actualizador.Estado);

        reloj.Ahora += Actualizador.EsperaEntreComprobaciones;
        await actualizador.VolverAComprobarSiCorresponde(CancellationToken.None);

        Assert.Equal(2, _clientesCreados);
    }

    [Fact]
    public async Task VolverAComprobarSiCorresponde_HuellaDistinta_NoVuelveAConsultar()
    {
        var reloj = new RelojManual(new DateTimeOffset(2026, 12, 14, 23, 20, 0, TimeSpan.Zero));
        var actualizador = Crear(HuellaDe(Encoding.UTF8.GetBytes("otro contenido")), reloj: reloj);
        await actualizador.Comprobar(CancellationToken.None);
        Assert.True(Assert.IsType<EstadoDeLaActualizacion.Fallo>(actualizador.Estado).Aviso);

        reloj.Ahora += TimeSpan.FromHours(7);
        await actualizador.VolverAComprobarSiCorresponde(CancellationToken.None);

        Assert.Equal(1, _clientesCreados);
    }

    [Fact]
    public async Task ComprobarAlReactivar_DespuesDeNoConsultar_ConsultaYa()
    {
        var actualizador = Crear(HuellaDe(Contenido), activadas: false);
        await actualizador.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.NoConsulta>(actualizador.Estado);

        new PreferenciasDelPrograma(_carpeta).CambiarActualizacionesAutomaticas(true);
        await actualizador.ComprobarAlReactivar(CancellationToken.None);

        Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);
    }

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

        var argumentos = Assert.Single(_lanzados).Argumentos;
        Assert.Contains("/ABRIRALTERMINAR", argumentos);
        Assert.Contains("/SILENT", argumentos);
        Assert.DoesNotContain("/VERYSILENT", argumentos);
    }

    [Fact]
    public void InstalarAhora_SinPendiente_NoLanzaNada()
    {
        Assert.False(Crear(HuellaDe(Contenido)).InstalarAhora());
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task InstalarPendienteAlArrancar_PendienteMasNuevo_LoLanzaConProgresoYReintentaHastaDosVeces()
    {
        await Crear(HuellaDe(Contenido)).Comprobar(CancellationToken.None);

        var primero = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();
        var segundo = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();
        var tercero = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();

        Assert.Equal(new VersionPublicada(0, 5, 0), primero);
        Assert.Equal(new VersionPublicada(0, 5, 0), segundo);
        Assert.Null(tercero);
        Assert.Equal(Actualizador.IntentosAntesDeOmitir, _lanzados.Count);
        Assert.All(_lanzados, l => Assert.Contains("/ABRIRALTERMINAR", l.Argumentos));
        Assert.All(_lanzados, l => Assert.Contains("/SILENT", l.Argumentos));
        Assert.False(File.Exists(Path.Combine(CarpetaDeActualizacion, Instalador)));

        // Esa versión queda omitida: no se vuelve a descargar.
        var otro = Crear(HuellaDe(Contenido));
        await otro.Comprobar(CancellationToken.None);
        Assert.IsType<EstadoDeLaActualizacion.SinNovedades>(otro.Estado);
    }

    [Fact]
    public async Task InstalarPendienteAlArrancar_MarcaVaciaDeUnaVersionAnterior_CuentaComoUnIntento()
    {
        await Crear(HuellaDe(Contenido)).Comprobar(CancellationToken.None);
        File.WriteAllText(Path.Combine(CarpetaDeActualizacion, Instalador + ".intento"), "");

        var segundo = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();
        var tercero = Crear(HuellaDe(Contenido)).InstalarPendienteAlArrancar();

        Assert.NotNull(segundo);
        Assert.Null(tercero);
    }

    [Fact]
    public void PedirReabrirAlTerminarLaInstalacion_DejaLaMarcaQueLeeElInstalador()
    {
        Actualizador.PedirReabrirAlTerminarLaInstalacion(_carpeta);

        Assert.True(File.Exists(Path.Combine(CarpetaDeActualizacion, Actualizador.MarcaParaReabrir)));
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

    [Fact]
    public async Task InstalarAhora_ElLanzamientoFalla_SiguePendienteYSeReintentaAlCerrar()
    {
        var falla = true;
        var actualizador = Crear(HuellaDe(Contenido), lanzar: (ruta, argumentos) =>
        {
            if (falla)
            {
                falla = false;
                throw new System.ComponentModel.Win32Exception("no se pudo");
            }

            _lanzados.Add((ruta, argumentos));
        });
        await actualizador.Comprobar(CancellationToken.None);

        Assert.False(actualizador.InstalarAhora());
        Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);
        actualizador.AlCerrar();

        Assert.DoesNotContain("/ABRIRALTERMINAR", Assert.Single(_lanzados).Argumentos);
    }

    [Fact]
    public async Task InstalarAhora_DesactivadasDespuesDeDescargar_NoInstala()
    {
        var actualizador = Crear(HuellaDe(Contenido));
        await actualizador.Comprobar(CancellationToken.None);

        new PreferenciasDelPrograma(_carpeta).CambiarActualizacionesAutomaticas(false);

        Assert.False(actualizador.InstalarAhora());
        actualizador.AlCerrar();
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task Comprobar_VersionOmitidaYOtraMayor_DescargaLaMayor()
    {
        Directory.CreateDirectory(CarpetaDeActualizacion);
        File.WriteAllText(Path.Combine(CarpetaDeActualizacion, "omitir-0.5.0"), "");
        var actualizador = Crear(HuellaDe(Contenido), versiones: ["v0.5.0", "v0.6.0"]);

        await actualizador.Comprobar(CancellationToken.None);

        Assert.Equal(new VersionPublicada(0, 6, 0), Assert.IsType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado).Version);
    }

    [Fact]
    public async Task Comprobar_RespuestaDeGitHubConValoresNulos_FalloSinExcepcion()
    {
        var actualizador = Crear(HuellaDe(Contenido), jsonDeVersiones: """[{"tag_name": "v0.5.0", "assets": [{"name": null, "browser_download_url": null, "size": 1}]}]""");

        await actualizador.Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDeLaActualizacion.Fallo>(actualizador.Estado);
    }

    [Fact]
    public async Task Comprobar_DesactivadaDuranteLaDescarga_NoQuedaNadaPendiente()
    {
        Actualizador? actualizador = null;
        actualizador = Crear(HuellaDe(Contenido), alDescargar: () =>
        {
            new PreferenciasDelPrograma(_carpeta).CambiarActualizacionesAutomaticas(false);
            actualizador!.Desactivar();
        });

        await actualizador.Comprobar(CancellationToken.None);
        actualizador.AlCerrar();

        Assert.IsNotType<EstadoDeLaActualizacion.Pendiente>(actualizador.Estado);
        Assert.Empty(Directory.GetFiles(CarpetaDeActualizacion));
        Assert.Empty(_lanzados);
    }

    [Fact]
    public async Task ExecuteAsync_ErrorImprevisto_QuedaComoFalloSinCerrarElPrograma()
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);
        preferencias.CambiarActualizacionesAutomaticas(true);
        using var actualizador = new Actualizador(
            () => throw new ImprevistoFicticio(),
            preferencias,
            new EjecucionDelPrograma(ModoDeEjecucion.Instalado, "0.4.1"),
            _carpeta,
            (ruta, argumentos) => _lanzados.Add((ruta, argumentos)),
            espera: TimeSpan.Zero);

        await actualizador.StartAsync(CancellationToken.None);
        // El servicio ya no termina después de la primera consulta: sigue esperando la siguiente (cada 6 horas).
        for (var intentos = 0; actualizador.Estado is not EstadoDeLaActualizacion.Fallo && intentos < 200; intentos++)
        {
            await Task.Delay(10);
        }

        Assert.IsType<EstadoDeLaActualizacion.Fallo>(actualizador.Estado);
        Assert.False(actualizador.ExecuteTask!.IsFaulted); // el error no tumbó el servicio
        await actualizador.StopAsync(CancellationToken.None);
        Assert.Empty(_lanzados);
    }

    // Un error que ningún catch específico espera, como un error de programación.
    private sealed class ImprevistoFicticio : Exception;

    private static string HuellaDe(byte[] contenido) => Convert.ToHexStringLower(SHA256.HashData(contenido));

    private Actualizador Crear(
        string huellaPublicada,
        bool activadas = true,
        ModoDeEjecucion modo = ModoDeEjecucion.Instalado,
        string versionActual = "0.4.1",
        Action<string, IReadOnlyList<string>>? lanzar = null,
        string[]? versiones = null,
        string? jsonDeVersiones = null,
        Action? alDescargar = null,
        TimeProvider? reloj = null)
    {
        var preferencias = new PreferenciasDelPrograma(_carpeta);
        preferencias.CambiarActualizacionesAutomaticas(activadas);
        return new Actualizador(
            () =>
            {
                _clientesCreados++;
                return new ClienteDeGitHub(new ManejadorFalso(GitHubFalso(huellaPublicada, versiones ?? ["v0.5.0"], jsonDeVersiones, alDescargar)), versionActual);
            },
            preferencias,
            new EjecucionDelPrograma(modo, versionActual),
            _carpeta,
            lanzar ?? ((ruta, argumentos) => _lanzados.Add((ruta, argumentos))),
            reloj: reloj);
    }

    private sealed class RelojManual(DateTimeOffset inicio) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = inicio;

        public override DateTimeOffset GetUtcNow() => Ahora;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    // Cada versión publica su instalador (con el mismo contenido ficticio) y un SHA256SUMS.txt con la huella dada.
    private static Func<HttpRequestMessage, HttpResponseMessage> GitHubFalso(string huellaPublicada, string[] versiones, string? jsonDeVersiones, Action? alDescargar) => pedido =>
    {
        var direccion = pedido.RequestUri!.AbsoluteUri;
        if (pedido.RequestUri == ClienteDeGitHub.DireccionDeLasVersiones)
        {
            return ManejadorFalso.Texto(jsonDeVersiones ?? "[" + string.Join(',', versiones.Select(JsonDeUnaVersion)) + "]");
        }

        if (direccion.EndsWith("SHA256SUMS.txt", StringComparison.Ordinal))
        {
            var etiqueta = direccion.Split('/')[^2];
            return ManejadorFalso.Texto($"{huellaPublicada}  PrevisionAR-{etiqueta}-instalador-windows.exe\n");
        }

        alDescargar?.Invoke();
        return ManejadorFalso.Bytes(Contenido);
    };

    private static string JsonDeUnaVersion(string etiqueta)
    {
        var instalador = $"PrevisionAR-{etiqueta}-instalador-windows.exe";
        var descargas = $"https://github.com/Vartencito/PrevisionAR/releases/download/{etiqueta}";
        return $$"""
            {"tag_name": "{{etiqueta}}", "assets": [
              {"name": "{{instalador}}", "browser_download_url": "{{descargas}}/{{instalador}}", "size": {{Contenido.Length}}},
              {"name": "SHA256SUMS.txt", "browser_download_url": "{{descargas}}/SHA256SUMS.txt", "size": 100}]}
            """;
    }
}
