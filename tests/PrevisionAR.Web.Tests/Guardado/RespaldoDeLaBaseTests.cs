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

    private string[] Temporales() =>
        Directory.Exists(Datos) ? Directory.GetFiles(Datos, BaseDeCasos.PrefijoDeTemporales + "*") : [];

    [Fact]
    public void PrepararCopiaParaDescargar_DevuelveUnaBaseValidaQueSeBorraAlCerrar()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Carpeta 1"), Version, null);

        var copia = baseDeCasos.PrepararCopiaParaDescargar();

        Assert.Null(copia.Error);
        Assert.Equal($"PrevisionAR-respaldo-{_reloj.GetLocalNow():yyyy-MM-dd}.db", copia.NombreDeArchivo);
        Assert.Single(Temporales());
        var descargada = Path.Combine(_carpeta, "descargada.db");
        using (var flujo = copia.Contenido!)
        using (var destino = File.Create(descargada))
        {
            flujo.CopyTo(destino);
        }

        Assert.Empty(Temporales());
        Assert.Equal(1, baseDeCasos.RevisarRespaldo(descargada).CasosDelRespaldo);
    }

    [Fact]
    public void PrepararCopiaParaDescargar_BaseNoLista_DevuelveElMotivoSinDejarArchivos()
    {
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);

        var copia = baseDeCasos.PrepararCopiaParaDescargar();

        Assert.Null(copia.Contenido);
        Assert.Equal(baseDeCasos.Preparacion.Error, copia.Error);
        Assert.Empty(Temporales());
    }

    [Fact]
    public async Task RecibirCopiaAsync_CopiaValida_QuedaEsperandoYAlRestaurarSeBorra()
    {
        var baseDeCasos = BaseLista();
        await using var origen = File.OpenRead(Respaldo("R1", "R2"));

        using var copia = await baseDeCasos.RecibirCopiaAsync(origen);

        Assert.True(copia.Revision.SePuedeRestaurar);
        Assert.Equal(2, copia.Revision.CasosDelRespaldo);
        Assert.Single(Temporales());
        Assert.True(baseDeCasos.Restaurar(copia).FueExitosa);
        Assert.Empty(Temporales());
        Assert.Equal(["R1", "R2"], Referencias(baseDeCasos));
        Assert.False(baseDeCasos.Restaurar(copia).FueExitosa);
    }

    [Fact]
    public async Task RecibirCopiaAsync_ArchivoInvalido_NoDejaArchivoDePaso()
    {
        var baseDeCasos = BaseLista();
        await using var origen = new MemoryStream("no es una base"u8.ToArray());

        using var copia = await baseDeCasos.RecibirCopiaAsync(origen);

        Assert.Equal(BaseDeCasos.MensajeNoEsRespaldo, copia.Revision.Error);
        Assert.Empty(Temporales());
        Assert.Equal(BaseDeCasos.MensajeNoEsRespaldo, baseDeCasos.Restaurar(copia).Error);
    }

    [Fact]
    public async Task RecibirCopiaAsync_SubidaCortadaAMitad_NoDejaArchivoDePaso()
    {
        var baseDeCasos = BaseLista();

        await Assert.ThrowsAsync<TaskCanceledException>(() => baseDeCasos.RecibirCopiaAsync(new FlujoQueSeCorta()));

        Assert.Empty(Temporales());
    }

    [Fact]
    public async Task RecibirCopiaAsync_FalloDeLectura_DevuelveMensajeSinDejarArchivoDePaso()
    {
        var baseDeCasos = BaseLista();

        using var copia = await baseDeCasos.RecibirCopiaAsync(new FlujoQueSeCorta(new IOException("supera el máximo")));

        Assert.False(copia.Revision.SePuedeRestaurar);
        Assert.Contains("supera el máximo", copia.Revision.Error);
        Assert.Empty(Temporales());
    }

    [Fact]
    public async Task CopiaRecibida_Dispose_BorraElArchivoDePaso()
    {
        var baseDeCasos = BaseLista();
        await using var origen = File.OpenRead(Respaldo("R1"));
        var copia = await baseDeCasos.RecibirCopiaAsync(origen);

        copia.Dispose();
        copia.Dispose();

        Assert.Empty(Temporales());
    }

    [Fact]
    public void Restaurar_LaCopiaNoPuedeOcuparSuLugar_LaBaseAnteriorVuelve()
    {
        var real = BaseLista();
        real.Guardar(null, Caso("Antes"), Version, null);
        var respaldo = Respaldo("R1");
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj) { MoverArchivo = MoverSalvoDesde(respaldo) };
        baseDeCasos.Preparar();

        var restauracion = baseDeCasos.Restaurar(respaldo);

        Assert.False(restauracion.FueExitosa);
        Assert.Null(restauracion.RutaDeLaBaseAnterior);
        Assert.Contains("No se cambió nada", restauracion.Error);
        Assert.True(baseDeCasos.Preparacion.EstaLista);
        Assert.Equal(["Antes"], Referencias(baseDeCasos));
        Assert.Single(Directory.GetFiles(Datos));
    }

    [Fact]
    public void Restaurar_NiLaCopiaNiLaAnteriorPuedenOcuparSuLugar_DiceDondeQuedaronLosCasos()
    {
        var real = BaseLista();
        real.Guardar(null, Caso("Antes"), Version, null);
        var respaldo = Respaldo("R1");
        var anteriorEsperada = Path.Combine(Datos, $"casos-antes-de-restaurar-{_reloj.GetLocalNow():yyyy-MM-dd-HHmm}.db");
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj) { MoverArchivo = MoverSalvoDesde(respaldo, anteriorEsperada) };
        baseDeCasos.Preparar();

        var restauracion = baseDeCasos.Restaurar(respaldo);

        Assert.False(restauracion.FueExitosa);
        Assert.Equal(anteriorEsperada, restauracion.RutaDeLaBaseAnterior);
        Assert.Contains(anteriorEsperada, restauracion.Error);
        Assert.False(baseDeCasos.Preparacion.EstaLista);
        Assert.False(File.Exists(Ruta));
        var anterior = new BaseDeCasos(anteriorEsperada, _reloj);
        Assert.True(anterior.Preparar().EstaLista);
        Assert.Equal(["Antes"], Referencias(anterior));
    }

    [Fact]
    public void Restaurar_BaseDanadaConJournal_SeLlevaElJournalConLaAnterior()
    {
        Directory.CreateDirectory(Datos);
        File.WriteAllText(Ruta, "base dañada");
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);
        Assert.False(baseDeCasos.Preparar().EstaLista);
        File.WriteAllText(Ruta + "-journal", "journal viejo"); // uno que SQLite no pudo deshacer ni borrar al preparar

        var restauracion = baseDeCasos.Restaurar(Respaldo("R1"));

        Assert.True(restauracion.FueExitosa);
        Assert.Equal(["R1"], Referencias(baseDeCasos));
        Assert.False(File.Exists(Ruta + "-journal"));
        Assert.Equal("journal viejo", File.ReadAllText(restauracion.RutaDeLaBaseAnterior + "-journal"));
    }

    [Fact]
    public void Restaurar_CarpetaConElNombreDeLaAnterior_UsaOtroNombre()
    {
        var baseDeCasos = BaseLista();
        Directory.CreateDirectory(Path.Combine(Datos, $"casos-antes-de-restaurar-{_reloj.GetLocalNow():yyyy-MM-dd-HHmm}.db"));

        var restauracion = baseDeCasos.Restaurar(Respaldo("R1"));

        Assert.True(restauracion.FueExitosa);
        Assert.EndsWith("-2.db", restauracion.RutaDeLaBaseAnterior);
    }

    // Mueve de verdad, salvo desde las rutas dadas: ahí falla como un archivo tomado en Windows.
    private static Action<string, string> MoverSalvoDesde(params string[] rutasQueFallan) => (origen, destino) =>
    {
        if (rutasQueFallan.Contains(origen))
        {
            throw new IOException("El archivo está siendo usado por otro proceso (simulado).");
        }

        File.Move(origen, destino);
    };

    /// <summary>Flujo que entrega unos bytes y después falla: una subida cortada o que supera el máximo.</summary>
    private sealed class FlujoQueSeCorta(Exception? falla = null) : Stream
    {
        private bool _entrego;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_entrego)
            {
                _entrego = true;
                buffer.Span[0] = 1;
                return ValueTask.FromResult(1);
            }

            throw falla ?? new TaskCanceledException("La conexión se cortó (simulado).");
        }
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }
}
