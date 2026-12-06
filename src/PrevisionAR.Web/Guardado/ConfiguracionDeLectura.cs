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
            if (error is not null)
            {
                return new LecturaDeLaPreferencia(porDefecto, Ilegible: true);
            }

            preferencia = ConLaNube(raiz, preferencia!);
            return preferencia.Lector == LectorElegido.C && !preferencia.NubeConfigurada
                ? new LecturaDeLaPreferencia(porDefecto, Ilegible: true)
                : new LecturaDeLaPreferencia(preferencia, Ilegible: false);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new LecturaDeLaPreferencia(porDefecto, Ilegible: true);
        }
    }

    // Los datos de C son opcionales (archivos de versiones anteriores no los tienen). Uno inválido deja C sin configurar.
    private static PreferenciaDeLectura ConLaNube(JsonElement raiz, PreferenciaDeLectura preferencia)
    {
        string? Texto(string nombre) =>
            raiz.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.String && valor.GetString() is { Length: > 0 } texto ? texto : null;
        var aviso = raiz.TryGetProperty("avisoC", out var avisoC) && avisoC.ValueKind == JsonValueKind.True;
        var direccion = Texto("direccionC");
        if (direccion is null || ValidarNube(direccion, Texto("modeloC") ?? string.Empty, aviso, Texto("claveC") is not null, out var uri) is not null)
        {
            return preferencia;
        }

        return preferencia with { DireccionC = uri, ModeloC = Texto("modeloC")!.Trim(), ClaveCifradaC = Texto("claveC"), AvisoAceptadoC = aviso };
    }

    /// <summary>
    /// Valida los datos de la opción C. La dirección tiene que ser https y de afuera (una de esta PC es la opción B),
    /// y no se acepta sin el aviso marcado ni sin clave.
    /// </summary>
    public static string? ValidarNube(string direccion, string modelo, bool avisoAceptado, bool tieneClave, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(direccion?.Trim(), UriKind.Absolute, out var leida) || leida.Scheme != Uri.UriSchemeHttps)
        {
            return "La dirección del proveedor en internet tiene que empezar con https:// (sin cifrar, la clave y las imágenes viajarían a la vista).";
        }

        if (DireccionesLocales.EsLocal(leida))
        {
            return "Esa dirección es de esta PC: para un modelo en esta PC use la opción B.";
        }

        if (string.IsNullOrWhiteSpace(modelo))
        {
            return "Escriba el nombre del modelo de visión del proveedor.";
        }

        if (!tieneClave)
        {
            return "Escriba la clave que le dio el proveedor.";
        }

        if (!avisoAceptado)
        {
            return "Para usar un proveedor en internet tiene que marcar el aviso.";
        }

        uri = leida;
        return null;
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
            ["direccionC"] = preferencia.DireccionC?.OriginalString ?? string.Empty,
            ["modeloC"] = preferencia.ModeloC,
            ["claveC"] = preferencia.ClaveCifradaC ?? string.Empty,
            ["avisoC"] = preferencia.AvisoAceptadoC,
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

        // Con A o C los campos de B no se ven: una dirección rara guardada no puede dar un error sobre algo oculto.
        if (elegido != LectorElegido.B && (!direccionValida || !DireccionesLocales.EsLocal(uri!)))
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
