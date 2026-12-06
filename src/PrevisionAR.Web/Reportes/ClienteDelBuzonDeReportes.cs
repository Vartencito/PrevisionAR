using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PrevisionAR.Web.Reportes;

/// <summary>Cómo terminó un envío. Nunca una excepción: si no se pudo, la pantalla ofrece enviarlo desde el correo.</summary>
public enum ResultadoDelEnvio
{
    Enviado,

    /// <summary>Sin internet, el servidor no respondió o tardó demasiado.</summary>
    SinConexion,

    /// <summary>El buzón respondió pero no lo aceptó (tope del día, formato, buzón mal publicado o no configurado).</summary>
    Rechazado,
}

/// <summary>
/// Envía "Reportar un problema" al buzón de reportes (ADR 0018): un script de Google publicado en la cuenta de la
/// casilla de reportes, que lo reenvía por correo (herramientas/buzon-de-reportes). Es la SEGUNDA y última clase de la
/// Web que habla con la red, junto a Actualizaciones/ClienteDeGitHub.cs (lo controla un test de arquitectura).
/// Solo HTTPS, solo a los dos servidores de Google Apps Script, con un User-Agent genérico ("PrevisionAR/0.4.1") y sin
/// cookies, cuenta ni identificador de instalación. Envía solo el <see cref="ReporteParaEnviar"/> que vio el abogado.
/// No ve casos, la base ni las preferencias. Las redirecciones se siguen a mano para comprobar cada destino.
/// </summary>
public sealed class ClienteDelBuzonDeReportes : IDisposable
{
    /// <summary>
    /// Dirección del buzón (la "URL de la aplicación web" del script, publicada por el responsable el 06/12/2026). Es
    /// pública: no es un secreto. Si quedara vacía, la pantalla ofrece solo el correo, como en el ADR 0016.
    /// </summary>
    public const string DireccionDelBuzon = "https://script.google.com/macros/s/AKfycbz5dgmxkhU3pKdWufhSTnH6l61b3d37W4okYFHC9uBhVGpHQlyZmNydAqJDVDI7N4gTrA/exec";

    public const int MaximoDeRedirecciones = 3;

    private const long TamanioMaximoDeLaRespuesta = 64 * 1024;

