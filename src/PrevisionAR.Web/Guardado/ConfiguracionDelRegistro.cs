using System.Text.Json;

namespace PrevisionAR.Web.Guardado;

/// <summary>Lo que eligió el abogado en "Configuración" para el registro de actividad (ADR 0020, decisión 3).</summary>
/// <param name="Activado">Si se escribe el registro. Activado por defecto: es local y no lleva datos de clientes.</param>
/// <param name="Detallado">Si se agregan los pasos internos (para buscar un problema puntual).</param>
public sealed record OpcionesDelRegistro(bool Activado, bool Detallado)
{
    public static OpcionesDelRegistro PorDefecto { get; } = new(Activado: true, Detallado: false);
}

/// <summary>
/// Guarda las opciones del registro en <c>registro.json</c>, aparte de preferencias.json (que el instalador reescribe
/// entero), como el correo de los reportes. Sin archivo o ilegible: las opciones por defecto.
/// </summary>
/// <param name="esDesarrollo">En desarrollo se usa otro archivo, como con la base.</param>
public sealed class ConfiguracionDelRegistro(string carpetaDeDatos, bool esDesarrollo = false)
{
    public const string NombreDelArchivo = "registro.json";

    public const string NombreDeDesarrollo = "registro-desarrollo.json";

    public string Ruta { get; } = Path.Combine(carpetaDeDatos, esDesarrollo ? NombreDeDesarrollo : NombreDelArchivo);

    public OpcionesDelRegistro Leer()
    {
        try
        {
            if (!File.Exists(Ruta))
            {
                return OpcionesDelRegistro.PorDefecto;
            }

            using var json = JsonDocument.Parse(File.ReadAllText(Ruta));
            var raiz = json.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object)
            {
                return OpcionesDelRegistro.PorDefecto;
            }

            return new OpcionesDelRegistro(
                Booleano(raiz, "activado") ?? OpcionesDelRegistro.PorDefecto.Activado,
                Booleano(raiz, "detallado") ?? OpcionesDelRegistro.PorDefecto.Detallado);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return OpcionesDelRegistro.PorDefecto;
        }
    }

    /// <summary>Escribe un ".nuevo" y lo pone en su lugar, como los otros archivos. Puede lanzar IOException o UnauthorizedAccessException.</summary>
    public void Guardar(OpcionesDelRegistro opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        Directory.CreateDirectory(carpetaDeDatos);
        var temporal = Ruta + ".nuevo";
        File.WriteAllText(temporal, JsonSerializer.Serialize(new Dictionary<string, bool> { ["activado"] = opciones.Activado, ["detallado"] = opciones.Detallado }));
        File.Move(temporal, Ruta, overwrite: true);
    }

    private static bool? Booleano(JsonElement raiz, string propiedad) =>
        raiz.TryGetProperty(propiedad, out var valor) && valor.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? valor.GetBoolean()
            : null;
}
