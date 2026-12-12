using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Extraccion;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Elegir el lector "a la primera": si B no se puede usar, se lee con A (ADR 0019, ajuste del 12/12/2026).</summary>
public class FabricaDeLectoresTests
{
    private sealed class OcrFalso(EstadoDelLector estado) : IOcrLocal
    {
        public EstadoDelLector Estado => estado;

        public Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion) => throw new NotSupportedException();

        public Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion) =>
            throw new NotSupportedException();
    }

    private sealed class ProveedorFalso(EstadoDelProveedor estado, bool? vision) : IProveedorDeIA
    {
        public string Descripcion => "falso";

        public bool EsExterno => false;

        public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) => Task.FromResult(estado);

        public Task<bool?> LeeImagenes(CancellationToken cancelacion) => Task.FromResult(vision);

        public Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion) => throw new NotSupportedException();
    }

    private static PreferenciaDeLectura ConB(string modelo) => PreferenciaDeLectura.PorDefecto with { Lector = LectorElegido.B, ModeloB = modelo };

    private static FabricaDeLectores Fabrica(EstadoDelLector ocr, EstadoDelProveedor estado, bool? vision = true) =>
        new(new OcrFalso(ocr), _ => new ProveedorFalso(estado, vision));

    [Fact]
    public async Task CrearParaLeer_BConModeloSinVision_LeeConWindowsYAvisa()
    {
        var (lector, aviso) = await Fabrica(new EstadoDelLector.Listo(), new EstadoDelProveedor.Listo(["texto-ficticio"]), vision: false)
            .CrearParaLeer(ConB("texto-ficticio"), CancellationToken.None);

        Assert.IsType<LectorConOcrLocal>(lector);
        Assert.StartsWith("No se pudo usar el modelo de visión texto-ficticio (en esta PC):", aviso, StringComparison.Ordinal);
        Assert.Contains("Se leyó con el lector de texto de Windows (en esta PC).", aviso, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CrearParaLeer_BSinServidor_LeeConWindows()
    {
        var (lector, aviso) = await Fabrica(new EstadoDelLector.Listo(), new EstadoDelProveedor.SinServidor("No se pudo conectar."))
            .CrearParaLeer(ConB("vision-ficticio"), CancellationToken.None);

        Assert.IsType<LectorConOcrLocal>(lector);
        Assert.NotNull(aviso);
    }

    [Fact]
    public async Task CrearParaLeer_BListo_UsaElModeloSinAviso()
    {
        var (lector, aviso) = await Fabrica(new EstadoDelLector.Listo(), new EstadoDelProveedor.Listo(["vision-ficticio"]))
            .CrearParaLeer(ConB("vision-ficticio"), CancellationToken.None);

        Assert.IsType<LectorConModeloDeVision>(lector);
        Assert.Null(aviso);
    }

    [Fact]
    public async Task CrearParaLeer_BSinWindows_SigueConElModelo()
    {
        var (lector, aviso) = await Fabrica(new EstadoDelLector.NoDisponible("Sin Windows.", []), new EstadoDelProveedor.SinServidor("No se pudo conectar."))
            .CrearParaLeer(ConB("vision-ficticio"), CancellationToken.None);

        Assert.IsType<LectorConModeloDeVision>(lector);
        Assert.Null(aviso);
    }

    [Fact]
    public async Task CrearParaLeer_OpcionA_SinComprobarNada()
    {
        var (lector, aviso) = await Fabrica(new EstadoDelLector.Listo(), new EstadoDelProveedor.SinServidor("x"))
            .CrearParaLeer(PreferenciaDeLectura.PorDefecto, CancellationToken.None);

        Assert.IsType<LectorConOcrLocal>(lector);
        Assert.Null(aviso);
    }
}
