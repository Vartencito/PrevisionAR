using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Extraccion;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Opción B del ADR 0019 con un proveedor falso (sin red ni modelo). Datos ficticios.</summary>
public class LectorConModeloDeVisionTests
{
    private static readonly ImagenDePagina Imagen = new(2, [9, 8, 7], FormatoDeImagen.Jpeg);

    private static readonly ConfiguracionDelProveedor Local =
        new(new Uri("http://127.0.0.1:11434/v1"), "vision-ficticio", null, 4096, TimeSpan.FromMinutes(5));

    private sealed class ProveedorFalso(RespuestaDelModelo respuesta, EstadoDelProveedor estado) : IProveedorDeIA, IDisposable
    {
        public List<PedidoAlModelo> Pedidos { get; } = [];

        public bool Liberado { get; private set; }

        public string Descripcion => "falso";

        public bool EsExterno => false;

        public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) => Task.FromResult(estado);

        public bool Falla { get; init; }

        public Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion)
        {
            Pedidos.Add(pedido);
            return Falla ? throw new OperationCanceledException() : Task.FromResult(respuesta);
        }

        public void Dispose() => Liberado = true;

        public bool? Vision { get; init; }

        public Task<bool?> LeeImagenes(CancellationToken cancelacion) => Task.FromResult(Vision);
    }

    [Fact]
    public async Task Comprobar_ModeloInstaladoQueNoLeeImagenes_NoDisponibleConElMotivo()
    {
        var proveedor = new ProveedorFalso(new RespuestaDelModelo("", "vision-ficticio", null), new EstadoDelProveedor.Listo(["vision-ficticio"])) { Vision = false };

        var estado = await new LectorConModeloDeVision(Local, _ => proveedor).Comprobar(CancellationToken.None);

        var noDisponible = Assert.IsType<EstadoDelLector.NoDisponible>(estado);
        Assert.Contains("no lee imágenes", noDisponible.Motivo, StringComparison.Ordinal);
        Assert.True(proveedor.Liberado);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public async Task Comprobar_ModeloQueLeeImagenesOSinDato_Listo(bool? vision)
    {
        var proveedor = new ProveedorFalso(new RespuestaDelModelo("", "vision-ficticio", null), new EstadoDelProveedor.Listo(["vision-ficticio"])) { Vision = vision };

        var estado = await new LectorConModeloDeVision(Local, _ => proveedor).Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDelLector.Listo>(estado);
    }

    private static ProveedorFalso Falso(string texto = "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000\n") =>
        new(new RespuestaDelModelo(texto, "vision-ficticio", null), new EstadoDelProveedor.Listo(["vision-ficticio"]));

    [Fact]
    public async Task Leer_RespuestaDelModelo_DevuelveSusRenglonesYMandaLaImagenConSuTipo()
    {
        var proveedor = Falso("```\n2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000\n```");
        var lector = new LectorConModeloDeVision(Local, _ => proveedor);

        var pagina = await lector.Leer(Imagen, null, CancellationToken.None);

        Assert.Null(pagina.Problema);
        Assert.Equal(["2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000"], pagina.Lineas);
        var pedido = Assert.Single(proveedor.Pedidos);
        Assert.Equal(TranscripcionDeImagenes.Version, pedido.VersionDeLasInstrucciones);
        var imagen = Assert.Single(pedido.Mensajes[0].Imagenes);
        Assert.Equal("image/jpeg", imagen.TipoMime);
        Assert.Equal(Imagen.Bytes, imagen.Bytes);
        Assert.True(proveedor.Liberado);
    }

    [Fact]
    public async Task Leer_ProblemaDelModelo_LoDevuelveConLaPagina()
    {
        var proveedor = new ProveedorFalso(
            RespuestaDelModelo.Fallida("vision-ficticio", TipoDeProblema.TiempoAgotado, "El modelo no respondió a tiempo."),
            new EstadoDelProveedor.Listo([]));

        var pagina = await new LectorConModeloDeVision(Local, _ => proveedor).Leer(Imagen, null, CancellationToken.None);

        Assert.Empty(pagina.Lineas);
        Assert.Equal("Página 2: El modelo no respondió a tiempo.", pagina.Problema);
    }

    [Fact]
    public async Task Leer_DireccionExterna_NoLlamaAlProveedor()
    {
        var proveedor = Falso();
        var lector = new LectorConModeloDeVision(Local with { Direccion = new Uri("https://nube.example.com/v1") }, _ => proveedor);

        var pagina = await lector.Leer(Imagen, null, CancellationToken.None);

        Assert.True(lector.EsExterno);
        Assert.Empty(proveedor.Pedidos);
        Assert.Contains("no es de esta PC", pagina.Problema);
    }

    [Fact]
    public async Task Comprobar_FaltaElModelo_DiceComoInstalarlo()
    {
        var proveedor = new ProveedorFalso(new RespuestaDelModelo("", "", null), new EstadoDelProveedor.FaltaElModelo("vision-ficticio", []));

        var estado = await new LectorConModeloDeVision(Local, _ => proveedor).Comprobar(CancellationToken.None);

        var noDisponible = Assert.IsType<EstadoDelLector.NoDisponible>(estado);
        Assert.Contains("ollama pull vision-ficticio", noDisponible.Pasos[0]);
    }

    [Fact]
    public async Task Comprobar_Listo_Listo()
    {
        var estado = await new LectorConModeloDeVision(Local, _ => Falso()).Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDelLector.Listo>(estado);
    }

    [Fact]
    public async Task Comprobar_SinServidor_DiceQueAbraOllama()
    {
        var proveedor = new ProveedorFalso(new RespuestaDelModelo("", "", null), new EstadoDelProveedor.SinServidor("No se pudo conectar."));

        var estado = await new LectorConModeloDeVision(Local, _ => proveedor).Comprobar(CancellationToken.None);

        var noDisponible = Assert.IsType<EstadoDelLector.NoDisponible>(estado);
        Assert.Equal("No se pudo conectar.", noDisponible.Motivo);
        Assert.Contains("Ollama", noDisponible.Pasos[0]);
        Assert.True(proveedor.Liberado);
    }

    [Fact]
    public async Task Leer_Cancelado_LiberaElProveedor()
    {
        var proveedor = new ProveedorFalso(new RespuestaDelModelo("", "", null), new EstadoDelProveedor.Listo([])) { Falla = true };

        await Assert.ThrowsAsync<OperationCanceledException>(() => new LectorConModeloDeVision(Local, _ => proveedor).Leer(Imagen, null, CancellationToken.None));

        Assert.True(proveedor.Liberado);
    }

    [Fact]
    public void Fabrica_OpcionBSinModelo_UsaElLectorDeWindows()
    {
        var fabrica = new FabricaDeLectores(new SinOcrLocal(), _ => Falso());

        Assert.IsType<LectorConOcrLocal>(fabrica.Crear(PreferenciaDeLectura.PorDefecto with { Lector = LectorElegido.B }));
        Assert.IsType<LectorConModeloDeVision>(fabrica.Crear(PreferenciaDeLectura.PorDefecto with { Lector = LectorElegido.B, ModeloB = "m" }));
        Assert.IsType<LectorConOcrLocal>(fabrica.Crear(PreferenciaDeLectura.PorDefecto));
    }
}
