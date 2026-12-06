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

    private static PalabraUbicada P(string texto, double y, double x = 100) => new(texto, x, y, 100, 20);

    // Seis renglones de un PRPA ficticio: fecha desde y fecha hasta.
    private static List<PalabraUbicada> Tabla() =>
        [.. Enumerable.Range(1, 6).SelectMany(m => new[] { P($"01.{m:00}.2016", 260 + (m * 40)), P($"28.{m:00}.2016", 260 + (m * 40), 250) })];

    /// <summary>Las páginas pares traen una tabla; las impares, solo un encabezado (sin tabla).</summary>
    private sealed class OcrFalso : IOcrLocal
    {
        public EstadoDelLector Estado { get; init; } = new EstadoDelLector.Listo();

        public bool FallaAlLeer { get; init; }

        public int BytesDelRecorte { get; init; } = 3;

        public Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion) =>
            FallaAlLeer
                ? throw new InvalidOperationException("falla de prueba")
                : Task.FromResult(new PalabrasDeLaImagen(imagen.NumeroDePagina % 2 == 0 ? Tabla() : [P("Encabezado", 50)], 0, 1000, 1400));

        public Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion) =>
            Task.FromResult(new ImagenDePagina(imagen.NumeroDePagina, [.. Enumerable.Repeat((byte)(imagen.NumeroDePagina + 5), BytesDelRecorte)], FormatoDeImagen.Png));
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

        var leidas = await LecturaEnLaNube.Enviar(preparado, null, Destino, proveedor, local, CancellationToken.None);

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

        var leidas = await LecturaEnLaNube.Enviar(preparado, permiso, Destino, proveedor, local, CancellationToken.None);

        var (pedido, permisoUsado) = Assert.Single(proveedor.Pedidos);
        Assert.Same(permiso, permisoUsado);
        Assert.Equal([7, 7, 7], pedido.Mensajes[0].Imagenes[0].Bytes);
        Assert.Equal(["2016 01.01.2016 transcripto"], leidas[0].Lineas);
        Assert.Equal(["local 3"], leidas[1].Lineas);
    }

    [Fact]
    public async Task Enviar_PermisoParaOtraDireccion_NoMandaNada()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2)], TipoDeDocumento.Prpa, new OcrFalso(), CancellationToken.None);
        var permiso = PermisoDeEnvio.Conceder(new Uri("https://otra.example.com/v1"), preparado.ParaEnviar.Select(p => p.Pedido));
        var proveedor = new ProveedorFalso();

        await Assert.ThrowsAsync<InvalidOperationException>(() => LecturaEnLaNube.Enviar(preparado, permiso, Destino, proveedor, new LectorLocalFalso(), CancellationToken.None));

        Assert.Empty(proveedor.Pedidos);
    }

    [Fact]
    public async Task Enviar_PermisoParcial_MandaSoloLasMarcadas()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2), Imagen(4)], TipoDeDocumento.Prpa, new OcrFalso(), CancellationToken.None);
        var permiso = PermisoDeEnvio.Conceder(Destino, preparado.ParaEnviar.Where(p => p.NumeroDePagina == 4).Select(p => p.Pedido));
        var proveedor = new ProveedorFalso();
        var local = new LectorLocalFalso();

        var leidas = await LecturaEnLaNube.Enviar(preparado, permiso, Destino, proveedor, local, CancellationToken.None);

        var (pedido, _) = Assert.Single(proveedor.Pedidos);
        Assert.Equal(9, pedido.Mensajes[0].Imagenes[0].Bytes[0]); // el recorte de la página 4
        Assert.Equal([2], Assert.Single(local.Leidas).Bytes); // la 2, desmarcada, se lee en la PC con la foto original
        Assert.Equal([2, 4], leidas.Select(p => p.NumeroDePagina));
    }

    [Fact]
    public async Task Preparar_SinLectorDeWindows_NoOfreceNinguna()
    {
        var ocr = new OcrFalso { Estado = new EstadoDelLector.NoDisponible("sin lector", []) };

        var preparado = await LecturaEnLaNube.Preparar([Imagen(2)], TipoDeDocumento.Prpa, ocr, CancellationToken.None);

        Assert.Empty(preparado.ParaEnviar);
        Assert.Equal(LecturaEnLaNube.SinLectorLocal, Assert.Single(preparado.NoSeMandan).Motivo);
    }

    [Fact]
    public async Task Preparar_FallaElLectorDeWindows_LaPaginaSeLeeEnLaPc()
    {
        var preparado = await LecturaEnLaNube.Preparar([Imagen(2)], TipoDeDocumento.Prpa, new OcrFalso { FallaAlLeer = true }, CancellationToken.None);

        Assert.Empty(preparado.ParaEnviar);
        Assert.Equal(LecturaEnLaNube.NoSePudoPreparar, Assert.Single(preparado.NoSeMandan).Motivo);
    }

    [Fact]
    public async Task Preparar_RecorteDemasiadoGrande_NoSeOfrece()
    {
        var ocr = new OcrFalso { BytesDelRecorte = LecturaEnLaNube.TamanoMaximoParaEnviar + 1 };

        var preparado = await LecturaEnLaNube.Preparar([Imagen(2)], TipoDeDocumento.Prpa, ocr, CancellationToken.None);

        Assert.Empty(preparado.ParaEnviar);
        Assert.Equal(LecturaEnLaNube.DemasiadoGrande, Assert.Single(preparado.NoSeMandan).Motivo);
    }
}
