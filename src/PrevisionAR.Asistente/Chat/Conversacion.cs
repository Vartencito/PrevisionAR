using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Chat;

public enum EstadoDelMensaje
{
    /// <summary>Lo que escribió el abogado.</summary>
    Pregunta,

    /// <summary>Respuesta del modelo que pasó el control: sus números y normas figuran en lo enviado.</summary>
    RespuestaControlada,

    /// <summary>Respuesta que no pasó el control: no se muestra ni se guarda su texto, solo lo que no se encontró.</summary>
    RespuestaDescartada,

    /// <summary>No hubo respuesta (sin servidor, tiempo agotado, pedido recortado...). El texto es el aviso del programa.</summary>
    Error,
}

/// <param name="Texto">Lo enviado, lo recibido o el aviso. Vacío si la respuesta se descartó.</param>
/// <param name="NoEncontrados">Números o normas que no pasaron el control ("Ver por qué").</param>
/// <param name="Modelo">El modelo que respondió; null en las preguntas.</param>
public sealed record MensajeDelChat(RolDelMensaje Rol, string Texto, EstadoDelMensaje Estado, IReadOnlyList<string> NoEncontrados, string? Modelo);

/// <summary>
/// Conversación inmutable, en memoria (no se guarda: ADR 0017, decisión 3). Atada a un proveedor: si el abogado
/// cambia de proveedor, empieza otra, para que una charla local nunca viaje afuera como historial.
/// </summary>
public sealed record Conversacion(string DescripcionDelProveedor, IReadOnlyList<MensajeDelChat> Mensajes)
{
    public static Conversacion Nueva(IProveedorDeIA proveedor)
    {
        ArgumentNullException.ThrowIfNull(proveedor);
        return new Conversacion(proveedor.Descripcion, []);
    }
}
