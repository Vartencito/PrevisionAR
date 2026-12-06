using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Extraccion;

/// <summary>
/// Pide a un modelo de visión que copie, renglón por renglón, el texto de la foto de una página (ADR 0019, opciones B y C).
/// El modelo solo transcribe: no interpreta, no suma ni corrige. Lo que devuelve entra al mismo cuadro que el texto pegado
/// y lo leen los mismos lectores determinísticos, a la vista del abogado. Un test falla si el texto cambia sin subir la versión.
/// </summary>
public static class TranscripcionDeImagenes
{
    public const string Version = "transcripcion-1";

    /// <summary>Una página de 120 meses tiene unos 40 renglones de unos 25 tokens: 3000 alcanza con margen.</summary>
    public const int MaximoDeTokensDeRespuesta = 3000;

    // Renglones unidos con "\n" para que los bytes no dependan del sistema operativo. Sin ejemplos con números: el modelo
    // podría copiarlos como si estuvieran en la foto.
    public static string Instrucciones { get; } = string.Join('\n',
        "Usted transcribe documentos escaneados para un programa de abogados de Argentina.",
        "Copie todo el texto de la imagen, renglón por renglón, de arriba hacia abajo y de izquierda a derecha.",
        "Reglas obligatorias:",
        "- Copie cada número exactamente como se ve, con sus puntos y comas. No calcule, no redondee, no complete ni corrija nada.",
        "- Un renglón de una tabla va en una sola línea, con las columnas separadas por un espacio.",
        "- Si no puede leer una parte, escriba [ilegible] en su lugar. No adivine.",
        "- Responda solo con el texto transcripto: sin comentarios, sin títulos propios y sin formato Markdown.");

    /// <summary>El pedido para una página. Mismos bytes de imagen → mismo pedido.</summary>
    public static PedidoAlModelo Pedido(ImagenDelMensaje imagen)
    {
        ArgumentNullException.ThrowIfNull(imagen);
        var mensaje = new MensajeAlModelo(RolDelMensaje.Abogado, "Transcriba esta página.") { Imagenes = [imagen] };
        return new PedidoAlModelo(Instrucciones, [mensaje], Version, MaximoDeTokensDeRespuesta);
    }

    /// <summary>
    /// Los renglones de la respuesta, sin vacíos ni cercos de Markdown (```), que algunos modelos agregan igual.
    /// No cambia ningún carácter de los renglones.
    /// </summary>
    public static IReadOnlyList<string> Renglones(string respuesta)
    {
        ArgumentNullException.ThrowIfNull(respuesta);
        return [.. respuesta.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')
            .Select(r => r.Trim())
            .Where(r => r.Length > 0 && !r.StartsWith("```", StringComparison.Ordinal))];
    }
}
