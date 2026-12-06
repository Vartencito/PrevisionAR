using PrevisionAR.Asistente.Envios;

namespace PrevisionAR.Asistente.Proveedores;

/// <summary>Un modelo de lenguaje al que se le pide texto. ADR 0014 y 0017.</summary>
public interface IProveedorDeIA
{
    /// <summary>Por ejemplo "Local: http://127.0.0.1:11434/v1 (llama3.2:3b)". Para mostrar y registrar.</summary>
    string Descripcion { get; }

    /// <summary>Lo calcula <see cref="DireccionesLocales.EsLocal"/>, nunca el usuario.</summary>
    bool EsExterno { get; }

    /// <summary>Pide la lista de modelos instalados. No manda datos de casos.</summary>
    Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion);

    /// <summary>
    /// Pide una respuesta. Los errores esperables (no responde, falta el modelo, tiempo agotado, respuesta rota)
    /// vuelven como <see cref="RespuestaDelModelo.Problema"/>, nunca como excepción.
    /// Una dirección externa solo envía con el aviso aceptado y un permiso que cubra ese pedido (ADR 0019, decisión 4).
    /// </summary>
    Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion);

    /// <summary>
    /// Si el modelo configurado lee imágenes: verdadero o falso cuando el servidor lo informa (Ollama lo hace), null
    /// cuando no se sabe. No manda datos de casos. Por defecto, null: un proveedor que no lo sabe no inventa la respuesta.
    /// </summary>
    Task<bool?> LeeImagenes(CancellationToken cancelacion) => Task.FromResult<bool?>(null);
}

/// <summary>Quién dijo cada mensaje. En la API son "user" y "assistant".</summary>
public enum RolDelMensaje
{
    Abogado,
    Asistente,
}

public sealed record MensajeAlModelo(RolDelMensaje Rol, string Texto)
{
    /// <summary>
    /// Imágenes que acompañan el texto (ADR 0019: la foto de una página para transcribirla). Vacío en el chat: un
    /// mensaje sin imágenes se manda exactamente igual que antes.
    /// </summary>
    public IReadOnlyList<ImagenDelMensaje> Imagenes { get; init; } = [];
}

/// <summary>Una imagen para un modelo de visión.</summary>
/// <param name="TipoMime">"image/png" o "image/jpeg".</param>
/// <param name="Bytes">El archivo de la imagen.</param>
public sealed record ImagenDelMensaje(string TipoMime, byte[] Bytes);

/// <summary>Mismos datos → mismo pedido, byte a byte (la huella del permiso de la fase externa depende de eso).</summary>
/// <param name="Instrucciones">Texto fijo que va como mensaje "system".</param>
/// <param name="Mensajes">La conversación, en orden.</param>
/// <param name="VersionDeLasInstrucciones">Por ejemplo "chat-1". Se registra, no se envía.</param>
/// <param name="MaximoDeTokensDeRespuesta">Tope de largo de la respuesta ("max_tokens").</param>
public sealed record PedidoAlModelo(
    string Instrucciones,
    IReadOnlyList<MensajeAlModelo> Mensajes,
    string VersionDeLasInstrucciones,
    int MaximoDeTokensDeRespuesta);

/// <summary>Respuesta del modelo, o el motivo por el que no la hay. Con <see cref="Problema"/>, el texto va vacío:
/// los fallos se arman siempre con <see cref="Fallida"/>.</summary>
/// <param name="Texto">Lo que respondió el modelo; vacío si hubo un problema.</param>
/// <param name="Modelo">El modelo que respondió (o el configurado, si no respondió).</param>
/// <param name="TokensDelPedido">"usage.prompt_tokens" si el servidor lo informa (para detectar recortes).</param>
public sealed record RespuestaDelModelo(string Texto, string Modelo, int? TokensDelPedido)
{
    /// <summary>Si no es null, no hay respuesta y esto explica por qué, en palabras para el abogado.</summary>
    public ProblemaDelPedido? Problema { get; init; }

    public static RespuestaDelModelo Fallida(string modelo, TipoDeProblema tipo, string mensaje) =>
        new(string.Empty, modelo, null) { Problema = new ProblemaDelPedido(tipo, mensaje) };
}

public sealed record ProblemaDelPedido(TipoDeProblema Tipo, string Mensaje);

public enum TipoDeProblema
{
    /// <summary>No se pudo conectar (por ejemplo, Ollama no está abierto).</summary>
    SinServidor,

    /// <summary>El servidor responde pero no tiene el modelo configurado.</summary>
    FaltaElModelo,

    /// <summary>No respondió dentro del tiempo máximo.</summary>
    TiempoAgotado,

    /// <summary>Respondió algo que no se entiende (JSON roto, sin "choices", error HTTP o una redirección).</summary>
    RespuestaInvalida,

    /// <summary>La respuesta quedó cortada por el tope de largo ("finish_reason": "length").</summary>
    RespuestaCortada,

    /// <summary>La dirección no es de esta PC y el envío afuera todavía no está habilitado.</summary>
    ExternoNoHabilitado,

    /// <summary>Se mandó una imagen y el servidor dice que el modelo no las acepta (es solo de texto).</summary>
    ModeloSinVision,
}

/// <summary>Resultado de <see cref="IProveedorDeIA.Comprobar"/>.</summary>
public abstract record EstadoDelProveedor
{
    private EstadoDelProveedor()
    {
    }

    public sealed record Listo(IReadOnlyList<string> ModelosInstalados) : EstadoDelProveedor;

    public sealed record SinServidor(string Mensaje) : EstadoDelProveedor;

    public sealed record FaltaElModelo(string Modelo, IReadOnlyList<string> ModelosInstalados) : EstadoDelProveedor;

    public sealed record ExternoNoHabilitado : EstadoDelProveedor;

    public sealed record Fallo(string Mensaje) : EstadoDelProveedor;
}
