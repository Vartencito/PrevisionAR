using System.Net;
using PrevisionAR.Web.Reportes;
using PrevisionAR.Web.Tests.Actualizaciones;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>
/// ADR 0018: el envío al buzón sale solo por HTTPS a Google Apps Script, lleva exactamente la vista previa, sigue la
/// redirección de Google solo hacia su servidor y nunca lanza excepciones. Todo con un servidor falso, sin internet.
/// </summary>
public class ClienteDelBuzonDeReportesTests
{
    private const string Buzon = "https://script.google.com/macros/s/BUZON-DE-PRUEBA/exec";

    private const string Eco = "https://script.googleusercontent.com/macros/echo?user_content_key=prueba";

    private static readonly ReporteParaEnviar Reporte = new("[Previsión AR] Problema – v0.4.1", "Tipo: Problema\n\nNo me avisa con 31/02.", "ana.ejemplo@example.com");

    [Fact]
    public async Task Enviar_RedireccionDeGoogleYOk_Enviado()
    {
        string? cuerpoEnviado = null;
        var manejador = new ManejadorFalso(pedido =>
        {
            if (pedido.Method == HttpMethod.Post)
            {
                cuerpoEnviado = pedido.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                return ManejadorFalso.Redirigir(Eco);
            }

            return ManejadorFalso.Texto("""{"ok":true}""");
        });
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        var resultado = await cliente.Enviar(Reporte, CancellationToken.None);

        Assert.Equal(ResultadoDelEnvio.Enviado, resultado);
        Assert.Equal(2, manejador.Pedidos.Count);
        Assert.Equal(new Uri(Buzon), manejador.Pedidos[0].RequestUri);
        Assert.Equal(HttpMethod.Get, manejador.Pedidos[1].Method);
        Assert.Equal(new Uri(Eco), manejador.Pedidos[1].RequestUri);
        Assert.Equal(Reporte.ComoJson(), cuerpoEnviado);
    }

