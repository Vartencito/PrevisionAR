using PrevisionAR.Asistente.Envios;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Texto de un PDF que mezcla páginas con texto y escaneadas (ADR 0019). Lector falso, datos ficticios.</summary>
public class LectorDeDocumentosTests
{
    private sealed class LectorFalso(EstadoDelLector? estado = null) : ILectorDeImagenes
    {
        public List<int> Leidas { get; } = [];

        public string Descripcion => "lector falso";

        public bool EsExterno => false;

        public Task<EstadoDelLector> Comprobar(CancellationToken cancelacion) => Task.FromResult(estado ?? new EstadoDelLector.Listo());

        public Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion)
        {
            Leidas.Add(imagen.NumeroDePagina);
            return Task.FromResult(imagen.NumeroDePagina == 4
                ? new PaginaLeida(4, [], "No se pudo leer la imagen de la página 4.")
                : new PaginaLeida(imagen.NumeroDePagina, [$"renglón escaneado {imagen.NumeroDePagina}"], null));
        }
    }

    private static PaginaDePdf Escaneada(int numero) => new(numero, []) { Imagen = new ImagenDePagina(numero, [1], FormatoDeImagen.Png) };

    [Fact]
    public async Task Leer_PaginasMezcladas_JuntaElTextoEnOrdenYSoloLeeLasEscaneadas()
    {
        var pdf = new LecturaDePdf([new PaginaDePdf(1, ["texto 1"]), Escaneada(2), new PaginaDePdf(3, ["texto 3"]), Escaneada(4), new PaginaDePdf(5, [])], null);
        var lector = new LectorFalso();
        var avances = new List<(int, int)>();

        var documento = await LectorDeDocumentos.Leer(pdf, lector, new ProgresoInmediato(avances), CancellationToken.None);

        Assert.Equal(["texto 1", "renglón escaneado 2", "texto 3"], documento.Lineas);
        Assert.Equal([2, 4], lector.Leidas);
        Assert.Equal(3, documento.PaginasEscaneadas);
        Assert.Equal(1, documento.PaginasLeidasConElLector);
        Assert.Equal(["No se pudo leer la imagen de la página 4.", "La página 5 no tiene texto ni una imagen que se pueda leer."], documento.Problemas);
        Assert.Equal([(1, 3), (2, 3)], avances);
    }

    [Fact]
    public async Task Leer_PdfConTexto_NoUsaElLector()
    {
        var lector = new LectorFalso();

        var documento = await LectorDeDocumentos.Leer(new LecturaDePdf([new PaginaDePdf(1, ["a", "b"])], null), lector, null, CancellationToken.None);

        Assert.Equal("a\nb", documento.Texto);
        Assert.Empty(lector.Leidas);
        Assert.Equal(0, documento.PaginasLeidasConElLector);
    }

    [Fact]
    public async Task Leer_LectorNoDisponible_LoDiceUnaVezSinLeerPaginas()
    {
        var pdf = new LecturaDePdf([new PaginaDePdf(1, ["texto 1"]), Escaneada(2), Escaneada(3)], null);
        var lector = new LectorFalso(new EstadoDelLector.NoDisponible("Falta el idioma español.", ["Instálelo."]));

        var documento = await LectorDeDocumentos.Leer(pdf, lector, null, CancellationToken.None);

        Assert.Empty(lector.Leidas);
        Assert.Equal(["texto 1"], documento.Lineas);
        Assert.Equal(["No se pudieron leer las 2 páginas escaneadas: Falta el idioma español. Instálelo."], documento.Problemas);
        Assert.Equal(0, documento.PaginasLeidasConElLector);
    }

    [Fact]
    public async Task Leer_Cancelado_Lanza()
    {
        using var cancelacion = new CancellationTokenSource();
        await cancelacion.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            LectorDeDocumentos.Leer(new LecturaDePdf([Escaneada(1)], null), new LectorFalso(), null, cancelacion.Token));
    }

    // Progress<T> avisa en otro hilo; para el test hace falta que avise en el momento.
    private sealed class ProgresoInmediato(List<(int, int)> avances) : IProgress<(int Pagina, int Total)>
    {
        public void Report((int Pagina, int Total) value) => avances.Add(value);
    }
}
