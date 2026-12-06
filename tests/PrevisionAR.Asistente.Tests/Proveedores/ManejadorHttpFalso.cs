using System.Net;
using System.Text;

namespace PrevisionAR.Asistente.Tests.Proveedores;

/// <summary>
/// Responde como Ollama (API compatible con OpenAI) sin red: cuenta los pedidos y guarda el último cuerpo enviado
/// (ADR 0017, decisión 7).
/// </summary>
internal sealed class ManejadorHttpFalso : HttpMessageHandler
{
    public const string ListaDeModelos = """{"object":"list","data":[{"id":"llama3.2:3b","object":"model"},{"id":"qwen2.5:3b","object":"model"}]}""";

    public const string RespuestaCorrecta = """{"model":"llama3.2:3b","choices":[{"index":0,"message":{"role":"assistant","content":"El caso suma 36 años de servicios."},"finish_reason":"stop"}],"usage":{"prompt_tokens":812,"completion_tokens":95}}""";

    public const string ModeloInexistente = """{"error":{"message":"model \"x\" not found, try pulling it first"}}""";

    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    private ManejadorHttpFalso(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) => _responder = responder;

    public int Pedidos { get; private set; }

    public HttpRequestMessage? UltimoPedido { get; private set; }

    public string? UltimoCuerpo { get; private set; }

    /// <summary>GET /models y POST /chat/completions responden con los textos dados.</summary>
    public static ManejadorHttpFalso ComoOllama(string modelos = ListaDeModelos, string chat = RespuestaCorrecta, HttpStatusCode estadoDelChat = HttpStatusCode.OK) =>
        new((pedido, _) => Task.FromResult(pedido.RequestUri!.AbsolutePath.EndsWith("/models", StringComparison.Ordinal)
            ? Json(HttpStatusCode.OK, modelos)
            : Json(estadoDelChat, chat)));

    /// <summary>POST /api/show de Ollama responde con el texto y el estado dados; lo demás, como <see cref="ComoOllama"/>.</summary>
    public static ManejadorHttpFalso ConCapacidades(string show, HttpStatusCode estado = HttpStatusCode.OK) =>
        new((pedido, _) => Task.FromResult(pedido.RequestUri!.AbsolutePath == "/api/show"
            ? Json(estado, show)
            : Json(HttpStatusCode.OK, pedido.RequestUri.AbsolutePath.EndsWith("/models", StringComparison.Ordinal) ? ListaDeModelos : RespuestaCorrecta)));

    /// <summary>Un servidor de esta PC que intenta reenviar el pedido a otra dirección.</summary>
    public static ManejadorHttpFalso Redirige(HttpStatusCode estado, string destino) =>
        new((_, _) =>
        {
            var respuesta = new HttpResponseMessage(estado) { Content = new StringContent(string.Empty) };
            respuesta.Headers.Location = new Uri(destino);
            return Task.FromResult(respuesta);
        });

    /// <summary>Servidor apagado: la conexión se rechaza.</summary>
    public static ManejadorHttpFalso Apagado() =>
        new((_, _) => throw new HttpRequestException("Conexión rechazada (simulada)"));

    /// <summary>Servidor lento: no responde hasta que se cancela.</summary>
    public static ManejadorHttpFalso Lento() =>
        new(async (_, cancelacion) =>
        {
            await Task.Delay(Timeout.Infinite, cancelacion);
            return Json(HttpStatusCode.OK, "{}");
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Pedidos++;
        UltimoPedido = request;
        UltimoCuerpo = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        return await _responder(request, cancellationToken);
    }

    private static HttpResponseMessage Json(HttpStatusCode estado, string cuerpo) =>
        new(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };
}
