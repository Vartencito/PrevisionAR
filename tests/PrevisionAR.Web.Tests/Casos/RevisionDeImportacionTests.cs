using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Tests.Chat;

namespace PrevisionAR.Web.Tests.Casos;

/// <summary>ADR 0022, decisión 4: vista previa de la importación, sin pisar nada y con duplicados exactos. Datos ficticios.</summary>
public class RevisionDeImportacionTests
{
    private static ArchivoParaImportar Archivo(string nombre, CasoEnEdicion caso) => new(nombre, AperturaDeCaso.Exitosa(caso));

    [Fact]
    public void Revisar_CasoNuevo_SeAgrega()
    {
        var revision = RevisionDeImportacion.Revisar([Archivo("a.json", CasosDePrueba.SinServicios())], []);

        var unico = Assert.Single(revision);
        Assert.Equal(EstadoParaImportar.SeAgrega, unico.Estado);
        Assert.Equal("Lopez ficticio", unico.Referencia);
        Assert.Null(unico.Motivo);
    }

    [Fact]
    public void Revisar_CasoIdenticoAUnoGuardadoConOtraVersion_YaExiste()
    {
        var guardado = ArchivoDeCasos.Guardar(CasosDePrueba.SinServicios(), "0.1.0");

        var revision = RevisionDeImportacion.Revisar([Archivo("a.json", CasosDePrueba.SinServicios())], [guardado]);

        Assert.Equal(EstadoParaImportar.YaExiste, revision[0].Estado);
        Assert.Equal(RevisionDeImportacion.MotivoYaEsta, revision[0].Motivo);
    }

    [Fact]
    public void Revisar_MismoCasoConUnPeriodoDistinto_SeAgrega()
    {
        var distinto = CasosDePrueba.SinServicios();
        distinto.Filas[0].Hasta = new DateOnly(2010, 1, 31);

        var revision = RevisionDeImportacion.Revisar([Archivo("a.json", distinto)], [ArchivoDeCasos.Guardar(CasosDePrueba.SinServicios(), "x")]);

        Assert.Equal(EstadoParaImportar.SeAgrega, revision[0].Estado);
    }

    [Fact]
    public void Revisar_RepetidoEnLaMismaImportacion_ElSegundoYaExiste()
    {
        var revision = RevisionDeImportacion.Revisar(
            [Archivo("a.json", CasosDePrueba.SinServicios()), Archivo("b.json", CasosDePrueba.SinServicios())], []);

        Assert.Equal([EstadoParaImportar.SeAgrega, EstadoParaImportar.YaExiste], revision.Select(r => r.Estado));
        Assert.Equal(RevisionDeImportacion.MotivoRepetido, revision[1].Motivo);
    }

    [Fact]
    public void Revisar_ArchivoQueNoAbre_NoSePuedeConSuMotivo()
    {
        var revision = RevisionDeImportacion.Revisar([new ArchivoParaImportar("x.json", AperturaDeCaso.Fallida("dañado"))], []);

        Assert.Equal(EstadoParaImportar.NoSePuede, revision[0].Estado);
        Assert.Equal("dañado", revision[0].Motivo);
        Assert.Null(revision[0].Caso);
    }

    [Fact]
    public void Revisar_GuardadoQueNoAbre_SeIgnoraAlComparar()
    {
        var revision = RevisionDeImportacion.Revisar([Archivo("a.json", CasosDePrueba.SinServicios())], ["{ dañado"]);

        Assert.Equal(EstadoParaImportar.SeAgrega, revision[0].Estado);
    }

    [Fact]
    public void Revisar_ConAvisos_LosConserva()
    {
        IReadOnlyList<string> avisos = ["Fila 4: la fecha \"31/02/1990\" no existe."];

        var revision = RevisionDeImportacion.Revisar([(Archivo("p.csv", CasosDePrueba.SinServicios()), avisos)], []);

        Assert.Equal(avisos, revision[0].Avisos);
    }
}
