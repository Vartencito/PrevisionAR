using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>ADR 0017, PR 3: todos los casos activos de la base, en una consulta, para el chat. Datos ficticios.</summary>
public sealed class AbrirActivosTests : IDisposable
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

    [Fact]
    public void AbrirActivos_CasosGuardadosYUnoEnLaPapelera_SoloLosActivosDelMasReciente()
    {
        var baseDeCasos = new BaseDeCasos(Path.Combine(_carpeta, "casos.db"), _reloj);
        Assert.True(baseDeCasos.Preparar().EstaLista);
        var primero = baseDeCasos.Guardar(null, CasosDePrueba.SinServicios("Primero"), "0.0.0-test", null);
        _reloj.Avanzar();
        var segundo = baseDeCasos.Guardar(null, CasosDePrueba.ConSuperposicion("Segundo"), "0.0.0-test", null);
        _reloj.Avanzar();
        var borrado = baseDeCasos.Guardar(null, CasosDePrueba.SinServicios("Borrado"), "0.0.0-test", null);
        baseDeCasos.Borrar(borrado.Id!.Value);

        var activos = baseDeCasos.AbrirActivos();

        Assert.Equal([segundo.Id!.Value, primero.Id!.Value], activos.Select(a => a.Id));
        Assert.Equal(["Segundo", "Primero"], activos.Select(a => a.Apertura.Caso!.Referencia));
        Assert.Equal(segundo.ModificadoEl, activos[0].ModificadoEl);
    }

    [Fact]
    public void AbrirActivos_BaseNoLista_ListaVacia()
    {
        var baseDeCasos = new BaseDeCasos(Path.Combine(_carpeta, "casos.db"), _reloj);

        Assert.Empty(baseDeCasos.AbrirActivos());
    }

    private sealed class RelojQueAvanza(DateTimeOffset inicio) : TimeProvider
    {
        private DateTimeOffset _ahora = inicio;

        public override DateTimeOffset GetUtcNow() => _ahora;

        public void Avanzar() => _ahora += TimeSpan.FromMinutes(1);
    }
}
