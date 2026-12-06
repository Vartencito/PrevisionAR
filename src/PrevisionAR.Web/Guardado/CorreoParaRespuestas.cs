using System.Text.Json;

namespace PrevisionAR.Web.Guardado;

/// <summary>
/// El correo que el abogado dejó en "Reportar un problema" para que le respondan, guardado en
/// <c>%LOCALAPPDATA%\PrevisionAR\reportes.json</c> para no escribirlo cada vez (ADR 0018, decisión del responsable).
/// Va en un archivo aparte de preferencias.json porque el instalador reescribe ese archivo entero. Si el abogado borra
/// el campo y envía, el archivo se borra.
/// </summary>
/// <param name="esDesarrollo">En desarrollo se usa otro archivo, como con la base.</param>
public sealed class CorreoParaRespuestas(string carpetaDeDatos, bool esDesarrollo = false)
{
    public const string NombreDelArchivo = "reportes.json";

    public const string NombreDeDesarrollo = "reportes-desarrollo.json";

    private const string Propiedad = "responderA";

    public string Ruta { get; } = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDelArchivo);

    /// <summary>El correo guardado, o null si no hay o el archivo no se puede leer (la pantalla lo valida antes de enviar).</summary>
    public string? Leer()
    {
        try
        {
            if (!File.Exists(Ruta))
            {
                return null;
            }

            using var json = JsonDocument.Parse(File.ReadAllText(Ruta));
            return json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty(Propiedad, out var valor)
                && valor.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(valor.GetString())
                    ? valor.GetString()!.Trim()
                    : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Guarda el correo, o borra el archivo si viene vacío. Escribe un ".nuevo" y lo pone en su lugar al final, como
    /// preferencias.json. Puede lanzar IOException o UnauthorizedAccessException.
    /// </summary>
    public void Guardar(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
        {
            if (File.Exists(Ruta))
            {
                File.Delete(Ruta);
            }

            return;
        }

        Directory.CreateDirectory(carpetaDeDatos);
        var temporal = Ruta + ".nuevo";
        File.WriteAllText(temporal, JsonSerializer.Serialize(new Dictionary<string, string> { [Propiedad] = correo.Trim() }));
        File.Move(temporal, Ruta, overwrite: true);
    }
}
