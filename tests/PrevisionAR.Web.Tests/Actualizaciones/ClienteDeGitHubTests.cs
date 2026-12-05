using System.Net;
using System.Security.Cryptography;
using System.Text;
using PrevisionAR.Web.Actualizaciones;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>ADR 0015, decisiones 5 y 6: solo HTTPS a GitHub, sin datos identificatorios y sin excepciones hacia afuera.</summary>
public class ClienteDeGitHubTests
{
    private const string Descarga = "https://github.com/Vartencito/PrevisionAR/releases/download/v0.5.0/archivo";

    private const string JsonDeVersiones = """
        [{"tag_name": "v0.5.0", "prerelease": true, "assets": [
            {"name": "PrevisionAR-v0.5.0-instalador-windows.exe", "browser_download_url": "https://github.com/Vartencito/PrevisionAR/releases/download/v0.5.0/PrevisionAR-v0.5.0-instalador-windows.exe", "size": 1234},
            {"name": "SHA256SUMS.txt", "browser_download_url": "https://github.com/Vartencito/PrevisionAR/releases/download/v0.5.0/SHA256SUMS.txt", "size": 200}]}]
        """;

    [Fact]
    public async Task Versiones_RespuestaDeGitHub_LeeEtiquetasYArchivos()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Texto(JsonDeVersiones));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");

        var respuesta = await cliente.Versiones(CancellationToken.None);

        var version = Assert.Single(respuesta.Valor!);
        Assert.Equal("v0.5.0", version.Etiqueta);
        Assert.Equal(2, version.Archivos.Count);
        Assert.Equal(1234, version.Archivos[0].Tamanio);
        Assert.Equal(ClienteDeGitHub.DireccionDeLasVersiones, manejador.Pedidos[0].RequestUri);
    }

    [Fact]
    public async Task Versiones_Encabezados_SoloUserAgentGenericoYSinDatosIdentificatorios()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Texto("[]"));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");

        await cliente.Versiones(CancellationToken.None);

        var pedido = Assert.Single(manejador.Pedidos);
        Assert.Equal("PrevisionAR/0.4.1", pedido.Headers.UserAgent.ToString());
        Assert.Equal(["Accept", "User-Agent"], pedido.Headers.Select(h => h.Key).Order());
        Assert.Null(pedido.Headers.Authorization);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Versiones_LimiteDeGitHub_SinNovedadesYSinError(HttpStatusCode codigo)
    {
        using var cliente = new ClienteDeGitHub(new ManejadorFalso(_ => ManejadorFalso.Texto("límite", codigo)), "0.4.1");

        var respuesta = await cliente.Versiones(CancellationToken.None);

        Assert.Null(respuesta.Error);
        Assert.Empty(respuesta.Valor!);
    }

    [Fact]
    public async Task Versiones_RespuestaIlegible_ErrorControlado()
    {
        using var cliente = new ClienteDeGitHub(new ManejadorFalso(_ => ManejadorFalso.Texto("<html>no es json</html>")), "0.4.1");

        var respuesta = await cliente.Versiones(CancellationToken.None);

        Assert.Null(respuesta.Valor);
        Assert.NotNull(respuesta.Error);
    }

    [Fact]
    public async Task Versiones_SinConexion_ErrorControlado()
    {
        using var cliente = new ClienteDeGitHub(new ManejadorFalso(_ => throw new HttpRequestException("sin red")), "0.4.1");

        var respuesta = await cliente.Versiones(CancellationToken.None);

        Assert.NotNull(respuesta.Error);
    }

    [Fact]
    public async Task Versiones_TiempoAgotado_ErrorControlado()
    {
        using var cliente = new ClienteDeGitHub(new ManejadorFalso(_ => throw new TaskCanceledException("tiempo")), "0.4.1");

        var respuesta = await cliente.Versiones(CancellationToken.None);

        Assert.NotNull(respuesta.Error);
    }

    [Fact]
    public async Task Descargar_RedireccionAServidorDeGitHub_DescargaYDevuelveLaHuella()
    {
        var contenido = Encoding.UTF8.GetBytes("instalador ficticio");
        var manejador = new ManejadorFalso(p => p.RequestUri!.Host == "github.com"
            ? ManejadorFalso.Redirigir("https://release-assets.githubusercontent.com/archivo?firma=x")
            : ManejadorFalso.Bytes(contenido));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");
        using var destino = new MemoryStream();

        var respuesta = await cliente.Descargar(new Uri(Descarga), destino, 1000, CancellationToken.None);

        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(contenido)), respuesta.Valor);
        Assert.Equal(contenido, destino.ToArray());
        Assert.Equal(2, manejador.Pedidos.Count);
    }

    [Theory]
    [InlineData("https://servidor-ajeno.example.com/archivo")]
    [InlineData("http://objects.githubusercontent.com/archivo")]
    [InlineData("https://github.com.example.com/archivo")]
    [InlineData("https://github.com:8443/archivo")]
    public async Task Descargar_RedireccionNoPermitida_NoDescarga(string destinoDeLaRedireccion)
    {
        var manejador = new ManejadorFalso(p => p.RequestUri!.AbsoluteUri.StartsWith(Descarga, StringComparison.Ordinal)
            ? ManejadorFalso.Redirigir(destinoDeLaRedireccion)
            : ManejadorFalso.Bytes([1, 2, 3]));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");
        using var destino = new MemoryStream();

        var respuesta = await cliente.Descargar(new Uri(Descarga), destino, 1000, CancellationToken.None);

        Assert.NotNull(respuesta.Error);
        Assert.Single(manejador.Pedidos);
        Assert.Equal(0, destino.Length);
    }

    [Fact]
    public async Task Descargar_MasDeTresRedirecciones_NoDescarga()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Redirigir(Descarga));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");

        var respuesta = await cliente.Descargar(new Uri(Descarga), new MemoryStream(), 1000, CancellationToken.None);

        Assert.NotNull(respuesta.Error);
        Assert.Equal(ClienteDeGitHub.MaximoDeRedirecciones + 1, manejador.Pedidos.Count);
    }

    [Fact]
    public async Task Descargar_CuerpoMasGrandeQueElMaximo_Corta()
    {
        using var cliente = new ClienteDeGitHub(new ManejadorFalso(_ => ManejadorFalso.Bytes(new byte[2000])), "0.4.1");

        var respuesta = await cliente.Descargar(new Uri(Descarga), new MemoryStream(), 1000, CancellationToken.None);

        Assert.Null(respuesta.Valor);
        Assert.NotNull(respuesta.Error);
    }

    [Fact]
    public async Task Texto_DireccionInicialNoPermitida_NoPide()
    {
        var manejador = new ManejadorFalso(_ => ManejadorFalso.Texto("x"));
        using var cliente = new ClienteDeGitHub(manejador, "0.4.1");

        var respuesta = await cliente.Texto(new Uri("https://example.com/SHA256SUMS.txt"), CancellationToken.None);

        Assert.NotNull(respuesta.Error);
        Assert.Empty(manejador.Pedidos);
    }
}
