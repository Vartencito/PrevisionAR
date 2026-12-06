using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PrevisionAR.Asistente.Envios;

namespace PrevisionAR.Asistente.Proveedores;

/// <summary>
/// Habla con cualquier servidor que imite la API "chat completions" de OpenAI: Ollama, LM Studio, llama.cpp
/// (ADR 0014). Es el ÚNICO archivo del Asistente con red (test de arquitectura).
///
/// Una dirección que no sea de esta PC no recibe ningún pedido salvo que el abogado haya aceptado el aviso del
/// proveedor externo (ExternoAceptado, ADR 0019 decisión 4): entonces puede pedir la lista de modelos (con la clave) y
/// mandar solo los pedidos que cubre un permiso de envío. El chat nunca pasa permiso: a la nube no va nada del chat.
/// </summary>
public sealed class ProveedorCompatibleConOpenAI : IProveedorDeIA, IDisposable
{
    /// <summary>Semilla fija: con temperatura 0, el mismo pedido da la misma respuesta en el mismo modelo.</summary>
    internal const int Semilla = 17;

    private readonly ConfiguracionDelProveedor _configuracion;
    private readonly HttpClient _cliente;

    private ProveedorCompatibleConOpenAI(ConfiguracionDelProveedor configuracion, HttpClient cliente)
    {
        Validar(configuracion);
        _configuracion = configuracion;
        _cliente = cliente;
        // El tiempo máximo se controla en cada pedido, para distinguirlo de una cancelación del abogado.
        _cliente.Timeout = Timeout.InfiniteTimeSpan;
        EsExterno = !DireccionesLocales.EsLocal(configuracion.Direccion);
        Descripcion = $"{(EsExterno ? "Externo" : "Local")}: {SinUsuarioNiClave(configuracion.Direccion)} ({configuracion.Modelo})";
    }

    /// <summary>Para los tests, con un manejador HTTP falso.</summary>
    internal ProveedorCompatibleConOpenAI(ConfiguracionDelProveedor configuracion, HttpMessageHandler manejador)
        : this(configuracion, new HttpClient(manejador, disposeHandler: false))
    {
    }

    /// <summary>Crea su propio cliente HTTP: así la Web nunca escribe código de red (su test de arquitectura).</summary>
    public static ProveedorCompatibleConOpenAI Crear(ConfiguracionDelProveedor configuracion)
    {
        Validar(configuracion); // antes de crear el cliente, para no dejarlo sin liberar si la configuración es inválida
        return new ProveedorCompatibleConOpenAI(configuracion, new HttpClient(CrearManejador()));
    }

    /// <summary>
    /// Sin redirecciones ni proxy: un servidor de esta PC no puede reenviar el pedido (con los datos del caso) a otra
    /// máquina, y el proxy del sistema no lo saca de la PC. Así "local" quiere decir local (ADR 0017, decisión 3).
    /// </summary>
    internal static SocketsHttpHandler CrearManejador() => new() { AllowAutoRedirect = false, UseProxy = false };

    public string Descripcion { get; }

    public bool EsExterno { get; }

