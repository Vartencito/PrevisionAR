using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>
/// Base de casos en la PC del abogado (ADR 0012). SQLite de verdad, sobre un archivo en una carpeta temporal propia
/// de cada test. Todos los datos son ficticios.
/// </summary>
public sealed class BaseDeCasosTests : IDisposable
{
    private const string Version = "0.4.0-test";

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));

    private string Ruta => Path.Combine(_carpeta, "datos", "casos.db");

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

    private static CasoEnEdicion Caso(string referencia = "Carpeta ficticia 1")
    {
        var caso = new CasoEnEdicion
        {
            Referencia = referencia,
            FechaDeNacimiento = new(1960, 2, 29),
            Sexo = Sexo.Mujer,
            FechaDeCalculo = new(2026, 1, 1),
            TrabajoEnRegimenDiferencial = true,
        };
        caso.Filas.Add(new FilaPeriodo { Empleador = "Empresa A (ficticia)", Desde = new(1990, 1, 1), Hasta = new(2009, 12, 31) });
        caso.Filas.Add(new FilaPeriodo { Empleador = "Autónomo (ficticio)", Desde = new(2010, 1, 1), Tipo = TipoDeServicio.Autonomo, Origen = OrigenDelServicio.SinAportes });
        return caso;
    }

    private static void AssertMismoCaso(CasoEnEdicion esperado, CasoEnEdicion? obtenido)
    {
        Assert.NotNull(obtenido);
        Assert.Equal(ArchivoDeCasos.Guardar(esperado, Version), ArchivoDeCasos.Guardar(obtenido, Version));
    }

    private static string Huella(string ruta) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ruta)));

    [Fact]
    public void Preparar_SinArchivo_CreaLaCarpetaYLaBaseVersion1()
    {
        BaseLista();

        Assert.True(File.Exists(Ruta));
        Assert.Equal(EsquemaDeLaBase.VersionActual, VersionDelArchivo(Ruta));
    }

    [Fact]
    public void Preparar_DosVeces_NoCambiaNada()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso(), Version, null);
        var antes = Huella(Ruta);

        Assert.True(new BaseDeCasos(Ruta, _reloj).Preparar().EstaLista);

        Assert.Equal(antes, Huella(Ruta));
    }

    [Theory]
    [InlineData("caso con períodos")]
    [InlineData("")]
    public void GuardarYAbrir_CasoNuevo_DevuelveElMismoCaso(string referencia)
    {
        var baseDeCasos = BaseLista();
        var caso = Caso(referencia);

        var guardado = baseDeCasos.Guardar(null, caso, Version, null);

        Assert.True(guardado.FueExitoso);
        AssertMismoCaso(caso, baseDeCasos.Abrir(guardado.Id!.Value).Caso);
    }

    [Fact]
    public void GuardarYAbrir_CasoAMedioCargar_LoGuardaTalCual()
    {
        var baseDeCasos = BaseLista();
        var caso = new CasoEnEdicion { Referencia = "A medio cargar" };
        caso.Filas.Add(new FilaPeriodo());
        caso.Filas.Add(new FilaPeriodo { Empleador = "Fechas al revés (ficticio)", Desde = new(2010, 1, 1), Hasta = new(2000, 1, 1) });

        var guardado = baseDeCasos.Guardar(null, caso, Version, null);

        AssertMismoCaso(caso, baseDeCasos.Abrir(guardado.Id!.Value).Caso);
    }

    [Fact]
    public void Guardar_DosVecesElMismoId_ActualizaSinCrearOtro()
    {
        var baseDeCasos = BaseLista();
        var primero = baseDeCasos.Guardar(null, Caso("Antes"), Version, null);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));

        var segundo = baseDeCasos.Guardar(primero.Id, Caso("Después"), Version, primero.ModificadoEl);

        Assert.True(segundo.FueExitoso);
        var fila = Assert.Single(baseDeCasos.Listar());
        Assert.Equal("Después", fila.Referencia);
        Assert.Equal(primero.ModificadoEl, fila.CreadoEl);
        Assert.Equal(segundo.ModificadoEl, fila.ModificadoEl);
        Assert.True(fila.ModificadoEl > fila.CreadoEl);
    }

    [Fact]
    public void Guardar_SinQueAvanceElReloj_CambiaIgualLaFechaDeModificacion()
    {
        var baseDeCasos = BaseLista();
        var primero = baseDeCasos.Guardar(null, Caso(), Version, null);

        var segundo = baseDeCasos.Guardar(primero.Id, Caso(), Version, primero.ModificadoEl);

        Assert.True(segundo.ModificadoEl > primero.ModificadoEl);
    }

    [Fact]
    public void Guardar_ModificadoEnOtraVentana_NoPisaYAvisa()
    {
        var baseDeCasos = BaseLista();
        var primero = baseDeCasos.Guardar(null, Caso("Original"), Version, null);
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        baseDeCasos.Guardar(primero.Id, Caso("Otra ventana"), Version, primero.ModificadoEl);
        var antes = Huella(Ruta);

        var resultado = baseDeCasos.Guardar(primero.Id, Caso("Esta ventana"), Version, primero.ModificadoEl);

        Assert.Equal(BaseDeCasos.MensajeOtraVentana, resultado.Error);
        Assert.Equal(MotivoDeFalla.OtraVentana, resultado.Motivo);
        Assert.Equal(antes, Huella(Ruta));
        Assert.Equal("Otra ventana", Assert.Single(baseDeCasos.Listar()).Referencia);
    }

    [Fact]
    public void Guardar_CasoQueEstaEnLaPapelera_AvisaQueYaNoEsta()
    {
        var baseDeCasos = BaseLista();
        var primero = baseDeCasos.Guardar(null, Caso(), Version, null);
        baseDeCasos.Borrar(primero.Id!.Value);

        var resultado = baseDeCasos.Guardar(primero.Id, Caso(), Version, primero.ModificadoEl);

        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, resultado.Error);
        Assert.Equal(MotivoDeFalla.YaNoEsta, resultado.Motivo);
    }

    [Fact]
    public void Listar_VariosCasos_ElModificadoMasRecientePrimero()
    {
        var baseDeCasos = BaseLista();
        var a = baseDeCasos.Guardar(null, Caso("A"), Version, null);
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        baseDeCasos.Guardar(null, Caso("B"), Version, null);
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        baseDeCasos.Guardar(a.Id, Caso("A editado"), Version, a.ModificadoEl);

        Assert.Equal(["A editado", "B"], baseDeCasos.Listar().Select(c => c.Referencia));
    }

    [Fact]
    public void Borrar_Caso_PasaALaPapeleraYSePuedeRecuperarIgual()
    {
        var baseDeCasos = BaseLista();
        var caso = Caso();
        var guardado = baseDeCasos.Guardar(null, caso, Version, null);

        Assert.Null(baseDeCasos.Borrar(guardado.Id!.Value));

        Assert.Empty(baseDeCasos.Listar());
        var enPapelera = Assert.Single(baseDeCasos.ListarPapelera());
        Assert.Equal(_reloj.GetUtcNow(), enPapelera.BorradoEl);
        Assert.NotNull(baseDeCasos.Abrir(guardado.Id.Value).Error);

        Assert.Null(baseDeCasos.Recuperar(guardado.Id.Value));

        Assert.Empty(baseDeCasos.ListarPapelera());
        AssertMismoCaso(caso, baseDeCasos.Abrir(Assert.Single(baseDeCasos.Listar()).Id).Caso);
    }

    [Theory]
    [InlineData(29 * 24 * 60, 1)]
    [InlineData(30 * 24 * 60 - 1, 1)]
    [InlineData(30 * 24 * 60, 0)]
    public void EliminarVencidos_SegunLosMinutosEnLaPapelera_EliminaALos30Dias(int minutos, int quedan)
    {
        var baseDeCasos = BaseLista();
        var guardado = baseDeCasos.Guardar(null, Caso(), Version, null);
        baseDeCasos.Borrar(guardado.Id!.Value);
        _reloj.Avanzar(TimeSpan.FromMinutes(minutos));

        baseDeCasos.EliminarVencidos();

        Assert.Equal(quedan, baseDeCasos.ListarPapelera().Count);
    }

    [Fact]
    public void EliminarVencidos_CasosActivos_NoLosToca()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso(), Version, null);
        _reloj.Avanzar(TimeSpan.FromDays(400));

        Assert.Equal(0, baseDeCasos.EliminarVencidos());
        Assert.Single(baseDeCasos.Listar());
    }

    [Fact]
    public void EliminarDeLaPapelera_Uno_EliminaSoloEse()
    {
        var baseDeCasos = BaseLista();
        var a = baseDeCasos.Guardar(null, Caso("A"), Version, null);
        var b = baseDeCasos.Guardar(null, Caso("B"), Version, null);
        baseDeCasos.Borrar(a.Id!.Value);
        baseDeCasos.Borrar(b.Id!.Value);

        Assert.Null(baseDeCasos.EliminarDeLaPapelera(a.Id));

        Assert.Equal("B", Assert.Single(baseDeCasos.ListarPapelera()).Referencia);
    }

    [Fact]
    public void EliminarDeLaPapelera_UnCasoActivo_NoLoElimina()
    {
        var baseDeCasos = BaseLista();
        var a = baseDeCasos.Guardar(null, Caso(), Version, null);

        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, baseDeCasos.EliminarDeLaPapelera(a.Id));
        Assert.Single(baseDeCasos.Listar());
    }

    [Fact]
    public void EliminarDeLaPapelera_Nulo_ElCasoNoQuedaEnLosBytesDelArchivo()
    {
        // secure_delete: lo eliminado se sobrescribe; la referencia no puede quedar escondida en el archivo.
        const string marca = "REFERENCIA-UNICA-FICTICIA-7f3a9c";
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Otro caso"), Version, null);
        var guardado = baseDeCasos.Guardar(null, Caso(marca), Version, null);
        Assert.Contains(marca, Encoding.UTF8.GetString(File.ReadAllBytes(Ruta)), StringComparison.Ordinal);
        baseDeCasos.Borrar(guardado.Id!.Value);

        Assert.Null(baseDeCasos.EliminarDeLaPapelera(null));

        Assert.Empty(baseDeCasos.ListarPapelera());
        Assert.Single(baseDeCasos.Listar());
        Assert.DoesNotContain(marca, Encoding.UTF8.GetString(File.ReadAllBytes(Ruta)), StringComparison.Ordinal);
    }

    [Fact]
    public void Guardar_CambiaLaReferencia_LaAnteriorNoQuedaEnElArchivo()
    {
        const string marca = "REFERENCIA-ANTERIOR-FICTICIA-41b2";
        var baseDeCasos = BaseLista();
        var guardado = baseDeCasos.Guardar(null, Caso(marca), Version, null);

        baseDeCasos.Guardar(guardado.Id, Caso("Nueva"), Version, guardado.ModificadoEl);

        Assert.DoesNotContain(marca, Encoding.UTF8.GetString(File.ReadAllBytes(Ruta)), StringComparison.Ordinal);
    }

    [Fact]
    public void Preparar_BaseVersion1EscritaAMano_LaAbreYLeeSusCasos()
    {
        // SQL fijo de la versión 1: NUNCA SE MODIFICA. Garantiza que las bases que ya tienen los abogados sigan abriendo
        // cuando exista la versión 2.
        const string esquemaVersion1 = """
            CREATE TABLE casos (
                id INTEGER PRIMARY KEY, referencia TEXT NOT NULL, contenido TEXT NOT NULL,
                creado_el TEXT NOT NULL, modificado_el TEXT NOT NULL, borrado_el TEXT NULL);
            PRAGMA user_version = 1;
            """;
        var contenido = ArchivoDeCasos.Guardar(Caso("Base vieja"), "0.4.0");
        EscribirBase(esquemaVersion1 + $"""
            INSERT INTO casos (referencia, contenido, creado_el, modificado_el)
            VALUES ('Base vieja', '{contenido.Replace("'", "''", StringComparison.Ordinal)}', '2026-12-01T00:00:00.0000000Z', '2026-12-01T00:00:00.0000000Z');
            """);

        var baseDeCasos = BaseLista();

        var fila = Assert.Single(baseDeCasos.Listar());
        AssertMismoCaso(Caso("Base vieja"), baseDeCasos.Abrir(fila.Id).Caso);
        Assert.Equal(EsquemaDeLaBase.VersionActual, VersionDelArchivo(Ruta));
    }

    [Fact]
    public void Preparar_BaseDeUnaVersionMasNueva_NoLaTocaYAvisa()
    {
        EscribirBase("CREATE TABLE casos (id INTEGER PRIMARY KEY); PRAGMA user_version = 99;");
        var antes = Huella(Ruta);
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);

        Assert.Equal(BaseDeCasos.MensajeBaseMasNueva, baseDeCasos.Preparar().Error);

        Assert.Equal(antes, Huella(Ruta));
        Assert.Empty(baseDeCasos.Listar());
        Assert.Equal(BaseDeCasos.MensajeBaseMasNueva, baseDeCasos.Guardar(null, Caso(), Version, null).Error);
        Assert.Equal(antes, Huella(Ruta));
    }

    [Theory]
    [InlineData("texto")]
    [InlineData("otra-base")]
    [InlineData("sin-tabla-casos")]
    public void Preparar_ArchivoAjeno_NoLoTocaYAvisaConLaRuta(string tipo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        switch (tipo)
        {
            case "texto":
                File.WriteAllText(Ruta, "Esto no es una base de datos.");
                break;
            case "otra-base":
                EscribirBase("CREATE TABLE clientes (id INTEGER PRIMARY KEY);");
                break;
            default:
                EscribirBase("CREATE TABLE otra (id INTEGER PRIMARY KEY); PRAGMA user_version = 1;");
                break;
        }

        var antes = Huella(Ruta);
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);

        var preparacion = baseDeCasos.Preparar();

        Assert.False(preparacion.EstaLista);
        Assert.Contains(Ruta, preparacion.Error, StringComparison.Ordinal);
        Assert.Equal(antes, Huella(Ruta));
    }

    [Fact]
    public void Preparar_ArchivoVacio_CreaLaBase()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        File.WriteAllBytes(Ruta, []);

        Assert.True(new BaseDeCasos(Ruta, _reloj).Preparar().EstaLista);
        Assert.Equal(EsquemaDeLaBase.VersionActual, VersionDelArchivo(Ruta));
    }

    [Fact]
    public void SinPreparar_Operaciones_DevuelvenMensajeYNoCreanElArchivo()
    {
        var baseDeCasos = new BaseDeCasos(Ruta, _reloj);

        Assert.False(baseDeCasos.Guardar(null, Caso(), Version, null).FueExitoso);
        Assert.Empty(baseDeCasos.Listar());
        Assert.NotNull(baseDeCasos.Borrar(1));
        Assert.Equal(0, baseDeCasos.EliminarVencidos());
        Assert.False(File.Exists(Ruta));
    }

    [Fact]
    public void Abrir_ArchivoDeReferenciaVersion1_GuardadoEnLaBase_AbreIgualQueElArchivo()
    {
        // Compatibilidad con el archivo .previsionar.json (ADR 0012, decisión 7): mismo formato en los dos lados.
        var desdeArchivo = ArchivoDeCasos.Abrir(ArchivoDeCasos.Guardar(Caso("Compatibilidad"), "0.1.0")).Caso!;
        var baseDeCasos = BaseLista();

        var guardado = baseDeCasos.Guardar(null, desdeArchivo, Version, null);
        var exportado = ArchivoDeCasos.Guardar(baseDeCasos.Abrir(guardado.Id!.Value).Caso!, Version);

        AssertMismoCaso(desdeArchivo, ArchivoDeCasos.Abrir(exportado).Caso);
    }

    [Fact]
    public void Preparar_GuardadoCortadoAMitad_RecuperaLaBaseSola()
    {
        // Simula un corte de luz a mitad de un guardado: queda un "-journal" pendiente de deshacer.
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso("Antes del corte"), Version, null);
        var copia = Path.Combine(_carpeta, "copia", "casos.db");
        Directory.CreateDirectory(Path.GetDirectoryName(copia)!);
        using (var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Ruta, Pooling = false }.ToString()))
        {
            conexion.Open();
            using var cache = conexion.CreateCommand();
            cache.CommandText = "PRAGMA cache_size = 1";
            cache.ExecuteNonQuery();
            using var transaccion = conexion.BeginTransaction();
            using var comando = conexion.CreateCommand();
            comando.Transaction = transaccion;
            comando.CommandText = "UPDATE casos SET contenido = $grande";
            comando.Parameters.AddWithValue("$grande", new string('x', 200_000));
            comando.ExecuteNonQuery();
            File.Copy(Ruta, copia);
            File.Copy(Ruta + "-journal", copia + "-journal");
        }

        var recuperada = new BaseDeCasos(copia, _reloj);

        Assert.True(recuperada.Preparar().EstaLista, recuperada.Preparacion.Error);
        Assert.Equal("Antes del corte", Assert.Single(recuperada.Listar()).Referencia);
        Assert.NotNull(recuperada.Abrir(recuperada.Listar()[0].Id).Caso);
        Assert.False(File.Exists(copia + "-journal"));
    }

    [Fact]
    public void EliminarVencidos_DistintasAntiguedades_EliminaSoloLosVencidos()
    {
        var baseDeCasos = BaseLista();
        var viejo = baseDeCasos.Guardar(null, Caso("Viejo"), Version, null);
        var nuevo = baseDeCasos.Guardar(null, Caso("Nuevo"), Version, null);
        baseDeCasos.Borrar(viejo.Id!.Value);
        _reloj.Avanzar(TimeSpan.FromDays(20));
        baseDeCasos.Borrar(nuevo.Id!.Value);
        _reloj.Avanzar(TimeSpan.FromDays(10));

        Assert.Equal(1, baseDeCasos.EliminarVencidos());

        Assert.Equal("Nuevo", Assert.Single(baseDeCasos.ListarPapelera()).Referencia);
    }

    [Fact]
    public void ListarPapelera_VariosBorrados_ElBorradoMasRecientePrimero()
    {
        var baseDeCasos = BaseLista();
        var a = baseDeCasos.Guardar(null, Caso("A"), Version, null);
        var b = baseDeCasos.Guardar(null, Caso("B"), Version, null);
        baseDeCasos.Borrar(b.Id!.Value);
        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        baseDeCasos.Borrar(a.Id!.Value);

        Assert.Equal(["A", "B"], baseDeCasos.ListarPapelera().Select(c => c.Referencia));
    }

    [Fact]
    public void Borrar_DosVeces_LaSegundaAvisaYNoCambiaLaFecha()
    {
        var baseDeCasos = BaseLista();
        var guardado = baseDeCasos.Guardar(null, Caso(), Version, null);
        baseDeCasos.Borrar(guardado.Id!.Value);
        var borradoEl = Assert.Single(baseDeCasos.ListarPapelera()).BorradoEl;
        _reloj.Avanzar(TimeSpan.FromDays(5));

        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, baseDeCasos.Borrar(guardado.Id.Value));

        Assert.Equal(borradoEl, Assert.Single(baseDeCasos.ListarPapelera()).BorradoEl);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Recuperar_CasoActivoOInexistente_Avisa(bool existe)
    {
        var baseDeCasos = BaseLista();
        var id = existe ? baseDeCasos.Guardar(null, Caso(), Version, null).Id!.Value : 999;

        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, baseDeCasos.Recuperar(id));
    }

    [Fact]
    public void Abrir_IdInexistente_Avisa()
    {
        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, BaseLista().Abrir(999).Error);
    }

    [Fact]
    public void Guardar_ActualizarSinFechaDeApertura_EsUnErrorDeProgramacion()
    {
        var baseDeCasos = BaseLista();
        var guardado = baseDeCasos.Guardar(null, Caso(), Version, null);

        Assert.Throws<ArgumentException>(() => baseDeCasos.Guardar(guardado.Id, Caso(), Version, null));
    }

    [Fact]
    public void Operaciones_ArchivoBorradoDespuesDePreparar_DevuelvenMensaje()
    {
        var baseDeCasos = BaseLista();
        File.Delete(Ruta);

        Assert.Empty(baseDeCasos.Listar());
        Assert.False(baseDeCasos.Guardar(null, Caso(), Version, null).FueExitoso);
        Assert.NotNull(baseDeCasos.Abrir(1).Error);
    }

    [Fact]
    public void Listar_FechaEditadaAMano_DevuelveVacioSinCortar()
    {
        var baseDeCasos = BaseLista();
        baseDeCasos.Guardar(null, Caso(), Version, null);
        EscribirBase("UPDATE casos SET modificado_el = 'ayer'");

        Assert.Empty(baseDeCasos.Listar());
    }

    [Fact]
    public void Preparar_BaseSqliteSinTablas_CreaElEsquema()
    {
        EscribirBase("PRAGMA user_version = 0; VACUUM;");

        Assert.True(new BaseDeCasos(Ruta, _reloj).Preparar().EstaLista);
        Assert.Equal(EsquemaDeLaBase.VersionActual, VersionDelArchivo(Ruta));
    }

    [Fact]
    public void Preparar_EsquemaYaCreadoPorOtraVentana_NoFalla()
    {
        var primera = new BaseDeCasos(Ruta, _reloj);
        var segunda = new BaseDeCasos(Ruta, _reloj);

        Assert.True(primera.Preparar().EstaLista);
        Assert.True(segunda.Preparar().EstaLista);
    }

    [Fact]
    public void Esquema_Pasos_CubrenTodasLasVersionesAnteriores()
    {
        for (var v = 1; v < EsquemaDeLaBase.VersionActual; v++)
        {
            Assert.True(EsquemaDeLaBase.Pasos.ContainsKey(v), $"Falta el paso de la versión {v} a la {v + 1}.");
        }

        Assert.All(EsquemaDeLaBase.Pasos.Keys, v => Assert.InRange(v, 1, EsquemaDeLaBase.VersionActual - 1));
    }

    [Fact]
    public void AbrirConFecha_CasoGuardado_DevuelveLaFechaDelUltimoGuardado()
    {
        var baseDeCasos = BaseLista();
        var primero = baseDeCasos.Guardar(null, Caso(), Version, null);
        _reloj.Avanzar(TimeSpan.FromMinutes(3));
        var segundo = baseDeCasos.Guardar(primero.Id, Caso("Editado"), Version, primero.ModificadoEl);

        var abierto = baseDeCasos.AbrirConFecha(primero.Id!.Value);

        Assert.Equal("Editado", abierto.Apertura.Caso!.Referencia);
        Assert.Equal(segundo.ModificadoEl, abierto.ModificadoEl);
    }

    [Fact]
    public void AbrirConFecha_IdInexistente_SinFecha()
    {
        var abierto = BaseLista().AbrirConFecha(999);

        Assert.Equal(BaseDeCasos.MensajeYaNoEsta, abierto.Apertura.Error);
        Assert.Null(abierto.ModificadoEl);
    }

    private void EscribirBase(string sql)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        using var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Ruta, Pooling = false }.ToString());
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }

    [Fact]
    public void Preparar_BaseVersion1ConUnCaso_PasaALa2SinPerderElCaso()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        using (var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Ruta, Pooling = false }.ToString()))
        {
            conexion.Open();
            using var crear = conexion.CreateCommand();
            crear.CommandText = EsquemaDeLaBase.CrearVersion1 +
                "INSERT INTO casos (referencia, contenido, creado_el, modificado_el) VALUES ('Caso ficticio', '{}', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');";
            crear.ExecuteNonQuery();
        }

        var baseDeCasos = BaseLista();

        Assert.Equal(2, VersionDelArchivo(Ruta));
        Assert.Single(baseDeCasos.Listar());
        Assert.Empty(baseDeCasos.EnviosExternos());
    }

    [Fact]
    public void RegistrarEnvioExterno_UnEnvio_QuedaConFechaYHuellasSinImagenes()
    {
        var baseDeCasos = BaseLista();

        var error = baseDeCasos.RegistrarEnvioExterno("https://nube.example.com/v1", "modelo-ficticio", "PRPA", ["AAA", "BBB"]);

        Assert.Null(error);
        var envio = Assert.Single(baseDeCasos.EnviosExternos());
        Assert.Equal(_reloj.GetUtcNow(), envio.EnviadoEl);
        Assert.Equal("https://nube.example.com/v1", envio.Destino);
        Assert.Equal("PRPA", envio.TipoDeDocumento);
        Assert.Equal(2, envio.Cantidad);
        Assert.Equal(["AAA", "BBB"], envio.Huellas);
    }

    private static long VersionDelArchivo(string ruta)
    {
        using var conexion = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = ruta, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        conexion.Open();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "PRAGMA user_version";
        return (long)comando.ExecuteScalar()!;
    }

    /// <summary>Reloj que solo avanza cuando el test lo pide.</summary>
    private sealed class RelojFijo(DateTimeOffset inicio) : TimeProvider
    {
        private DateTimeOffset _ahora = inicio;

        public override DateTimeOffset GetUtcNow() => _ahora;

        public void Avanzar(TimeSpan lapso) => _ahora += lapso;
    }
}
