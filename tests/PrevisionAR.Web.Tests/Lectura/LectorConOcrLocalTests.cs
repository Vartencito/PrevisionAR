using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Opción A del ADR 0019 con un lector local falso (sin Windows). Datos ficticios.</summary>
public class LectorConOcrLocalTests
{
    private static readonly ImagenDePagina Imagen = new(3, [1, 2, 3], FormatoDeImagen.Png);

    private sealed class OcrFalso(EstadoDelLector estado, Func<PalabrasDeLaImagen> leer) : IOcrLocal
    {
        public EstadoDelLector Estado => estado;

        public Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion) => Task.FromResult(leer());

        public Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion) =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task Leer_ConPalabras_DevuelveLosRenglonesDeLaPagina()
    {
        var ocr = new OcrFalso(new EstadoDelLector.Listo(), () => new PalabrasDeLaImagen(
            [new("2016", 10, 100, 40, 20), new("01.01.2016", 80, 100, 100, 20), new("1250000,", 300, 100, 80, 20), new("5000", 385, 100, 40, 20)],
            0, 1000, 1400));

        var pagina = await new LectorConOcrLocal(ocr).Leer(Imagen, null, CancellationToken.None);

        Assert.Null(pagina.Problema);
        Assert.Equal(3, pagina.NumeroDePagina);
        Assert.Equal(["2016 01.01.2016    1250000,5000"], pagina.Lineas);
    }

    [Fact]
    public async Task Leer_SinLectorDisponible_DiceElMotivoSinLanzar()
    {
        var ocr = new OcrFalso(new EstadoDelLector.NoDisponible("Falta el idioma español.", []), () => throw new InvalidOperationException());

        var pagina = await new LectorConOcrLocal(ocr).Leer(Imagen, null, CancellationToken.None);

        Assert.Equal("Falta el idioma español.", pagina.Problema);
        Assert.Empty(pagina.Lineas);
    }

    [Fact]
    public async Task Leer_ImagenQueNoSeAbre_DevuelveProblemaSinLanzar()
    {
        var ocr = new OcrFalso(new EstadoDelLector.Listo(), () => throw new ArgumentException("imagen rota"));

        var pagina = await new LectorConOcrLocal(ocr).Leer(Imagen, null, CancellationToken.None);

        Assert.Equal("No se pudo leer la imagen de la página 3.", pagina.Problema);
    }

    [Fact]
    public void Lector_EsLocal()
    {
        var lector = new LectorConOcrLocal(new SinOcrLocal());

        Assert.False(lector.EsExterno);
    }
}