    public async Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion)
    {
        // Con el aviso aceptado, una dirección externa puede recibir el pedido de la lista de modelos: no lleva datos.
        if (EsExterno && !_configuracion.ExternoAceptado)
        {
            return new EstadoDelProveedor.ExternoNoHabilitado();
        }

        using var tope = TopeDeTiempo(cancelacion);
        try
        {
            using var pedidoDeModelos = new HttpRequestMessage(HttpMethod.Get, Url("models"));
            if (!string.IsNullOrEmpty(_configuracion.Clave))
            {
                pedidoDeModelos.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _configuracion.Clave);
            }

            using var respuesta = await _cliente.SendAsync(pedidoDeModelos, tope.Token).ConfigureAwait(false);
            if (EsRedireccion(respuesta.StatusCode))
            {
                return new EstadoDelProveedor.Fallo(MensajeDeRedireccion);
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                return new EstadoDelProveedor.Fallo($"El servidor respondió con un error ({(int)respuesta.StatusCode}) al pedir la lista de modelos.");
            }

            var modelos = LeerModelos(await respuesta.Content.ReadAsStringAsync(tope.Token).ConfigureAwait(false));
            if (modelos is null)
            {
                return new EstadoDelProveedor.Fallo("El servidor respondió algo que no es una lista de modelos.");
            }

            return EstaInstalado(_configuracion.Modelo, modelos)
                ? new EstadoDelProveedor.Listo(modelos)
                : new EstadoDelProveedor.FaltaElModelo(_configuracion.Modelo, modelos);
        }
        catch (HttpRequestException)
        {
            return new EstadoDelProveedor.SinServidor(MensajeSinServidor());
        }
        catch (OperationCanceledException) when (tope.IsCancellationRequested && !cancelacion.IsCancellationRequested)
        {
            return new EstadoDelProveedor.Fallo(MensajeTiempoAgotado());
        }
        catch (JsonException)
        {
            return new EstadoDelProveedor.Fallo("El servidor respondió algo que no es una lista de modelos.");
        }
    }

    public async Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        var modelo = _configuracion.Modelo;
        if (EsExterno)
        {
            if (!_configuracion.ExternoAceptado || permiso is null)
            {
                return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.ExternoNoHabilitado,
                    "La dirección configurada no es de esta PC y este envío no tiene el permiso del abogado: no se envió nada.");
            }

            // Un permiso de otro contenido o de otro destino es un error de programación: se corta sin conectarse.
            if (!permiso.Cubre(_configuracion.Direccion, pedido))
            {
                throw new InvalidOperationException("El permiso no cubre este pedido o este destino: no se envía nada.");
            }
        }

        using var tope = TopeDeTiempo(cancelacion);
        try
        {
            using var mensaje = new HttpRequestMessage(HttpMethod.Post, Url("chat/completions"))
            {
                Content = new ByteArrayContent(CuerpoDelPedido(pedido)),
            };
            mensaje.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            if (!string.IsNullOrEmpty(_configuracion.Clave))
            {
                mensaje.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _configuracion.Clave);
            }

            using var respuesta = await _cliente.SendAsync(mensaje, tope.Token).ConfigureAwait(false);
            var texto = await respuesta.Content.ReadAsStringAsync(tope.Token).ConfigureAwait(false);
            if (EsRedireccion(respuesta.StatusCode))
            {
                return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.RespuestaInvalida, MensajeDeRedireccion);
            }

            // Ollama responde 404 con "model ... not found". Otro 404 suele ser una dirección mal escrita (sin /v1).
            if (respuesta.StatusCode == HttpStatusCode.NotFound && texto.Contains("model", StringComparison.OrdinalIgnoreCase))
            {
                return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.FaltaElModelo,
                    $"El servidor no tiene el modelo \"{modelo}\". Con Ollama se descarga con: ollama pull {modelo}");
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                var detalle = MensajeDeError(texto);
                if (EsRechazoDeImagenes(detalle))
                {
                    return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.ModeloSinVision, MensajeModeloSinVision(modelo));
                }

                return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.RespuestaInvalida,
                    detalle is null
                        ? $"El servidor respondió con un error ({(int)respuesta.StatusCode})."
                        : $"El servidor respondió con un error ({(int)respuesta.StatusCode}): {detalle}");
            }

            return LeerRespuesta(texto, modelo)
                ?? RespuestaDelModelo.Fallida(modelo, TipoDeProblema.RespuestaInvalida, "El servidor respondió sin texto de respuesta.");
        }
        catch (HttpRequestException)
        {
            return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.SinServidor, MensajeSinServidor());
        }
        catch (OperationCanceledException) when (tope.IsCancellationRequested && !cancelacion.IsCancellationRequested)
        {
            return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.TiempoAgotado, MensajeTiempoAgotado());
        }
        catch (JsonException)
        {
            return RespuestaDelModelo.Fallida(modelo, TipoDeProblema.RespuestaInvalida, "El servidor respondió algo que no se entiende.");
        }
    }

    /// <summary>
    /// Pregunta a Ollama las capacidades del modelo (POST /api/show, que no es parte de la API de OpenAI): si entre
    /// ellas está "vision", lee imágenes. Solo con una dirección de esta PC: a un servidor externo no se le manda nada
    /// fuera de lo ya permitido. Cualquier otra respuesta (otro servidor, error, sin "capabilities") da null.
    /// </summary>
    public async Task<bool?> LeeImagenes(CancellationToken cancelacion)
    {
        if (EsExterno)
        {
            return null;
        }

        using var tope = TopeDeTiempo(cancelacion);
        try
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, new Uri(_configuracion.Direccion, "/api/show"))
            {
                Content = new StringContent(JsonSerializer.Serialize(new { model = _configuracion.Modelo }), Encoding.UTF8, "application/json"),
            };
            using var respuesta = await _cliente.SendAsync(pedido, tope.Token).ConfigureAwait(false);
            if (!respuesta.IsSuccessStatusCode)
            {
                return null;
            }

            using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(tope.Token).ConfigureAwait(false));
            if (documento.RootElement.ValueKind != JsonValueKind.Object
                || !documento.RootElement.TryGetProperty("capabilities", out var capacidades)
                || capacidades.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return capacidades.EnumerateArray().Any(c => c.ValueKind == JsonValueKind.String && c.GetString() == "vision");
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (OperationCanceledException) when (tope.IsCancellationRequested && !cancelacion.IsCancellationRequested)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Lo que se le dice al abogado cuando el modelo elegido no lee imágenes.</summary>
    public static string MensajeModeloSinVision(string modelo) =>
        $"El modelo \"{modelo}\" no lee imágenes (es solo de texto). Elija en Configuración un modelo de visión, por ejemplo: ollama pull gemma3:4b";

    public void Dispose() => _cliente.Dispose();

    /// <summary>
    /// El mensaje de error del servidor, en la forma de OpenAI ({"error":{"message":"..."}}) o de Ollama
    /// ({"error":"..."}), recortado. Null si no viene ninguno.
    /// </summary>
    internal static string? MensajeDeError(string texto)
    {
        const int Largo = 200;
        try
        {
            using var documento = JsonDocument.Parse(texto);
            if (documento.RootElement.ValueKind != JsonValueKind.Object || !documento.RootElement.TryGetProperty("error", out var error))
            {
                return null;
            }

            var mensaje = error.ValueKind switch
            {
                JsonValueKind.String => error.GetString(),
                JsonValueKind.Object when error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String => m.GetString(),
                _ => null,
            };
            return string.IsNullOrWhiteSpace(mensaje) ? null : mensaje.Length <= Largo ? mensaje : mensaje[..Largo] + "…";
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Ollama dice "Multimodal data provided, but model does not support multimodal requests"; otros servidores, que el
    /// modelo no admite imágenes. Se reconoce por las palabras, sin depender del código HTTP.
    /// </summary>
    internal static bool EsRechazoDeImagenes(string? mensaje) =>
        mensaje is not null
        && (mensaje.Contains("multimodal", StringComparison.OrdinalIgnoreCase)
            || (mensaje.Contains("image", StringComparison.OrdinalIgnoreCase) && mensaje.Contains("support", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Cuerpo JSON escrito a mano, campo por campo, para que el mismo pedido dé siempre los mismos bytes.
    /// Las instrucciones van primero como mensaje "system"; después la conversación en orden.
    /// </summary>
    internal byte[] CuerpoDelPedido(PedidoAlModelo pedido)
    {
        using var memoria = new MemoryStream();
        using (var json = new Utf8JsonWriter(memoria))
        {
            json.WriteStartObject();
            json.WriteString("model", _configuracion.Modelo);
            json.WriteStartArray("messages");
            EscribirMensaje(json, "system", pedido.Instrucciones);
            foreach (var mensaje in pedido.Mensajes)
            {
                if (mensaje.Imagenes.Count == 0)
                {
                    EscribirMensaje(json, RolEnLaApi(mensaje.Rol), mensaje.Texto);
                }
                else
                {
                    EscribirMensajeConImagenes(json, RolEnLaApi(mensaje.Rol), mensaje);
                }
            }

            json.WriteEndArray();
            json.WriteNumber("temperature", 0);
            json.WriteNumber("seed", Semilla);
            json.WriteNumber("max_tokens", pedido.MaximoDeTokensDeRespuesta);
            json.WriteBoolean("stream", false);
            json.WriteEndObject();
        }

        return memoria.ToArray();
    }

    private static string RolEnLaApi(RolDelMensaje rol) => rol switch
    {
        RolDelMensaje.Abogado => "user",
        RolDelMensaje.Asistente => "assistant",
        _ => throw new ArgumentOutOfRangeException(nameof(rol), rol, "Rol de mensaje desconocido."),
    };

    private static void EscribirMensaje(Utf8JsonWriter json, string rol, string texto)
    {
        json.WriteStartObject();
        json.WriteString("role", rol);
        json.WriteString("content", texto);
        json.WriteEndObject();
    }

    /// <summary>
    /// Formato de partes de la API ("content" como lista): primero el texto y después cada imagen como "data:" en
    /// base64, que entienden Ollama, LM Studio y llama.cpp. La imagen va dentro del pedido: no hay otra subida.
    /// </summary>
    private static void EscribirMensajeConImagenes(Utf8JsonWriter json, string rol, MensajeAlModelo mensaje)
    {
        json.WriteStartObject();
        json.WriteString("role", rol);
        json.WriteStartArray("content");
        json.WriteStartObject();
        json.WriteString("type", "text");
        json.WriteString("text", mensaje.Texto);
        json.WriteEndObject();
        foreach (var imagen in mensaje.Imagenes)
        {
            json.WriteStartObject();
            json.WriteString("type", "image_url");
            json.WriteStartObject("image_url");
            json.WriteString("url", $"data:{imagen.TipoMime};base64,{Convert.ToBase64String(imagen.Bytes)}");
            json.WriteEndObject();
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    /// <summary>"data[].id" de GET /models. Null si no tiene esa forma.</summary>
    private static List<string>? LeerModelos(string texto)
    {
        using var documento = JsonDocument.Parse(texto);
        if (documento.RootElement.ValueKind != JsonValueKind.Object
            || !documento.RootElement.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        return [.. data.EnumerateArray()
            .Where(m => m.ValueKind == JsonValueKind.Object && m.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
            .Select(m => m.GetProperty("id").GetString()!)];
    }

    /// <summary>"choices[0].message.content", "model" y "usage.prompt_tokens". Null si falta el texto.</summary>
    private static RespuestaDelModelo? LeerRespuesta(string texto, string modeloConfigurado)
    {
        using var documento = JsonDocument.Parse(texto);
        var raiz = documento.RootElement;
        if (raiz.ValueKind != JsonValueKind.Object
            || !raiz.TryGetProperty("choices", out var opciones)
            || opciones.ValueKind != JsonValueKind.Array
            || opciones.GetArrayLength() == 0
            || opciones[0].ValueKind != JsonValueKind.Object
            || !opciones[0].TryGetProperty("message", out var mensaje)
            || mensaje.ValueKind != JsonValueKind.Object
            || !mensaje.TryGetProperty("content", out var contenido)
            || contenido.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        // Cortada por max_tokens: el texto quedó a medias y puede cambiar de sentido.
        if (opciones[0].TryGetProperty("finish_reason", out var fin) && fin.ValueKind == JsonValueKind.String && fin.GetString() == "length")
        {
            return RespuestaDelModelo.Fallida(modeloConfigurado, TipoDeProblema.RespuestaCortada,
                "La respuesta del modelo quedó cortada por su largo. Haga una pregunta más concreta.");
        }

        var modelo = raiz.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString()! : modeloConfigurado;
        int? tokens = raiz.TryGetProperty("usage", out var uso) && uso.ValueKind == JsonValueKind.Object
            && uso.TryGetProperty("prompt_tokens", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n)
            ? n
            : null;
        return new RespuestaDelModelo(contenido.GetString()!, modelo, tokens);
    }

    /// <summary>Ollama llama "llama3.2:latest" a lo que se pidió como "llama3.2".</summary>
    private static bool EstaInstalado(string modelo, IReadOnlyList<string> instalados) =>
        instalados.Any(i => string.Equals(i, modelo, StringComparison.OrdinalIgnoreCase)
            || (!modelo.Contains(':', StringComparison.Ordinal) && string.Equals(i, modelo + ":latest", StringComparison.OrdinalIgnoreCase)));

    private const string MensajeDeRedireccion = "El servidor quiso reenviar el pedido a otra dirección. Por seguridad no se siguió: revise la dirección configurada.";

    private static bool EsRedireccion(HttpStatusCode estado) => (int)estado is >= 300 and < 400;

    /// <summary>Errores de programación (la pantalla de configuración valida antes): fallan fuerte.</summary>
    private static void Validar(ConfiguracionDelProveedor configuracion)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        if (configuracion.Direccion is null || !configuracion.Direccion.IsAbsoluteUri || (configuracion.Direccion.Scheme != Uri.UriSchemeHttp && configuracion.Direccion.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("La dirección tiene que empezar con http:// o https://.", nameof(configuracion));
        }

        if (string.IsNullOrWhiteSpace(configuracion.Modelo))
        {
            throw new ArgumentException("Falta el nombre del modelo.", nameof(configuracion));
        }

        // La clave y las imágenes no pueden viajar sin cifrar fuera de la PC.
        if (configuracion.ExternoAceptado && !DireccionesLocales.EsLocal(configuracion.Direccion) && configuracion.Direccion.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("Una dirección externa tiene que empezar con https://.", nameof(configuracion));
        }

        if (configuracion.TiempoMaximo <= TimeSpan.Zero || configuracion.TiempoMaximo.TotalMilliseconds > int.MaxValue)
        {
            throw new ArgumentException("El tiempo máximo tiene que ser positivo.", nameof(configuracion));
        }
    }

    /// <summary>Lo que se muestra y se registra nunca lleva un usuario o una clave escritos en la dirección.</summary>
    private static string SinUsuarioNiClave(Uri direccion) =>
        new UriBuilder(direccion) { UserName = string.Empty, Password = string.Empty }.Uri.AbsoluteUri.TrimEnd('/');

    private CancellationTokenSource TopeDeTiempo(CancellationToken cancelacion)
    {
        var tope = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
        tope.CancelAfter(_configuracion.TiempoMaximo);
        return tope;
    }

    /// <summary>"http://127.0.0.1:11434/v1" + "models" → "http://127.0.0.1:11434/v1/models".</summary>
    private Uri Url(string ruta)
    {
        var baseConBarra = _configuracion.Direccion.AbsoluteUri.EndsWith('/') ? _configuracion.Direccion : new Uri(_configuracion.Direccion.AbsoluteUri + "/");
        return new Uri(baseConBarra, ruta);
    }

    private string MensajeSinServidor() =>
        $"No se pudo conectar con {_configuracion.Direccion}. Revise que Ollama (u otro servidor de modelos) esté abierto.";

    private string MensajeTiempoAgotado() =>
        $"El modelo no respondió en {_configuracion.TiempoMaximo.TotalMinutes:0.#} minutos. En una PC sin placa de video puede tardar; pruebe con una pregunta más corta o suba el tiempo máximo.";
}
