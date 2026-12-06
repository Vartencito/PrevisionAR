using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace PrevisionAR.Web.Guardado;

/// <summary>Un archivo de registro que está en la carpeta, para mostrarlo en Configuración.</summary>
public sealed record ArchivoDeRegistro(string Nombre, DateOnly Dia, long Tamanio);

/// <summary>
/// Registro de actividad (ADR 0020): escribe en <c>%LOCALAPPDATA%\PrevisionAR\registro\</c> un archivo por día con
/// los pasos del programa y sus errores. Es un proveedor de <see cref="ILogger"/>: el resto del programa registra con
/// <c>ILogger&lt;T&gt;</c>, como cualquier aplicación de .NET, y nunca toca el disco.
///
/// Nunca corta una tarea: si no puede escribir (disco lleno, permisos), sigue sin registrar. Los mensajes los escribe el
/// programa con cantidades y estados, no con datos de clientes (decisión 1 del ADR).
/// </summary>
public sealed partial class RegistroDeActividad : ILoggerProvider
{
    public const string NombreDeLaCarpeta = "registro";

    public const string NombreDeDesarrollo = "registro-desarrollo";

    /// <summary>Los archivos más viejos que esto se borran al arrancar.</summary>
    public const int DiasQueSeGuardan = 14;

    /// <summary>Tope de un día: al llegar se anota una línea que lo dice y no se escribe más ese día.</summary>
    public const long TamanioMaximoPorDia = 10 * 1024 * 1024;

    private const string Prefijo = "previsionar-";
    private const string Extension = ".log";

    // UTF-8 sin la marca inicial (BOM): el archivo se lee bien en el Bloc de notas y en el correo.
    private static readonly UTF8Encoding SinMarca = new(encoderShouldEmitUTF8Identifier: false);

    private readonly TimeProvider _reloj;
    private readonly Lock _cerrojo = new();
    private volatile OpcionesDelRegistro _opciones;

    // Lo escrito hoy, para no consultar el tamaño del archivo en cada línea.
    private DateOnly? _diaActual;
    private long _bytesDelDia;
    private bool _llenoHoy;

