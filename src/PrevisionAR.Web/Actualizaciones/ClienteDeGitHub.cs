using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Lo que devuelve una llamada a la red: un valor o un motivo de error para mostrar. Nunca una excepción.</summary>
public sealed record Respuesta<T>(T? Valor, string? Error)
    where T : class;

/// <summary>
/// Una de las clases con red de la solución (ADR 0015; las otras: ADR 0017 en el Asistente y ADR 0018 en Reportes/;
/// lo controla un test de arquitectura). Solo HTTPS,
/// solo a una lista fija de servidores de GitHub, con un User-Agent genérico ("PrevisionAR/0.4.1") y sin cookies, cuenta,
/// token ni identificador de instalación. No ve casos: no usa Casos/, Guardado/ ni el motor.
/// Las redirecciones se siguen a mano para comprobar cada destino.
/// </summary>
public sealed class ClienteDeGitHub : IDisposable
{
    public const string Repositorio = "Vartencito/PrevisionAR";

    public const int MaximoDeRedirecciones = 3;

    /// <summary>Tope del instalador (pesa decenas de MB).</summary>
    public const long TamanioMaximoDelInstalador = 300L * 1024 * 1024;

    private const long TamanioMaximoDeUnTexto = 1024 * 1024;

    public static readonly IReadOnlySet<string> ServidoresPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "api.github.com",
        "github.com",
        "objects.githubusercontent.com",
        "release-assets.githubusercontent.com",
    };

    public static readonly Uri DireccionDeLasVersiones = new($"https://api.github.com/repos/{Repositorio}/releases?per_page=20");

    private const string SinConexion = "No se pudo comprobar si hay versiones nuevas (sin conexión o GitHub no respondió).";

    private readonly HttpClient _http;
    private readonly TimeSpan _tiempoDeConsulta;
    private readonly TimeSpan _tiempoDeDescarga;

    /// <param name="manejador">El que hace los pedidos; en los tests, uno falso. Tiene que NO seguir redirecciones solo.</param>
    public ClienteDeGitHub(HttpMessageHandler manejador, string versionDelPrograma, TimeSpan? tiempoDeConsulta = null, TimeSpan? tiempoDeDescarga = null)
    {
        _http = new HttpClient(manejador) { Timeout = Timeout.InfiniteTimeSpan };
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PrevisionAR", versionDelPrograma));
        _tiempoDeConsulta = tiempoDeConsulta ?? TimeSpan.FromSeconds(10);
        _tiempoDeDescarga = tiempoDeDescarga ?? TimeSpan.FromMinutes(10);
    }

    /// <summary>El cliente real: sin redirecciones automáticas, sin cookies y sin credenciales.</summary>
    public static ClienteDeGitHub ParaElPrograma(string versionDelPrograma) =>
        new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, Credentials = null, UseProxy = true }, versionDelPrograma);

    /// <summary>Página de la versión en GitHub ("Qué cambió"). Solo se abre en el navegador; el programa no la descarga.</summary>
    public static string PaginaDeLaVersion(VersionPublicada version) => $"https://github.com/{Repositorio}/releases/tag/{version.Etiqueta}";

    /// <summary>Las últimas 20 versiones publicadas. Si GitHub limita las consultas (403 o 429), una lista vacía: sin novedades.</summary>
    public async Task<Respuesta<IReadOnlyList<VersionEnGitHub>>> Versiones(CancellationToken cancelar)
    {
        var texto = await Pedir(DireccionDeLasVersiones, "application/vnd.github+json", TamanioMaximoDeUnTexto, null, _tiempoDeConsulta, cancelar);
        if (texto.Limitado)
        {
            return new Respuesta<IReadOnlyList<VersionEnGitHub>>(Array.Empty<VersionEnGitHub>(), null);
        }

        if (texto.Error is not null)
        {
            return new Respuesta<IReadOnlyList<VersionEnGitHub>>(null, texto.Error);
        }

        try
        {
            return new Respuesta<IReadOnlyList<VersionEnGitHub>>(LeerVersiones(texto.Contenido!), null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or UriFormatException or ArgumentException)
        {
            return new Respuesta<IReadOnlyList<VersionEnGitHub>>(null, "GitHub respondió algo que no se pudo leer.");
        }
    }

    /// <summary>Un archivo de texto chico (SHA256SUMS.txt).</summary>
    public async Task<Respuesta<string>> Texto(Uri archivo, CancellationToken cancelar)
    {
        var texto = await Pedir(archivo, "application/octet-stream", TamanioMaximoDeUnTexto, null, _tiempoDeConsulta, cancelar);
        return texto.Error is not null || texto.Limitado
            ? new Respuesta<string>(null, texto.Error ?? SinConexion)
            : new Respuesta<string>(texto.Contenido!, null);
    }

    /// <summary>Copia el archivo al destino calculando su SHA256; corta si supera el tamaño máximo. Devuelve la huella en minúsculas.</summary>
    public async Task<Respuesta<string>> Descargar(Uri archivo, Stream destino, long tamanioMaximo, CancellationToken cancelar)
    {
        var resultado = await Pedir(archivo, "application/octet-stream", tamanioMaximo, destino, _tiempoDeDescarga, cancelar);
        return resultado.Error is not null || resultado.Limitado
            ? new Respuesta<string>(null, resultado.Error ?? SinConexion)
            : new Respuesta<string>(resultado.Contenido!, null);
    }

    public void Dispose() => _http.Dispose();

    internal static IReadOnlyList<VersionEnGitHub> LeerVersiones(string json)
    {
        using var documento = JsonDocument.Parse(json);
        var versiones = new List<VersionEnGitHub>();
        foreach (var version in documento.RootElement.EnumerateArray())
        {
            var archivos = version.GetProperty("assets").EnumerateArray()
                .Select(a => new ArchivoPublicado(
                    a.GetProperty("name").GetString()!,
                    new Uri(a.GetProperty("browser_download_url").GetString()!),
                    a.GetProperty("size").GetInt64()))
                .ToList();
            versiones.Add(new VersionEnGitHub(version.GetProperty("tag_name").GetString()!, archivos));
        }

        return versiones;
    }

    private static bool EsPermitida(Uri direccion) =>
        direccion.IsAbsoluteUri && direccion.Scheme == Uri.UriSchemeHttps && direccion.IsDefaultPort && ServidoresPermitidos.Contains(direccion.Host);

    private sealed record Resultado(string? Contenido, string? Error, bool Limitado = false);

    // Pide la dirección siguiendo como mucho 3 redirecciones, todas a servidores permitidos. Con destino, copia el
    // cuerpo ahí y devuelve la huella; sin destino, devuelve el texto. El tiempo máximo cuenta todo el pedido.
    private async Task<Resultado> Pedir(Uri direccion, string acepta, long tamanioMaximo, Stream? destino, TimeSpan tiempoMaximo, CancellationToken cancelar)
    {
        using var tiempo = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
        tiempo.CancelAfter(tiempoMaximo);
        try
        {
            var actual = direccion;
            for (var saltos = 0; ; saltos++)
            {
                if (!EsPermitida(actual))
                {
                    return new Resultado(null, "La actualización apuntaba a un servidor no permitido: no se descargó nada.");
                }

                using var pedido = new HttpRequestMessage(HttpMethod.Get, actual);
                pedido.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(acepta));
                using var respuesta = await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, tiempo.Token);

                if (EsRedireccion(respuesta.StatusCode))
                {
                    if (saltos >= MaximoDeRedirecciones || respuesta.Headers.Location is null)
                    {
                        return new Resultado(null, "GitHub redirigió demasiadas veces: no se descargó nada.");
                    }

                    actual = respuesta.Headers.Location.IsAbsoluteUri ? respuesta.Headers.Location : new Uri(actual, respuesta.Headers.Location);
                    continue;
                }

                if (respuesta.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                {
                    return new Resultado(null, null, Limitado: true);
                }

                if (!respuesta.IsSuccessStatusCode)
                {
                    return new Resultado(null, SinConexion);
                }

                if (respuesta.Content.Headers.ContentLength > tamanioMaximo)
                {
                    return new Resultado(null, "El archivo publicado es más grande de lo esperado: no se descargó.");
                }

                await using var cuerpo = await respuesta.Content.ReadAsStreamAsync(tiempo.Token);
                return await Copiar(cuerpo, destino, tamanioMaximo, tiempo.Token);
            }
        }
        catch (OperationCanceledException) when (!cancelar.IsCancellationRequested)
        {
            return new Resultado(null, SinConexion);
        }
        catch (HttpRequestException)
        {
            return new Resultado(null, SinConexion);
        }
        catch (IOException)
        {
            return new Resultado(null, SinConexion);
        }
    }

    private static bool EsRedireccion(HttpStatusCode codigo) =>
        codigo is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
            or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

    private static async Task<Resultado> Copiar(Stream cuerpo, Stream? destino, long tamanioMaximo, CancellationToken cancelar)
    {
        using var huella = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var memoria = destino is null ? new MemoryStream() : null;
        var salida = destino ?? memoria!;
        var bufer = new byte[81920];
        long total = 0;
        int leidos;
        while ((leidos = await cuerpo.ReadAsync(bufer, cancelar)) > 0)
        {
            total += leidos;
            if (total > tamanioMaximo)
            {
                return new Resultado(null, "El archivo publicado es más grande de lo esperado: no se descargó.");
            }

            huella.AppendData(bufer, 0, leidos);
            await salida.WriteAsync(bufer.AsMemory(0, leidos), cancelar);
        }

        return memoria is not null
            ? new Resultado(System.Text.Encoding.UTF8.GetString(memoria.ToArray()), null)
            : new Resultado(Convert.ToHexStringLower(huella.GetHashAndReset()), null);
    }
}