    public static readonly IReadOnlySet<string> ServidoresPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "script.google.com",
        "script.googleusercontent.com",
    };

    private readonly HttpClient _http;
    private readonly Uri? _buzon;
    private readonly TimeSpan _tiempoMaximo;

    /// <param name="manejador">El que hace los pedidos; en los tests, uno falso. Tiene que NO seguir redirecciones solo.</param>
    /// <param name="direccionDelBuzon">La del script; si no es una dirección https de script.google.com, el buzón queda sin configurar.</param>
    public ClienteDelBuzonDeReportes(HttpMessageHandler manejador, string versionDelPrograma, string direccionDelBuzon, TimeSpan? tiempoMaximo = null)
    {
        _http = new HttpClient(manejador) { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PrevisionAR", versionDelPrograma));
        _buzon = Uri.TryCreate(direccionDelBuzon, UriKind.Absolute, out var buzon) && EsPermitida(buzon)
            && buzon.Host.Equals("script.google.com", StringComparison.OrdinalIgnoreCase) ? buzon : null;
        _tiempoMaximo = tiempoMaximo ?? TimeSpan.FromSeconds(20);
    }

    /// <summary>El cliente real: sin redirecciones automáticas, sin cookies y sin credenciales.</summary>
    public static ClienteDelBuzonDeReportes ParaElPrograma(string versionDelPrograma) =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, Credentials = null, UseProxy = true }, versionDelPrograma, DireccionDelBuzon);

    /// <summary>Falso mientras el responsable no publique el buzón: la pantalla no muestra "Enviar".</summary>
    public bool EstaConfigurado => _buzon is not null;

    /// <summary>
    /// Envía el reporte y espera la confirmación del buzón (<c>{"ok": true}</c>). Google contesta el envío con una
    /// redirección a script.googleusercontent.com, donde está la respuesta del script: se sigue con un GET.
    /// </summary>
    public async Task<ResultadoDelEnvio> Enviar(ReporteParaEnviar reporte, CancellationToken cancelar)
    {
        ArgumentNullException.ThrowIfNull(reporte);
        if (_buzon is null)
        {
            return ResultadoDelEnvio.Rechazado;
        }

        using var tiempo = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
        tiempo.CancelAfter(_tiempoMaximo);
        try
        {
            var actual = _buzon;
            var metodo = HttpMethod.Post;
            for (var saltos = 0; ; saltos++)
            {
                if (!EsPermitida(actual))
                {
                    return ResultadoDelEnvio.Rechazado;
                }

                using var pedido = new HttpRequestMessage(metodo, actual);
                if (metodo == HttpMethod.Post)
                {
                    pedido.Content = new StringContent(reporte.ComoJson(), Encoding.UTF8, "application/json");
                }

                using var respuesta = await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, tiempo.Token);
                if (EsRedireccion(respuesta.StatusCode))
                {
                    if (saltos >= MaximoDeRedirecciones || respuesta.Headers.Location is null)
                    {
                        return ResultadoDelEnvio.Rechazado;
                    }

                    actual = respuesta.Headers.Location.IsAbsoluteUri ? respuesta.Headers.Location : new Uri(actual, respuesta.Headers.Location);
                    // Siempre GET, también con 307 y 308: Google contesta 302 y la respuesta del script se lee con GET.
                    // Así el reporte nunca se reenvía a otra dirección; si un servidor pidiera repetir el POST, el
                    // resultado sería "Rechazado" y el abogado lo manda desde su correo.
                    metodo = HttpMethod.Get;
                    continue;
                }

                if (!respuesta.IsSuccessStatusCode || respuesta.Content.Headers.ContentLength > TamanioMaximoDeLaRespuesta)
                {
                    return ResultadoDelEnvio.Rechazado;
                }

                var texto = await LeerConTope(respuesta.Content, tiempo.Token);
                return texto is not null && ConfirmoElEnvio(texto) ? ResultadoDelEnvio.Enviado : ResultadoDelEnvio.Rechazado;
            }
        }
        catch (OperationCanceledException) when (!cancelar.IsCancellationRequested)
        {
            return ResultadoDelEnvio.SinConexion;
        }
        catch (HttpRequestException)
        {
            return ResultadoDelEnvio.SinConexion;
        }
        catch (IOException)
        {
            return ResultadoDelEnvio.SinConexion;
        }
    }

    public void Dispose() => _http.Dispose();

    private static bool EsPermitida(Uri direccion) =>
        direccion.IsAbsoluteUri && direccion.Scheme == Uri.UriSchemeHttps && direccion.IsDefaultPort && ServidoresPermitidos.Contains(direccion.Host);

    private static bool EsRedireccion(HttpStatusCode codigo) =>
        codigo is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

    // Lee la respuesta sin pasar del tope (null si lo pasa): un servidor raro no puede llenar la memoria.
    private static async Task<string?> LeerConTope(HttpContent contenido, CancellationToken cancelar)
    {
        await using var cuerpo = await contenido.ReadAsStreamAsync(cancelar);
        using var memoria = new MemoryStream();
        var bufer = new byte[8192];
        int leidos;
        while ((leidos = await cuerpo.ReadAsync(bufer, cancelar)) > 0)
        {
            if (memoria.Length + leidos > TamanioMaximoDeLaRespuesta)
            {
                return null;
            }

            memoria.Write(bufer, 0, leidos);
        }

        return Encoding.UTF8.GetString(memoria.ToArray());
    }

    private static bool ConfirmoElEnvio(string texto)
    {
        try
        {
            using var json = JsonDocument.Parse(texto);
            return json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("ok", out var ok)
                && ok.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
