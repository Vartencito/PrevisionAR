using System.Net;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>Responde pedidos HTTP sin red: los tests de las actualizaciones no salen a internet.</summary>
internal sealed class ManejadorFalso(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    public List<HttpRequestMessage> Pedidos { get; } = [];

    public static HttpResponseMessage Texto(string contenido, HttpStatusCode codigo = HttpStatusCode.OK) =>
        new(codigo) { Content = new StringContent(contenido) };

    public static HttpResponseMessage Bytes(byte[] contenido) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(contenido) };

    public static HttpResponseMessage Redirigir(string destino) =>
        new(HttpStatusCode.Found) { Headers = { Location = new Uri(destino) } };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Pedidos.Add(request);
        return Task.FromResult(responder(request));
    }
}