    [Fact]
    public async Task Enviar_RespuestaDirectaOk_Enviado()
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => ManejadorFalso.Texto("""{"ok":true}""")), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Enviado, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Fact]
    public async Task Enviar_Encabezados_SoloUserAgentGenericoYSinDatosIdentificatorios()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Texto("""{"ok":true}"""));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        await cliente.Enviar(Reporte, CancellationToken.None);

        var pedido = Assert.Single(manejador.Pedidos);
        Assert.Equal("PrevisionAR/0.4.1", pedido.Headers.UserAgent.ToString());
        Assert.Equal(["User-Agent"], pedido.Headers.Select(h => h.Key));
        Assert.Null(pedido.Headers.Authorization);
    }

    [Theory]
    [InlineData("https://accounts.google.com/ServiceLogin")]
    [InlineData("http://script.googleusercontent.com/macros/echo")]
    [InlineData("https://ejemplo.invalid/robar")]
    public async Task Enviar_RedireccionAServidorNoPermitido_RechazadoSinSeguirla(string destino)
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Redirigir(destino));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        var resultado = await cliente.Enviar(Reporte, CancellationToken.None);

        Assert.Equal(ResultadoDelEnvio.Rechazado, resultado);
        Assert.Single(manejador.Pedidos);
    }

    [Fact]
    public async Task Enviar_DemasiadasRedirecciones_Rechazado()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Redirigir(Eco));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Rechazado, await cliente.Enviar(Reporte, CancellationToken.None));
        Assert.Equal(ClienteDelBuzonDeReportes.MaximoDeRedirecciones + 1, manejador.Pedidos.Count);
    }

    [Theory]
    [InlineData("""{"ok":false,"motivo":"tope"}""")]
    [InlineData("""{"ok":"true"}""")]
    [InlineData("<html>Error de Google</html>")]
    [InlineData("")]
    public async Task Enviar_BuzonNoConfirma_Rechazado(string respuesta)
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => ManejadorFalso.Texto(respuesta)), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Rechazado, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Enviar_ErrorDelServidor_Rechazado(HttpStatusCode codigo)
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => ManejadorFalso.Texto("""{"ok":true}""", codigo)), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Rechazado, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Fact]
    public async Task Enviar_RespuestaEnorme_Rechazado()
    {
        var enorme = """{"ok":true,"relleno":""" + "\"" + new string('x', 100_000) + "\"}";
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => ManejadorFalso.Texto(enorme)), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Rechazado, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Fact]
    public async Task Enviar_SinConexion_SinConexionYSinExcepcion()
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => throw new HttpRequestException("sin red")), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.SinConexion, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Fact]
    public async Task Enviar_ServidorQueNoResponde_SinConexionAlVencerElTiempo()
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorQueNoResponde(), "0.4.1", Buzon, TimeSpan.FromMilliseconds(50));

        Assert.Equal(ResultadoDelEnvio.SinConexion, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("no es una dirección")]
    [InlineData("http://script.google.com/macros/s/X/exec")]
    [InlineData("https://script.googleusercontent.com/macros/s/X/exec")]
    [InlineData("https://ejemplo.invalid/macros/s/X/exec")]
    [InlineData("https://script.google.com:8443/macros/s/X/exec")]
    public async Task Enviar_BuzonSinConfigurar_NoSaleNadaYRechazado(string direccion)
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Texto("""{"ok":true}"""));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", direccion);

        var resultado = await cliente.Enviar(Reporte, CancellationToken.None);

        Assert.False(cliente.EstaConfigurado);
        Assert.Equal(ResultadoDelEnvio.Rechazado, resultado);
        Assert.Empty(manejador.Pedidos);
    }

    [Fact]
    public void EstaConfigurado_DireccionDeScriptDeGoogle_Verdadero()
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => ManejadorFalso.Texto("")), "0.4.1", Buzon);

        Assert.True(cliente.EstaConfigurado);
    }

    /// <summary>
    /// La dirección publicada en el programa es la del script o, mientras el responsable no lo publique, vacía (la
    /// pantalla ofrece solo el correo). Nunca otra cosa.
    /// </summary>
    [Fact]
    public void DireccionDelBuzon_VaciaODeScriptDeGoogle()
    {
        var direccion = ClienteDelBuzonDeReportes.DireccionDelBuzon;

        Assert.True(
            direccion.Length == 0 || (direccion.StartsWith("https://script.google.com/macros/s/", StringComparison.Ordinal) && direccion.EndsWith("/exec", StringComparison.Ordinal)),
            $"Dirección del buzón inesperada: {direccion}");
    }

    [Fact]
    public async Task Enviar_RedireccionRelativa_SeResuelveContraElServidorActual()
    {
        var manejador = new ManejadorFalso(pedido => pedido.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("/macros/s/BUZON-DE-PRUEBA/echo", UriKind.Relative) } }
            : ManejadorFalso.Texto("""{"ok":true}"""));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Enviado, await cliente.Enviar(Reporte, CancellationToken.None));
        Assert.Equal(new Uri("https://script.google.com/macros/s/BUZON-DE-PRUEBA/echo"), manejador.Pedidos[1].RequestUri);
    }

    /// <summary>Con 307 tampoco se repite el POST: el reporte nunca se reenvía a otra dirección.</summary>
    [Fact]
    public async Task Enviar_Redireccion307_SigueConGetSinReenviarElReporte()
    {
        var manejador = new ManejadorFalso(pedido => pedido.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.TemporaryRedirect) { Headers = { Location = new Uri(Eco) } }
            : ManejadorFalso.Texto("""{"ok":true}"""));
        using var cliente = new ClienteDelBuzonDeReportes(manejador, "0.4.1", Buzon);

        await cliente.Enviar(Reporte, CancellationToken.None);

        Assert.Equal(HttpMethod.Get, manejador.Pedidos[1].Method);
        Assert.Null(manejador.Pedidos[1].Content);
    }

    [Fact]
    public async Task Enviar_RespuestaEnormeSinLargoDeclarado_RechazadoAlLeer()
    {
        var enorme = System.Text.Encoding.UTF8.GetBytes(new string('x', 100_000));
        using var cliente = new ClienteDelBuzonDeReportes(
            new ManejadorFalso(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FlujoSinLargo(enorme)) }), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.Rechazado, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    [Fact]
    public async Task Enviar_CorteAlLeer_SinConexion()
    {
        using var cliente = new ClienteDelBuzonDeReportes(new ManejadorFalso(_ => throw new IOException("corte")), "0.4.1", Buzon);

        Assert.Equal(ResultadoDelEnvio.SinConexion, await cliente.Enviar(Reporte, CancellationToken.None));
    }

    /// <summary>Un flujo que no dice su largo, para probar el tope mientras se lee.</summary>
    private sealed class FlujoSinLargo(byte[] contenido) : MemoryStream(contenido)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();
    }

    private sealed class ManejadorQueNoResponde : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("No llega nunca.");
        }
    }
}
