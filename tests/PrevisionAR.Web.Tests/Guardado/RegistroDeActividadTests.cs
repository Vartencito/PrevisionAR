using Microsoft.Extensions.Logging;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0020: el registro de actividad escribe un archivo por día, filtra lo que anota y borra lo viejo.</summary>
public sealed class RegistroDeActividadTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 6, 19, 22, 36, 123, TimeSpan.Zero));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    private RegistroDeActividad Crear(OpcionesDelRegistro? opciones = null) =>
        new(_carpeta, opciones ?? OpcionesDelRegistro.PorDefecto, _reloj);

    [Fact]
    public void Linea_ConError_FormatoFijoConElErrorDebajoConSangria()
    {
        var momento = new DateTimeOffset(2026, 12, 6, 19, 22, 36, 123, TimeSpan.Zero);

        var linea = RegistroDeActividad.Linea(momento, LogLevel.Information, "PrevisionAR.Web.Components.Pages.Home", "Cómputo\r\nhecho", new InvalidOperationException("falla"));

        var renglones = linea.Split(Environment.NewLine);
        Assert.Equal("2026-12-06 19:22:36.123 INFO  Home: Cómputo hecho", renglones[0]);
        Assert.StartsWith("    System.InvalidOperationException: falla", renglones[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Linea_CategoriaDeNet_QuedaCompleta()
    {
        var linea = RegistroDeActividad.Linea(DateTimeOffset.UnixEpoch, LogLevel.Warning, "Microsoft.AspNetCore.Server", "aviso", null);

        Assert.Contains(" AVISO Microsoft.AspNetCore.Server: aviso", linea, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("PrevisionAR.Web.Lectura", LogLevel.Information, false, true)]
    [InlineData("PrevisionAR.Web.Lectura", LogLevel.Debug, false, false)]
    [InlineData("PrevisionAR.Web.Lectura", LogLevel.Debug, true, true)]
    [InlineData("PrevisionAR.Web.Lectura", LogLevel.Trace, true, false)]
    [InlineData("Microsoft.AspNetCore.Hosting", LogLevel.Information, true, false)]
    [InlineData("Microsoft.AspNetCore.Hosting", LogLevel.Warning, false, true)]
    [InlineData("PrevisionAR.Web.Lectura", LogLevel.None, true, false)]
    public void Anota_SegunCategoriaNivelYDetalle(string categoria, LogLevel nivel, bool detallado, bool esperado)
    {
        Assert.Equal(esperado, Crear(new OpcionesDelRegistro(true, detallado)).Anota(categoria, nivel));
    }

    [Fact]
    public void Anota_Desactivado_NadaYNoCreaLaCarpeta()
    {
        var registro = Crear(new OpcionesDelRegistro(false, true));

        Anotar(registro.CreateLogger("PrevisionAR.Programa"), "no se anota", LogLevel.Error);

        Assert.False(registro.Anota("PrevisionAR.Programa", LogLevel.Critical));
        Assert.False(Directory.Exists(registro.Carpeta));
    }

    [Fact]
    public void Log_Activado_EscribeEnElArchivoDelDia()
    {
        var registro = Crear();

        Anotar(registro.CreateLogger("PrevisionAR.Programa"), "Programa abierto");

        var ruta = Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log");
        Assert.Equal("2026-12-06 19:22:36.123 INFO  Programa: Programa abierto" + Environment.NewLine, File.ReadAllText(ruta));
        Assert.Equal((byte)'2', File.ReadAllBytes(ruta)[0]); // sin marca BOM al principio
    }

    [Fact]
    public void Aplicar_Desactivar_DejaDeAnotarAlInstante()
    {
        var registro = Crear();
        var escritor = registro.CreateLogger("PrevisionAR.Programa");
        Anotar(escritor, "uno");

        registro.Aplicar(new OpcionesDelRegistro(false, false));
        Anotar(escritor, "dos");

        Assert.DoesNotContain("dos", File.ReadAllText(Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log")), StringComparison.Ordinal);
    }

    [Fact]
    public void Log_LlegaAlTope_AnotaElAvisoUnaVezYNadaMas()
    {
        var registro = Crear();
        Directory.CreateDirectory(registro.Carpeta);
        var ruta = Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log");
        File.WriteAllText(ruta, new string('x', (int)RegistroDeActividad.TamanioMaximoPorDia - 10));
        var escritor = registro.CreateLogger("PrevisionAR.Programa");

        Anotar(escritor, "una línea que ya no entra");
        Anotar(escritor, "otra");

        var final = File.ReadAllText(ruta)[((int)RegistroDeActividad.TamanioMaximoPorDia - 10)..];
        Assert.Contains("llegó a 10 MB", final, StringComparison.Ordinal);
        Assert.DoesNotContain("otra", final, StringComparison.Ordinal);
        Assert.DoesNotContain("ya no entra", final, StringComparison.Ordinal);
    }

    [Fact]
    public void BorrarViejos_MasDeCatorceDias_LosBorraYDejaLosDemas()
    {
        var registro = Crear();
        Directory.CreateDirectory(registro.Carpeta);
        foreach (var nombre in new[] { "previsionar-2026-11-21.log", "previsionar-2026-11-22.log", "previsionar-2026-12-06.log", "otro.txt" })
        {
            File.WriteAllText(Path.Combine(registro.Carpeta, nombre), "x");
        }

        registro.BorrarViejos();

        Assert.Equal(["previsionar-2026-12-06.log", "previsionar-2026-11-22.log"], registro.Archivos().Select(a => a.Nombre));
        Assert.True(File.Exists(Path.Combine(registro.Carpeta, "otro.txt")));
    }

    [Fact]
    public void LeerLosMasRecientes_DelMasNuevoAlMasViejo_SoloLaCantidadPedida()
    {
        var registro = Crear();
        Directory.CreateDirectory(registro.Carpeta);
        for (var dia = 1; dia <= 6; dia++)
        {
            File.WriteAllText(Path.Combine(registro.Carpeta, $"previsionar-2026-12-0{dia}.log"), $"día {dia}");
        }

        var leidos = registro.LeerLosMasRecientes(4);

        Assert.Equal(["previsionar-2026-12-06.log", "previsionar-2026-12-05.log", "previsionar-2026-12-04.log", "previsionar-2026-12-03.log"], leidos.Select(l => l.Nombre));
        Assert.Equal("día 6", leidos[0].Texto);
    }

    [Fact]
    public void LeerLosMasRecientes_ArchivoMasLargoQueElMaximo_ElFinalDesdeUnaLineaEntera()
    {
        var registro = Crear();
        Directory.CreateDirectory(registro.Carpeta);
        var lineas = string.Concat(Enumerable.Range(1, 1000).Select(n => $"línea {n:0000}\n"));
        File.WriteAllText(Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log"), lineas);

        var (_, texto) = Assert.Single(registro.LeerLosMasRecientes(4, maximoDeBytes: 100));

        Assert.EndsWith("línea 1000\n", texto, StringComparison.Ordinal);
        Assert.StartsWith("línea ", texto, StringComparison.Ordinal);
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(texto) <= 100);
    }

    [Fact]
    public void Log_CambioDeDiaConElProgramaAbierto_ArchivoNuevo()
    {
        var registro = Crear();
        var escritor = registro.CreateLogger("PrevisionAR.Programa");
        Anotar(escritor, "hoy");

        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        Anotar(escritor, "mañana");

        Assert.Equal(["previsionar-2026-12-07.log", "previsionar-2026-12-06.log"], registro.Archivos().Select(a => a.Nombre));
        Assert.Contains("mañana", File.ReadAllText(Path.Combine(registro.Carpeta, "previsionar-2026-12-07.log")), StringComparison.Ordinal);
    }

    [Fact]
    public void Log_DesdeVariosHilos_NoPierdeLineas()
    {
        var registro = Crear();
        var escritor = registro.CreateLogger("PrevisionAR.Programa");

        Parallel.For(0, 200, n => Anotar(escritor, $"línea {n}"));

        Assert.Equal(200, File.ReadAllLines(Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log")).Length);
    }

    [Fact]
    public void Log_ConElArchivoAbiertoPorOtraCopia_NoPierdeLaLinea()
    {
        var registro = Crear();
        Directory.CreateDirectory(registro.Carpeta);
        var ruta = Path.Combine(registro.Carpeta, "previsionar-2026-12-06.log");
        using (new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
        {
            Anotar(registro.CreateLogger("PrevisionAR.Programa"), "con otra copia abierta");
        }

        Assert.Contains("con otra copia abierta", File.ReadAllText(ruta), StringComparison.Ordinal);
    }

    [Fact]
    public void LeerLosMasRecientes_SinCarpeta_Vacio()
    {
        Assert.Empty(Crear().LeerLosMasRecientes(4));
    }

    [Fact]
    public void BorrarTodo_ConArchivos_NoQuedaNinguno()
    {
        var registro = Crear();
        Anotar(registro.CreateLogger("PrevisionAR.Programa"), "algo");

        var quedan = registro.BorrarTodo();

        Assert.Equal(0, quedan);
        Assert.Empty(registro.Archivos());
    }

    [Fact]
    public void Carpeta_EnDesarrollo_OtraCarpeta()
    {
        var registro = new RegistroDeActividad(_carpeta, OpcionesDelRegistro.PorDefecto, _reloj, esDesarrollo: true);

        Assert.Equal(Path.Combine(_carpeta, "registro-desarrollo"), registro.Carpeta);
    }

    [Theory]
    [InlineData("previsionar-2026-12-06.log", true)]
    [InlineData("previsionar-2026-13-06.log", false)]
    [InlineData("previsionar-hoy.log", false)]
    [InlineData("instalacion.log", false)]
    public void DiaDelNombre_SoloNombresDeRegistro(string nombre, bool esDeRegistro)
    {
        Assert.Equal(esDeRegistro, RegistroDeActividad.DiaDelNombre(nombre) is not null);
    }

    // Directo a ILogger.Log: en los tests no hace falta un [LoggerMessage] por cada línea (CA1848).
    private static void Anotar(ILogger escritor, string mensaje, LogLevel nivel = LogLevel.Information) =>
        escritor.Log(nivel, default, mensaje, null, (texto, _) => texto);

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public DateTimeOffset Ahora { get; set; } = ahora;

        public override DateTimeOffset GetUtcNow() => Ahora;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
