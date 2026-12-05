using System.Globalization;
using System.Text.Json;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Web.Guardado;

/// <summary>Lo que se leyó de asistente.json: la configuración (o la de por defecto) y si el archivo estaba roto.</summary>
/// <param name="Ilegible">El archivo existe pero no se puede leer: se usan los valores por defecto y no se pisa hasta que el abogado guarde.</param>
public sealed record LecturaDelAsistente(ConfiguracionDelProveedor Configuracion, bool Ilegible);

/// <summary>
/// Configuración del asistente de IA en <c>%LOCALAPPDATA%\PrevisionAR\asistente.json</c> (ADR 0017, decisión 5).
/// Va en un archivo aparte de preferencias.json porque el instalador reescribe ese archivo entero. Sin clave: la fase
/// externa (que la guarda cifrada) todavía no existe.
/// </summary>
/// <param name="esDesarrollo">En desarrollo se usa otro archivo, como con la base.</param>
public sealed class ConfiguracionDelAsistente(string carpetaDeDatos, bool esDesarrollo = false)
{
    public const string NombreDelArchivo = "asistente.json";

    public const string NombreDeDesarrollo = "asistente-desarrollo.json";

    public const int VentanaMinima = 1024;

    public const int VentanaMaxima = 131072;

    public const int MinutosMaximos = 60;

    private static readonly JsonSerializerOptions ConIndentacion = new() { WriteIndented = true };

    public string Ruta { get; } = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDelArchivo);

    public LecturaDelAsistente Leer()
    {
        var porDefecto = ConfiguracionDelProveedor.PorDefecto;
        try
        {
            if (!File.Exists(Ruta))
            {
                return new LecturaDelAsistente(porDefecto, Ilegible: false);
            }

            using var json = JsonDocument.Parse(File.ReadAllText(Ruta));
            var raiz = json.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object
                || !raiz.TryGetProperty("direccion", out var direccion) || direccion.ValueKind != JsonValueKind.String
                || !raiz.TryGetProperty("modelo", out var modelo) || modelo.ValueKind != JsonValueKind.String
                || !raiz.TryGetProperty("ventanaEnTokens", out var ventana) || !ventana.TryGetInt32(out var tokens)
                || !raiz.TryGetProperty("tiempoMaximoEnMinutos", out var tiempo) || !tiempo.TryGetInt32(out var minutos))
            {
                return new LecturaDelAsistente(porDefecto, Ilegible: true);
            }

            var error = Validar(direccion.GetString()!, modelo.GetString()!, tokens, minutos, out var configuracion);
            return error is null ? new LecturaDelAsistente(configuracion!, Ilegible: false) : new LecturaDelAsistente(porDefecto, Ilegible: true);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new LecturaDelAsistente(porDefecto, Ilegible: true);
        }
    }

    /// <summary>
    /// Guarda lo que eligió el abogado, ya validado. Escribe un archivo ".nuevo" y lo pone en su lugar al final, como
    /// preferencias.json. Puede lanzar IOException o UnauthorizedAccessException.
    /// </summary>
    public void Guardar(ConfiguracionDelProveedor configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        Directory.CreateDirectory(carpetaDeDatos);
        var temporal = Ruta + ".nuevo";
        File.WriteAllText(temporal, Texto(configuracion));
        File.Move(temporal, Ruta, overwrite: true);
    }

    /// <summary>JSON con formato fijo (sin la clave).</summary>
    public static string Texto(ConfiguracionDelProveedor configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["direccion"] = configuracion.Direccion.OriginalString,
            ["modelo"] = configuracion.Modelo,
            ["ventanaEnTokens"] = configuracion.VentanaEnTokens,
            ["tiempoMaximoEnMinutos"] = (int)configuracion.TiempoMaximo.TotalMinutes,
        }, ConIndentacion);
    }

    /// <summary>
    /// Valida lo que escribió el abogado en "Configuración". Devuelve el mensaje para mostrar, o null y la configuración.
    /// </summary>
    public static string? Validar(string direccion, string modelo, int ventanaEnTokens, int minutos, out ConfiguracionDelProveedor? configuracion)
    {
        configuracion = null;
        if (!Uri.TryCreate(direccion?.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return "La dirección tiene que empezar con http:// o https://, por ejemplo http://127.0.0.1:11434/v1.";
        }

        if (string.IsNullOrWhiteSpace(modelo))
        {
            return "Falta el nombre del modelo, por ejemplo llama3.2:3b.";
        }

        if (ventanaEnTokens is < VentanaMinima or > VentanaMaxima)
        {
            return string.Create(CultureInfo.InvariantCulture, $"La ventana de contexto tiene que estar entre {VentanaMinima} y {VentanaMaxima} tokens.");
        }

        if (minutos is < 1 or > MinutosMaximos)
        {
            return string.Create(CultureInfo.InvariantCulture, $"El tiempo máximo tiene que estar entre 1 y {MinutosMaximos} minutos.");
        }

        configuracion = new ConfiguracionDelProveedor(uri, modelo.Trim(), null, ventanaEnTokens, TimeSpan.FromMinutes(minutos));
        return null;
    }
}