    public RegistroDeActividad(string carpetaDeDatos, OpcionesDelRegistro opciones, TimeProvider reloj, bool esDesarrollo = false)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        Carpeta = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDeLaCarpeta);
        _opciones = opciones;
        _reloj = reloj;
    }

    public string Carpeta { get; }

    public OpcionesDelRegistro Opciones => _opciones;

    /// <summary>Cambia las opciones al instante (Configuración), sin reiniciar el programa.</summary>
    public void Aplicar(OpcionesDelRegistro opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        _opciones = opciones;
    }

    public ILogger CreateLogger(string categoryName) => new Escritor(this, categoryName);

    public void Dispose()
    {
        // Cada línea se escribe y se cierra el archivo: no queda nada abierto.
    }

    /// <summary>Qué se anota: lo del programa desde Information (Debug si es detallado); lo de .NET, solo avisos y errores.</summary>
    public bool Anota(string categoria, LogLevel nivel)
    {
        var opciones = _opciones;
        if (!opciones.Activado || nivel == LogLevel.None)
        {
            return false;
        }

        var esDelPrograma = categoria.StartsWith("PrevisionAR", StringComparison.Ordinal);
        var minimo = esDelPrograma ? (opciones.Detallado ? LogLevel.Debug : LogLevel.Information) : LogLevel.Warning;
        return nivel >= minimo;
    }

    /// <summary>Borra los archivos de más de <see cref="DiasQueSeGuardan"/> días. Lo que no se puede borrar queda para la próxima.</summary>
    public void BorrarViejos()
    {
        var limite = Hoy().AddDays(-DiasQueSeGuardan);
        foreach (var archivo in Archivos().Where(a => a.Dia < limite))
        {
            BorrarSinFallar(Path.Combine(Carpeta, archivo.Nombre));
        }
    }

    /// <summary>Los archivos de registro de la carpeta, del más nuevo al más viejo. Vacío si no hay carpeta.</summary>
    public IReadOnlyList<ArchivoDeRegistro> Archivos()
    {
        try
        {
            if (!Directory.Exists(Carpeta))
            {
                return [];
            }

            return [.. Directory.EnumerateFiles(Carpeta, Prefijo + "*" + Extension)
                .Select(ruta => (Ruta: ruta, Dia: DiaDelNombre(Path.GetFileName(ruta))))
                .Where(a => a.Dia is not null)
                .Select(a => new ArchivoDeRegistro(Path.GetFileName(a.Ruta), a.Dia!.Value, new FileInfo(a.Ruta).Length))
                .OrderByDescending(a => a.Dia)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    /// El final de los <paramref name="cantidad"/> archivos más recientes, tal como está (lo tapa Reportes/ antes de
    /// mostrarlo): como mucho <paramref name="maximoDeBytes"/>, empezando en una línea entera. Se leen aunque el
    /// programa los esté escribiendo, sin frenarlo. Los que no se pueden leer se saltean.
    /// </summary>
    public IReadOnlyList<(string Nombre, string Texto)> LeerLosMasRecientes(int cantidad, int maximoDeBytes = 600_000)
    {
        var leidos = new List<(string, string)>();
        foreach (var archivo in Archivos().Take(cantidad))
        {
            try
            {
                leidos.Add((archivo.Nombre, LeerElFinal(Path.Combine(Carpeta, archivo.Nombre), maximoDeBytes)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Se adjuntan los demás.
            }
        }

        return leidos;
    }

    // Si hay que saltear el principio, se descarta hasta el primer salto de línea: no queda ni una línea ni una letra
    // partida (en UTF-8 el byte del salto nunca es parte de otra letra).
    private static string LeerElFinal(string ruta, int maximoDeBytes)
    {
        using var flujo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var desde = Math.Max(0, flujo.Length - maximoDeBytes);
        flujo.Seek(desde, SeekOrigin.Begin);
        var bytes = new byte[flujo.Length - desde];
        flujo.ReadExactly(bytes);
        var inicio = 0;
        if (desde > 0)
        {
            var salto = Array.IndexOf(bytes, (byte)'\n');
            inicio = salto < 0 ? bytes.Length : salto + 1;
        }

        return SinMarca.GetString(bytes, inicio, bytes.Length - inicio);
    }

    /// <summary>Borra todos los archivos de registro (botón de Configuración). Devuelve cuántos no se pudieron borrar.</summary>
    public int BorrarTodo()
    {
        lock (_cerrojo)
        {
            var quedan = Archivos().Count(a => !BorrarSinFallar(Path.Combine(Carpeta, a.Nombre)));
            _diaActual = null;
            return quedan;
        }
    }

    /// <summary>Una línea del registro: "2026-12-06 19:22:36.123 INFO  Lectura: mensaje", y el error debajo, con sangría.</summary>
    internal static string Linea(DateTimeOffset momento, LogLevel nivel, string categoria, string mensaje, Exception? error)
    {
        var linea = new StringBuilder()
            .Append(momento.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(Nivel(nivel))
            .Append(' ')
            .Append(CategoriaCorta(categoria))
            .Append(": ")
            .Append(EnUnaLinea(mensaje));
        if (error is not null)
        {
            foreach (var renglon in error.ToString().Split('\n'))
            {
                linea.Append(Environment.NewLine).Append("    ").Append(renglon.TrimEnd('\r'));
            }
        }

        return linea.Append(Environment.NewLine).ToString();
    }

    /// <summary>"previsionar-2026-12-06.log" → 6/12/2026. Null si el nombre no tiene esa forma.</summary>
    internal static DateOnly? DiaDelNombre(string nombre) =>
        NombreDelArchivo().Match(nombre) is { Success: true } coincidencia
        && DateOnly.TryParseExact(coincidencia.Groups["dia"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia)
            ? dia
            : null;

    internal static string NombreDelDia(DateOnly dia) => Prefijo + dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + Extension;

    private void Escribir(LogLevel nivel, string categoria, string mensaje, Exception? error)
    {
        var ahora = _reloj.GetLocalNow();
        var dia = DateOnly.FromDateTime(ahora.DateTime);
        var texto = Linea(ahora, nivel, categoria, mensaje, error);
        try
        {
            lock (_cerrojo)
            {
                var ruta = Path.Combine(Carpeta, NombreDelDia(dia));
                if (_diaActual != dia)
                {
                    _diaActual = dia;
                    _bytesDelDia = File.Exists(ruta) ? new FileInfo(ruta).Length : 0;
                    _llenoHoy = _bytesDelDia >= TamanioMaximoPorDia;
                }

                if (_llenoHoy)
                {
                    return;
                }

                var bytes = Encoding.UTF8.GetByteCount(texto);
                if (_bytesDelDia + bytes > TamanioMaximoPorDia)
                {
                    _llenoHoy = true;
                    texto = Linea(ahora, LogLevel.Warning, "PrevisionAR.Registro", $"El registro de hoy llegó a {TamanioMaximoPorDia / (1024 * 1024)} MB: no se anota nada más hasta mañana.", null);
                    bytes = Encoding.UTF8.GetByteCount(texto);
                }

                Directory.CreateDirectory(Carpeta);
                // Compartido para escribir: si quedaron dos copias del programa abiertas, ninguna pierde líneas.
                using (var flujo = new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                {
                    var contenido = SinMarca.GetBytes(texto);
                    flujo.Write(contenido);
                }
                _bytesDelDia += bytes;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // El registro nunca corta una tarea: si el disco no deja, se sigue sin anotar.
        }
    }

    private DateOnly Hoy() => DateOnly.FromDateTime(_reloj.GetLocalNow().DateTime);

    private static bool BorrarSinFallar(string ruta)
    {
        try
        {
            File.Delete(ruta);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Nivel(LogLevel nivel) => nivel switch
    {
        LogLevel.Trace => "TRAZA",
        LogLevel.Debug => "DETAL",
        LogLevel.Information => "INFO ",
        LogLevel.Warning => "AVISO",
        LogLevel.Error => "ERROR",
        LogLevel.Critical => "GRAVE",
        _ => "?    ",
    };

    // "PrevisionAR.Web.Components.Pages.ControlDelDetalle" → "ControlDelDetalle"; las de .NET quedan completas.
    private static string CategoriaCorta(string categoria) =>
        categoria.StartsWith("PrevisionAR", StringComparison.Ordinal) ? categoria[(categoria.LastIndexOf('.') + 1)..] : categoria;

    private static string EnUnaLinea(string mensaje) => mensaje.ReplaceLineEndings(" ");

    [GeneratedRegex(@"^previsionar-(?<dia>\d{4}-\d{2}-\d{2})\.log$", RegexOptions.None, 1000)]
    private static partial Regex NombreDelArchivo();

    private sealed class Escritor(RegistroDeActividad registro, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => registro.Anota(categoria, logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            if (IsEnabled(logLevel))
            {
                registro.Escribir(logLevel, categoria, formatter(state, exception), exception);
            }
        }
    }
}
