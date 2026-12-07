using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Tests.Chat;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0022: los casos que se exportan, leídos de la base tal como están. SQLite de verdad, datos ficticios.</summary>
public sealed class ContenidosActivosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));
    private readonly RelojQueAvanza _reloj = new(CasosDePrueba.Base);

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    /// <summary>ADR 0022: lo que se exporta son los casos activos tal como están guardados, del creado primero al último.</summary>
    [Fact]
    public void ContenidosActivos_CasosGuardadosYUnoEnLaPapelera_SoloActivosEnOrdenDeCreacionYSinAbrir()
    {
        var baseDeCasos = new BaseDeCasos(Path.Combine(_carpeta, "casos.db"), _reloj);
        Assert.True(baseDeCasos.Preparar().EstaLista);
        var primero = baseDeCasos.Guardar(null, CasosDePrueba.SinServicios("Primero"), "0.0.0-test", null);
        _reloj.Avanzar();
        var segundo = baseDeCasos.Guardar(null, CasosDePrueba.ConSuperposicion("Segundo"), "0.0.0-test", null);
        _reloj.Avanzar();
        var borrado = baseDeCasos.Guardar(null, CasosDePrueba.SinServicios("Borrado"), "0.0.0-test", null);
        baseDeCasos.Borrar(borrado.Id!.Value);
        _reloj.Avanzar();
        baseDeCasos.Guardar(primero.Id, CasosDePrueba.SinServicios("Primero, modificado"), "0.0.0-test", primero.ModificadoEl);

        var contenidos = baseDeCasos.ContenidosActivos().Casos;

        Assert.Equal([primero.Id!.Value, segundo.Id!.Value], contenidos.Select(c => c.Id));
        Assert.Equal(["Primero, modificado", "Segundo"], contenidos.Select(c => c.Referencia));
        Assert.Equal(PrevisionAR.Web.Casos.ArchivoDeCasos.Guardar(CasosDePrueba.ConSuperposicion("Segundo"), "0.0.0-test"), contenidos[1].Contenido);
        Assert.Equal(CasosDePrueba.Base, contenidos[0].CreadoEl);
        Assert.True(contenidos[0].ModificadoEl > contenidos[0].CreadoEl);
    }

    [Fact]
    public void ContenidosActivos_BaseNoLista_ErrorYNingunCaso()
    {
        var baseDeCasos = new BaseDeCasos(Path.Combine(_carpeta, "casos.db"), _reloj);

        var contenidos = baseDeCasos.ContenidosActivos();

        Assert.Empty(contenidos.Casos);
        Assert.False(contenidos.SePudoLeer);
        Assert.NotNull(contenidos.Error);
    }

    private sealed class RelojQueAvanza(DateTimeOffset inicio) : TimeProvider
    {
        private DateTimeOffset _ahora = inicio;

        public override DateTimeOffset GetUtcNow() => _ahora;

        public void Avanzar() => _ahora += TimeSpan.FromMinutes(1);
    }
}
