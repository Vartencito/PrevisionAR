using Microsoft.Data.Sqlite;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>
/// Copia de seguridad y restauración de la base de casos (ADR 0012, decisión 6, R2). SQLite de verdad en una carpeta
/// temporal propia de cada test. Todos los datos son ficticios.
/// </summary>
public sealed class RespaldoDeLaBaseTests : IDisposable
{
    private const string Version = "0.4.0-test";

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));
    private readonly TimeProvider _reloj = new RelojFijo(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));

    private string Datos => Path.Combine(_carpeta, "datos");

    private string Ruta => Path.Combine(Datos, "casos.db");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    private BaseDeCasos BaseLista()
    {
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);
        Assert.True(baseDeCasos.Preparar().EstaLista);
        return baseDeCasos;
    }

    private static CasoEnEdicion Caso(string referencia) => new() { Referencia = referencia };

    private static string[] Referencias(BaseDeCasos baseDeCasos) => baseDeCasos.Listar().Select(c => c.Referencia).Order().ToArray();

    // Arma una copia de seguridad con los casos dados, desde otra base, y devuelve su ruta.
    private string Respaldo(params string[] referencias)
    {
        var otra = new BaseDeCasos(Path.Combine(_carpeta, "otra-" + Guid.NewGuid().ToString("N"), "casos.db"), _reloj);
        Assert.True(otra.Preparar().EstaLista);
        foreach (var referencia in referencias)
        {
            otra.Guardar(null, Caso(referencia), Version, null);
        }

        var ruta = Path.Combine(_carpeta, "respaldo-" + Guid.NewGuid().ToString("N") + ".db");
        Assert.Null(otra.CopiarA(ruta));
        return ruta;
    }

    private static void EjecutarSql(string ruta, string sql)
    {
        using var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = ruta, Pooling = false }.ToString());
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }

    [Fact]
    public void CopiarA_BaseConCasosYPapelera_LaCopiaTieneTodoYMismaVersion()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Carpeta 1"), Version, null);
        var borrado = baseDeCasos.Guardar(null, Caso("Carpeta 2"), Version, null);
        baseDeCasos.Borrar(borrado.Id!.Value);
        var destino = Path.Combine(_carpeta, "copia.db");

        Assert.Null(baseDeCasos.CopiarA(destino));

        var copia = new BaseDeCasos(destino, _reloj);
        Assert.True(copia.Preparar().EstaLista);
        Assert.Equal(["Carpeta 1"], Referencias(copia));
        Assert.Equal(["Carpeta 2"], copia.ListarPapelera().Select(c => c.Referencia));
    }

    [Fact]
    public void CopiarA_DestinoQueYaExiste_DevuelveMensajeYNoLoPisa()
    {
        var baseDeCasos = BaseLista();
        var destino = Path.Combine(_carpeta, "ya-existe.db");
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(destino, "no tocar");

        Assert.NotNull(baseDeCasos.CopiarA(destino));
        Assert.Equal("no tocar", File.ReadAllText(destino));
    }

    [Fact]
    public void CopiarA_BaseNoLista_DevuelveElMotivo()
    {
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);

        Assert.Equal(baseDeCasos.Preparacion.Error, baseDeCasos.CopiarA(Path.Combine(_carpeta, "copia.db")));
    }

    [Fact]
    public void RevisarRespaldo_CopiaValida_CuentaLosCasosDeCadaLadoSinLaPapelera()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Actual"), Version, null);
        var borrado = baseDeCasos.Guardar(null, Caso("En papelera"), Version, null);
        baseDeCasos.Borrar(borrado.Id!.Value);

        var revision = baseDeCasos.RevisarRespaldo(Respaldo("R1", "R2", "R3"));

        Assert.True(revision.SePuedeRestaurar);
        Assert.Equal(3, revision.CasosDelRespaldo);
        Assert.Equal(1, revision.CasosActuales);
    }

    [Theory]
    [InlineData("texto")]
    [InlineData("vacio")]
    [InlineData("otra-base")]
    [InlineData("no-existe")]
    public void RevisarRespaldo_ArchivoQueNoEsUnRespaldo_NoSePuedeRestaurar(string tipo)
    {
        var baseDeCasos = BaseLista();
        Directory.CreateDirectory(_carpeta);
        var ruta = Path.Combine(_carpeta, "elegido.db");
        switch (tipo)
        {
            case "texto":
                File.WriteAllText(ruta, "Esto no es una base de datos.");
                break;
            case "vacio":
                File.WriteAllBytes(ruta, []);
                break;
            case "otra-base":
                EjecutarSql(ruta, "PRAGMA user_version = 1; CREATE TABLE clientes (id INTEGER)");
                break;
        }

        var revision = baseDeCasos.RevisarRespaldo(ruta);

        Assert.False(revision.SePuedeRestaurar);
        Assert.Equal(BaseDeCasos.MensajeNoEsRespaldo, revision.Error);
    }

    [Fact]
    public void RevisarRespaldo_DeUnaVersionMasNueva_NoSePuedeRestaurar()
    {
        var baseDeCasos = BaseLista();
        var respaldo = Respaldo("R1");
        EjecutarSql(respaldo, $"PRAGMA user_version = {EsquemaDeLaBase.VersionActual + 1}");

        Assert.Equal(BaseDeCasos.MensajeRespaldoMasNuevo, baseDeCasos.RevisarRespaldo(respaldo).Error);
    }

    [Fact]
    public void RevisarRespaldo_NoModificaElArchivo()
    {
        var baseDeCasos = BaseLista();
        var respaldo = Respaldo("R1");
        var antes = File.ReadAllBytes(respaldo);

        baseDeCasos.RevisarRespaldo(respaldo);

        Assert.Equal(antes, File.ReadAllBytes(respaldo));
    }

    [Fact]
    public void Restaurar_CopiaValida_ReemplazaLosCasosYGuardaLaBaseAnteriorAlLado()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Antes"), Version, null);
        var respaldo = Respaldo("R1", "R2");

        var restauracion = baseDeCasos.Restaurar(respaldo);

        Assert.True(restauracion.FueExitosa);
        Assert.Equal(["R1", "R2"], Referencias(baseDeCasos));
        Assert.False(File.Exists(respaldo));
        var nombreEsperado = $"casos-antes-de-restaurar-{_reloj.GetLocalNow():yyyy-MM-dd-HHmm}.db";
        Assert.Equal(Path.Combine(Datos, nombreEsperado), restauracion.RutaDeLaBaseAnterior);
        var anterior = new BaseDeCasos(restauracion.RutaDeLaBaseAnterior!, _reloj);
        Assert.True(anterior.Preparar().EstaLista);
        Assert.Equal(["Antes"], Referencias(anterior));
    }

    [Fact]
    public void Restaurar_DosVecesEnElMismoMinuto_NoPisaLaBaseAnterior()
    {
        var baseDeCasos = BaseLista();

        var primera = baseDeCasos.Restaurar(Respaldo("R1"));
        var segunda = baseDeCasos.Restaurar(Respaldo("R2"));

        Assert.NotEqual(primera.RutaDeLaBaseAnterior, segunda.RutaDeLaBaseAnterior);
        Assert.EndsWith("-2.db", segunda.RutaDeLaBaseAnterior);
        Assert.True(File.Exists(primera.RutaDeLaBaseAnterior));
        Assert.Equal(["R2"], Referencias(baseDeCasos));
    }

    [Fact]
    public void Restaurar_ArchivoInvalido_NoCambiaNada()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Antes"), Version, null);
        var antes = File.ReadAllBytes(Ruta);
        var invalido = Path.Combine(_carpeta, "invalido.db");
        File.WriteAllText(invalido, "basura");

        var restauracion = baseDeCasos.Restaurar(invalido);

        Assert.False(restauracion.FueExitosa);
        Assert.Null(restauracion.RutaDeLaBaseAnterior);
        Assert.Equal(antes, File.ReadAllBytes(Ruta));
        Assert.Single(Directory.GetFiles(Datos));
    }

    [Fact]
    public void Restaurar_BaseActualDanada_RestauraIgual()
    {
        Directory.CreateDirectory(Datos);
        File.WriteAllText(Ruta, "base dañada");
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);
        Assert.False(baseDeCasos.Preparar().EstaLista);
        var respaldo = Respaldo("R1");

        Assert.Null(baseDeCasos.RevisarRespaldo(respaldo).CasosActuales);
        var restauracion = baseDeCasos.Restaurar(respaldo);

        Assert.True(restauracion.FueExitosa);
        Assert.True(baseDeCasos.Preparacion.EstaLista);
        Assert.Equal(["R1"], Referencias(baseDeCasos));
        Assert.Equal("base dañada", File.ReadAllText(restauracion.RutaDeLaBaseAnterior!));
    }

    [Fact]
    public void Restaurar_ConUnGuardadoEnCurso_NoCambiaNada()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Antes"), Version, null);
        File.WriteAllBytes(Ruta + "-journal", []);
        var respaldo = Respaldo("R1");

        var restauracion = baseDeCasos.Restaurar(respaldo);

        Assert.False(restauracion.FueExitosa);
        Assert.True(File.Exists(respaldo));
        File.Delete(Ruta + "-journal");
        Assert.Equal(["Antes"], Referencias(baseDeCasos));
    }

    [Fact]
    public void BorrarTemporales_DejaSoloLosArchivosQueNoSonDePaso()
    {
        var baseDeCasos = BaseLista();
        var temporal = baseDeCasos.NuevaRutaTemporal();
        File.WriteAllText(temporal, "a medio descargar");
        var ajeno = Path.Combine(Datos, "notas.txt");
        File.WriteAllText(ajeno, "no tocar");

        baseDeCasos.BorrarTemporales();

        Assert.Equal(Datos, Path.GetDirectoryName(temporal));
        Assert.StartsWith(BaseDeCasos.PrefijoDeTemporales, Path.GetFileName(temporal));
        Assert.False(File.Exists(temporal));
        Assert.True(File.Exists(ajeno));
        Assert.True(File.Exists(Ruta));
    }

    [Fact]
    public void BorrarTemporales_SinCarpeta_NoFalla()
    {
        new BaseDeCasos(Ruta, _reloj).BorrarTemporales();

        Assert.False(Directory.Exists(Datos));
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }
}
