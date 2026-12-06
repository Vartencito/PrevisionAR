using System.Globalization;
using System.Text.Json;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Guardado;

/// <summary>Lo que se leyó de lectura.json: la preferencia (o la de por defecto) y si el archivo estaba roto.</summary>
public sealed record LecturaDeLaPreferencia(PreferenciaDeLectura Preferencia, bool Ilegible);

/// <summary>
/// Cómo leer los PDF escaneados (ADR 0019), en <c>%LOCALAPPDATA%\PrevisionAR\lectura.json</c>. Aparte de
/// preferencias.json porque el instalador reescribe ese archivo entero. Sin el archivo, la opción A.
/// </summary>
public sealed class ConfiguracionDeLectura(string carpetaDeDatos, bool esDesarrollo = false)
{
    public const string NombreDelArchivo = "lectura.json";

    public const string NombreDeDesarrollo = "lectura-desarrollo.json";

    public const int MinutosMaximosPorPagina = 30;

    private static readonly JsonSerializerOptions ConIndentacion = new() { WriteIndented = true };

    public string Ruta { get; } = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDelArchivo);

    public LecturaDeLaPreferencia Leer()
    {
        var porDefecto = PreferenciaDeLectura.PorDefecto;
        try
        {
            if (!File.Exists(Ruta))
            {
                return new LecturaDeLaPreferencia(porDefecto, Ilegible: false);
            }

            using var json = JsonDocument.Parse(File.ReadAllText(Ruta));
            var raiz = json.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object
                || !raiz.TryGetProperty("lector", out var lector) || lector.ValueKind != JsonValueKind.String
                || !raiz.TryGetProperty("direccionB", out var direccion) || direccion.ValueKind != JsonValueKind.String
                || !raiz.TryGetProperty("modeloB", out var modelo) || modelo.ValueKind != JsonValueKind.String
                || !raiz.TryGetProperty("minutosPorPaginaB", out var minutos) || !minutos.TryGetInt32(out var porPagina))
            {
                return new LecturaDeLaPreferencia(porDefecto, Ilegible: true);
            }

            var error = Validar(lector.GetString()!, direccion.GetString()!, modelo.GetString()!, porPagina, out var preferencia);
            return error is null ? new LecturaDeLaPreferencia(preferencia!, Ilegible: false) : new LecturaDeLaPreferencia(porDefecto, Ilegible: true);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new LecturaDeLaPreferencia(porDefecto, Ilegible: true);
        }
    }

    /// <summary>Guarda la preferencia ya validada (archivo ".nuevo" y reemplazo al final). Puede lanzar IOException.</summary>
    public void Guardar(PreferenciaDeLectura preferencia)
    {
        ArgumentNullException.ThrowIfNull(preferencia);
        Directory.CreateDirectory(carpetaDeDatos);
        var temporal = Ruta + ".nuevo";
        File.WriteAllText(temporal, Texto(preferencia));
        File.Move(temporal, Ruta, overwrite: true);
    }

    public static string Texto(PreferenciaDeLectura preferencia)
    {
        ArgumentNullException.ThrowIfNull(preferencia);
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["lector"] = preferencia.Lector.ToString(),
            ["direccionB"] = preferencia.DireccionB.OriginalString,
            ["modeloB"] = preferencia.ModeloB,
            ["minutosPorPaginaB"] = preferencia.MinutosPorPaginaB,
        }, ConIndentacion);
    }

    /// <summary>Valida lo elegido en "Configuración". Devuelve el mensaje para mostrar, o null y la preferencia.</summary>
    public static string? Validar(string lector, string direccionB, string modeloB, int minutosPorPagina, out PreferenciaDeLectura? preferencia)
    {
        preferencia = null;
        if (!Enum.TryParse<LectorElegido>(lector, ignoreCase: false, out var elegido) || !Enum.IsDefined(elegido))
        {
            return "Elija cómo leer los PDF escaneados.";
        }

        var direccionValida = Uri.TryCreate(direccionB?.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        // Con A los campos de B no se ven: una dirección rara guardada no puede dar un error sobre algo oculto.
        if (elegido == LectorElegido.A && (!direccionValida || !DireccionesLocales.EsLocal(uri!)))
        {
            uri = PreferenciaDeLectura.PorDefecto.DireccionB;
        }
        else if (!direccionValida)
        {
            return "La dirección del modelo de visión tiene que empezar con http://, por ejemplo http://127.0.0.1:11434/v1.";
        }

        // Con la opción B las fotos no salen de la PC: una dirección externa sería la opción C, que pide permiso en cada envío.
        if (!DireccionesLocales.EsLocal(uri!))
        {
            return "La dirección del modelo de visión tiene que ser de esta PC (por ejemplo http://127.0.0.1:11434/v1).";
        }

        if (elegido == LectorElegido.B && string.IsNullOrWhiteSpace(modeloB))
        {
            return "Escriba el nombre del modelo de visión que instaló en Ollama.";
        }

        if (minutosPorPagina is < 1 or > MinutosMaximosPorPagina)
        {
            return string.Create(CultureInfo.InvariantCulture, $"El tiempo por página tiene que estar entre 1 y {MinutosMaximosPorPagina} minutos.");
        }

        preferencia = new PreferenciaDeLectura(elegido, uri!, (modeloB ?? string.Empty).Trim(), minutosPorPagina);
        return null;
    }
}
