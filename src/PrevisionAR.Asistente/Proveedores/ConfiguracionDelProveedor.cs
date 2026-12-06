namespace PrevisionAR.Asistente.Proveedores;

/// <summary>Cómo llegar al modelo. La Web la arma con lo que el abogado guardó en "Configuración" (ADR 0017, decisión 5).</summary>
/// <param name="Direccion">Base de la API compatible con OpenAI, por ejemplo http://127.0.0.1:11434/v1 (Ollama).</param>
/// <param name="Modelo">Nombre del modelo, por ejemplo llama3.2:3b.</param>
/// <param name="Clave">Solo para la fase externa; con un servidor local suele ser null.</param>
/// <param name="VentanaEnTokens">Cuánto texto entra en el modelo (pedido más respuesta).</param>
/// <param name="TiempoMaximo">Cuánto se espera una respuesta antes de darla por perdida.</param>
public sealed record ConfiguracionDelProveedor(Uri Direccion, string Modelo, string? Clave, int VentanaEnTokens, TimeSpan TiempoMaximo)
{
    /// <summary>
    /// El abogado aceptó el aviso de la opción C (ADR 0019): las imágenes pueden ir a esta dirección externa, siempre por
    /// https y solo con un <see cref="Envios.PermisoDeEnvio"/> que cubra cada pedido. El chat nunca lo marca.
    /// </summary>
    public bool ExternoAceptado { get; init; }

    public static Uri DireccionPorDefecto { get; } = new("http://127.0.0.1:11434/v1");

    public const string ModeloPorDefecto = "llama3.2:3b";

    public const int VentanaPorDefecto = 4096;

    public static TimeSpan TiempoMaximoPorDefecto { get; } = TimeSpan.FromMinutes(5);

    public static ConfiguracionDelProveedor PorDefecto { get; } =
        new(DireccionPorDefecto, ModeloPorDefecto, null, VentanaPorDefecto, TiempoMaximoPorDefecto);
}
