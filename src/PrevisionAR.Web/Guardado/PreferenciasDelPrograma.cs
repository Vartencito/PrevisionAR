using System.Text.Json;

namespace PrevisionAR.Web.Guardado;

/// <summary>Qué dice preferencias.json sobre las actualizaciones automáticas.</summary>
public enum EstadoDeLasActualizaciones
{
    Activadas,
    Desactivadas,

    /// <summary>No hay archivo (lo borraron a mano o el programa no vino del instalador): desactivadas.</summary>
    SinElegir,

    /// <summary>El archivo existe pero no se puede leer: desactivadas, y el archivo no se pisa hasta que el abogado elija.</summary>
    Ilegible,
}

/// <summary>
/// Preferencias del programa en <c>%LOCALAPPDATA%\PrevisionAR\preferencias.json</c> (ADR 0015, decisión 1). Las escribe
/// el instalador (casilla "Actualizaciones automáticas") y la pantalla "Configuración". Sin una elección registrada, el
/// programa no sale a internet (decisión del responsable, 05/12/2026).
/// </summary>
/// <param name="esDesarrollo">En desarrollo (<c>dotnet run</c>) se usa otro archivo, como con la base: no se mezcla con el programa instalado en la misma PC.</param>
public sealed class PreferenciasDelPrograma(string carpetaDeDatos, bool esDesarrollo = false)
{
    public const string NombreDelArchivo = "preferencias.json";

    public const string NombreDeDesarrollo = "preferencias-desarrollo.json";

    /// <summary>Texto exacto que escriben el instalador y el programa (lo controla InstaladorTests).</summary>
    public static string Texto(bool activadas) => $$"""{"actualizacionesAutomaticas": {{(activadas ? "true" : "false")}}}""";

    private const string Propiedad = "actualizacionesAutomaticas";

    public string Ruta { get; } = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDelArchivo);

    public EstadoDeLasActualizaciones Leer()
    {
        try
        {
            if (!File.Exists(Ruta))
            {
                return EstadoDeLasActualizaciones.SinElegir;
            }

            using var json = JsonDocument.Parse(File.ReadAllText(Ruta));
            if (json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty(Propiedad, out var valor))
            {
                return valor.ValueKind switch
                {
                    JsonValueKind.True => EstadoDeLasActualizaciones.Activadas,
                    JsonValueKind.False => EstadoDeLasActualizaciones.Desactivadas,
                    _ => EstadoDeLasActualizaciones.Ilegible,
                };
            }

            return EstadoDeLasActualizaciones.Ilegible;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return EstadoDeLasActualizaciones.Ilegible;
        }
    }

    /// <summary>Solo con una elección registrada y activada se puede salir a internet.</summary>
    public bool ActualizacionesAutomaticas() => Leer() == EstadoDeLasActualizaciones.Activadas;

    /// <summary>
    /// Guarda la elección del abogado. Escribe en un archivo aparte y lo pone en su lugar al final, para que un corte
    /// a mitad de camino no deje un archivo a medias (como mucho queda un ".nuevo" suelto, que la próxima vez se pisa).
    /// Si dos pestañas guardan a la vez, una puede fallar: la pantalla muestra el error y relee el valor guardado.
    /// Puede lanzar IOException o UnauthorizedAccessException.
    /// </summary>
    public void CambiarActualizacionesAutomaticas(bool activadas)
    {
        Directory.CreateDirectory(carpetaDeDatos);
        var temporal = Ruta + ".nuevo";
        File.WriteAllText(temporal, Texto(activadas));
        File.Move(temporal, Ruta, overwrite: true);
    }
}
