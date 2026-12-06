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

        public EstadoDelProveedor Estado { get; init; } = new EstadoDelProveedor.Listo([]);

        public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) => Task.FromResult(Estado);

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

    private static LecturaDePdf Pdf() => new(
        [
            new PaginaDePdf(1, ["texto de la página 1"]),
            new PaginaDePdf(2, []) { Imagen = Imagen(2) },
            new PaginaDePdf(3, []) { Imagen = Imagen(3) },
            new PaginaDePdf(4, []) { Imagen = Imagen(4) },
        ],
        null);

    [Fact]
    public async Task LeerConLaNube_ElAbogadoCancela_NoMandaNadaNiRegistra()
    {
        var proveedor = new ProveedorFalso();
        var registros = new List<IReadOnlyList<string>>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LectorDeDocumentos.LeerConLaNube(
            Pdf(), TipoDeDocumento.Prpa, new OcrFalso(), proveedor, Destino, new LectorLocalFalso(),
            _ => Task.FromResult<IReadOnlyCollection<int>?>(null), Anotar(registros), CancellationToken.None));

        Assert.Empty(proveedor.Pedidos);
        Assert.Empty(registros);
    }

    [Fact]
    public async Task LeerConLaNube_MarcaUnaDeDos_MandaEsaRegistraAntesYArmaElTextoEnOrden()
    {
        var proveedor = new ProveedorFalso();
        var registros = new List<(IReadOnlyList<string> Huellas, int PedidosAlRegistrar)>();
        EnvioPreparado? mostrado = null;

        var documento = await LectorDeDocumentos.LeerConLaNube(
            Pdf(), TipoDeDocumento.Prpa, new OcrFalso(), proveedor, Destino, new LectorLocalFalso(),
            preparado =>
            {
                mostrado = preparado;
                return Task.FromResult<IReadOnlyCollection<int>?>([4]);
            },
            huellas =>
            {
                registros.Add((huellas, proveedor.Pedidos.Count));
                return null;
            },
            CancellationToken.None);

        Assert.Equal([2, 4], mostrado!.ParaEnviar.Select(p => p.NumeroDePagina));
        var (pedido, permiso) = Assert.Single(proveedor.Pedidos);
        Assert.Equal(9, pedido.Mensajes[0].Imagenes[0].Bytes[0]); // el recorte de la página 4
        Assert.Equal(1, permiso!.CantidadDePedidos);
        var registro = Assert.Single(registros);
        Assert.Equal(0, registro.PedidosAlRegistrar); // se anotó antes de mandar
        Assert.Equal([HuellaDelPedido.De(pedido)], registro.Huellas);
        Assert.Equal(["texto de la página 1", "local 2", "local 3", "2016 01.01.2016 transcripto"], documento.Lineas);
        Assert.Equal(3, documento.PaginasEscaneadas);
    }

    [Fact]
    public async Task LeerConLaNube_DesmarcaTodas_NoMandaNadaYLeeTodoEnLaPc()
    {
        var proveedor = new ProveedorFalso();
        var registros = new List<IReadOnlyList<string>>();

        var documento = await LectorDeDocumentos.LeerConLaNube(
            Pdf(), TipoDeDocumento.Prpa, new OcrFalso(), proveedor, Destino, new LectorLocalFalso(),
            _ => Task.FromResult<IReadOnlyCollection<int>?>([]), Anotar(registros), CancellationToken.None);

        Assert.Empty(proveedor.Pedidos);
        Assert.Empty(registros);
        Assert.Equal(["texto de la página 1", "local 2", "local 3", "local 4"], documento.Lineas);
    }

    [Fact]
    public async Task ComprobarLaNube_SinLectorDeWindows_NoDisponibleSinConectarse()
    {
        var proveedor = new ProveedorFalso();
        var fabrica = new FabricaDeLectores(new OcrFalso { Estado = new EstadoDelLector.NoDisponible("Falta el español.", []) }, _ => proveedor);

        var estado = await fabrica.ComprobarLaNube(Configurada, "clave-ficticia", CancellationToken.None);

        Assert.IsType<EstadoDelLector.NoDisponible>(estado);
    }

    [Fact]
    public async Task ComprobarLaNube_ProveedorListo_Listo()
    {
        var fabrica = new FabricaDeLectores(new OcrFalso(), _ => new ProveedorFalso());

        Assert.IsType<EstadoDelLector.Listo>(await fabrica.ComprobarLaNube(Configurada, "clave-ficticia", CancellationToken.None));
    }

    [Fact]
    public void EstadoDeLaNube_FaltaElModelo_DiceElNombre()
    {
        var estado = FabricaDeLectores.EstadoDeLaNube(new EstadoDelProveedor.FaltaElModelo("vision-x", []));

        Assert.Contains("vision-x", Assert.IsType<EstadoDelLector.NoDisponible>(estado).Motivo, StringComparison.Ordinal);
    }

    private static readonly PreferenciaDeLectura Configurada = PreferenciaDeLectura.PorDefecto with
    {
        Lector = LectorElegido.C, DireccionC = Destino, ModeloC = "vision-x", ClaveCifradaC = "cifrada", AvisoAceptadoC = true,
    };

    private static Func<IReadOnlyList<string>, string?> Anotar(List<IReadOnlyList<string>> registros) => huellas =>
    {
        registros.Add(huellas);
        return null;
    };

    [Fact]
    public async Task LeerConLaNube_NoSePudoAnotar_NoMandaNadaYAvisa()
    {
        var proveedor = new ProveedorFalso();

        var documento = await LectorDeDocumentos.LeerConLaNube(
            Pdf(), TipoDeDocumento.Prpa, new OcrFalso(), proveedor, Destino, new LectorLocalFalso(),
            preparado => Task.FromResult<IReadOnlyCollection<int>?>([2, 4]), _ => "disco lleno", CancellationToken.None);

        Assert.Empty(proveedor.Pedidos);
        Assert.Equal(["texto de la página 1", "local 2", "local 3", "local 4"], documento.Lineas);
        Assert.Contains(documento.Problemas, p => p.Contains("disco lleno", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LeerConLaNube_NadaParaOfrecer_NoPreguntaYLeeEnLaPc()
    {
        var preguntas = 0;
        var pdf = new LecturaDePdf([new PaginaDePdf(3, []) { Imagen = Imagen(3) }], null);

        var documento = await LectorDeDocumentos.LeerConLaNube(
            pdf, TipoDeDocumento.Prpa, new OcrFalso(), new ProveedorFalso(), Destino, new LectorLocalFalso(),
            _ =>
            {
                preguntas++;
                return Task.FromResult<IReadOnlyCollection<int>?>(null);
            },
            _ => null, CancellationToken.None);

        Assert.Equal(0, preguntas);
        Assert.Equal(["local 3"], documento.Lineas);
    }

    [Fact]
    public async Task LeerConLaNube_CancelaLaLecturaConElCuadroAbierto_NoMandaNada()
    {
        var proveedor = new ProveedorFalso();
        using var cancelacion = new CancellationTokenSource();
        var respuesta = new RespuestaDelAbogado();

        var lectura = LectorDeDocumentos.LeerConLaNube(
            Pdf(), TipoDeDocumento.Prpa, new OcrFalso(), proveedor, Destino, new LectorLocalFalso(),
            _ =>
            {
                cancelacion.Cancel(); // el abogado toca "Cancelar la lectura" mientras mira el cuadro
                return respuesta.Esperar(cancelacion.Token);
            },
            _ => null, cancelacion.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lectura);
        Assert.Empty(proveedor.Pedidos);
    }

    [Fact]
    public async Task RespuestaDelAbogado_Enviar_DevuelveLasMarcadasYIgnoraLoQueSigue()
    {
        var respuesta = new RespuestaDelAbogado();
        var espera = respuesta.Esperar(CancellationToken.None);

        respuesta.Enviar([4]);
        respuesta.Cancelar();

        Assert.Equal([4], await espera);
    }

    [Fact]
    public async Task RespuestaDelAbogado_SeCancelaLaLectura_CuentaComoCancelar()
    {
        using var cancelacion = new CancellationTokenSource();
        var respuesta = new RespuestaDelAbogado();
        var espera = respuesta.Esperar(cancelacion.Token);

        await cancelacion.CancelAsync();

        Assert.Null(await espera);
    }

    [Fact]
    public async Task ComprobarLaNube_SinAviso_NoDisponibleSinConectarse()
    {
        var proveedor = new ProveedorFalso();
        var fabrica = new FabricaDeLectores(new OcrFalso(), _ => throw new InvalidOperationException("no debía crear el proveedor"));

        var estado = await fabrica.ComprobarLaNube(Configurada with { AvisoAceptadoC = false }, "clave-ficticia", CancellationToken.None);

        Assert.IsType<EstadoDelLector.NoDisponible>(estado);
    }

    [Fact]
    public async Task ComprobarLaNube_SinClaveGuardadaTodavia_PruebaIgual()
    {
        var fabrica = new FabricaDeLectores(new OcrFalso(), _ => new ProveedorFalso());

        Assert.IsType<EstadoDelLector.Listo>(await fabrica.ComprobarLaNube(Configurada with { ClaveCifradaC = null }, "clave-ficticia", CancellationToken.None));
    }
}
