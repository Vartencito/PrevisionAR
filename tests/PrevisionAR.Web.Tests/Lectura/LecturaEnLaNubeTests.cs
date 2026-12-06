using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Opción C del ADR 0019 con lector, OCR y proveedor falsos: nada sale sin permiso. Datos ficticios.</summary>
public class LecturaEnLaNubeTests
{
    private static readonly Uri Destino = new("https://nube.example.com/v1");

    private static ImagenDePagina Imagen(int numero) => new(numero, [(byte)numero], FormatoDeImagen.Png);

    private static PalabraUbicada P(string texto, double y) => new(texto, 100, y, 100, 20);

    /// <summary>La página 2 trae una tabla; la 3, solo un encabezado (sin tabla).</summary>
    private sealed class OcrFalso : IOcrLocal
    {
        public EstadoDelLector Estado { get; init; } = new EstadoDelLector.Listo();

        public Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion) =>
            Task.FromResult(new PalabrasDeLaImagen(
                imagen.NumeroDePagina == 2 ? [P("01.01.2016", 300), P("01.02.2016", 340), P("01.03.2016", 380)] : [P("Encabezado", 50)],
                0, 1000, 1400));

        public Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion) =>
            Task.FromResult(new ImagenDePagina(imagen.NumeroDePagina, [7, 7, 7], FormatoDeImagen.Png));
    }

    private sealed class LectorLocalFalso : ILectorDeImagenes
    {
        public List<ImagenDePagina> Leidas { get; } = [];

        public string Descripcion => "local";

        public bool EsExterno => false;

        public Task<EstadoDelLector> Comprobar(CancellationToken cancelacion) => Task.FromResult<EstadoDelLector>(new EstadoDelLector.Listo());

        public Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion)
        {
            Leidas.Add(imagen);
            return Task.FromResult(new PaginaLeida(imagen.NumeroDePagina, [$"local {imagen.NumeroDePagina}"], null));
        }
    }

    private sealed class ProveedorFalso : IProveedorDeIA
    {
        public List<(PedidoAlModelo Pedido, PermisoDeEnvio? Permiso)> Pedidos { get; } = [];

        public string Descripcion => "nube";

        public bool EsExterno => true;

        public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) => throw new NotSupportedException();

        public Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion)
        {
            Pedidos.Add((pedido, permiso));
            return Task.FromResult(new RespuestaDelModelo("2016 01.01.2016 transcripto", "m", null));
        }
    }

    [Fact]
    public async Task Preparar_PaginaConTablaYSinTabla_SoloLaDeTablaSeOfreceRecortada()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2), Imagen(3)], TipoDeDocumento.Prpa, new OcrFalso(), CancellationToken.None);

        var paraEnviar = Assert.Single(preparado.ParaEnviar);
        Assert.Equal(2, paraEnviar.NumeroDePagina);
        Assert.Equal([7, 7, 7], paraEnviar.Recortada.Bytes);
        Assert.Equal([7, 7, 7], paraEnviar.Pedido.Mensajes[0].Imagenes[0].Bytes);
        var noSeManda = Assert.Single(preparado.NoSeMandan);
        Assert.Equal(3, noSeManda.NumeroDePagina);
        Assert.Equal(RecorteParaEnvio.SinTabla, noSeManda.Motivo);
    }

    [Fact]
    public async Task Preparar_SinLectorLocal_NingunaPaginaSeManda()
    {
        var ocr = new OcrFalso { Estado = new EstadoDelLector.NoDisponible("Falta el español.", []) };

        var preparado = await LecturaEnLaNube.Preparar([Imagen(2)], TipoDeDocumento.Prpa, ocr, CancellationToken.None);

        Assert.Empty(preparado.ParaEnviar);
        Assert.Equal(LecturaEnLaNube.SinLectorLocal, preparado.NoSeMandan[0].Motivo);
    }

    [Fact]
    public async Task Enviar_SinPermiso_NoMandaNadaYLeeTodoEnLaPc()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2), Imagen(3)], TipoDeDocumento.Prpa, new OcrFalso(), CancellationToken.None);
        var proveedor = new ProveedorFalso();
        var local = new LectorLocalFalso();

        var leidas = await LecturaEnLaNube.Enviar(preparado, null, proveedor, local, CancellationToken.None);

        Assert.Empty(proveedor.Pedidos);
        Assert.Equal([2, 3], leidas.Select(p => p.NumeroDePagina));
        Assert.Equal([2], local.Leidas[0].Bytes); // la foto original de la página 2, no la recortada
    }

    [Fact]
    public async Task Enviar_ConPermiso_MandaSoloLaRecortadaYLeeElRestoEnLaPc()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2), Imagen(3)], TipoDeDocumento.Prpa, new OcrFalso(), CancellationToken.None);
        var permiso = PermisoDeEnvio.Conceder(Destino, preparado.ParaEnviar.Select(p => p.Pedido));
        var proveedor = new ProveedorFalso();
        var local = new LectorLocalFalso();

        var leidas = await LecturaEnLaNube.Enviar(preparado, permiso, proveedor, local, CancellationToken.None);

        var (pedido, permisoUsado) = Assert.Single(proveedor.Pedidos);
        Assert.Same(permiso, permisoUsado);
        Assert.Equal([7, 7, 7], pedido.Mensajes[0].Imagenes[0].Bytes);
        Assert.Equal(["2016 01.01.2016 transcripto"], leidas[0].Lineas);
        Assert.Equal(["local 3"], leidas[1].Lineas);
    }
}
