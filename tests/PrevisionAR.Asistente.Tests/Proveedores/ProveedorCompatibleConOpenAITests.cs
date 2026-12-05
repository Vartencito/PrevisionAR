using System.Net;
using System.Text.Json;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Proveedores;

/// <summary>ADR 0017, PR 1: el proveedor local, probado con un manejador HTTP falso (sin red ni modelo).</summary>
public class ProveedorCompatibleConOpenAITests
{
    private static readonly ConfiguracionDelProveedor Local = ConfiguracionDelProveedor.PorDefecto;

    private static readonly PedidoAlModelo DosMensajes = new(
        "Instrucciones de prueba.",
        [new MensajeAlModelo(RolDelMensaje.Abogado, "¿Cuántos años tiene?"), new MensajeAlModelo(RolDelMensaje.Asistente, "36 años."), new MensajeAlModelo(RolDelMensaje.Abogado, "¿Y meses?")],
        "chat-1",
        512);

    private static ProveedorCompatibleConOpenAI Proveedor(ManejadorHttpFalso manejador, ConfiguracionDelProveedor? configuracion = null) =>
        new(configuracion ?? Local, manejador);

    [Fact]
    public async Task Pedir_ServidorComoOllama_EnviaModeloMensajesEnOrdenYParametrosFijos()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(HttpMethod.Post, manejador.UltimoPedido!.Method);
        Assert.Equal("http://127.0.0.1:11434/v1/chat/completions", manejador.UltimoPedido.RequestUri!.AbsoluteUri);
        using var cuerpo = JsonDocument.Parse(manejador.UltimoCuerpo!);
        var raiz = cuerpo.RootElement;
        Assert.Equal("llama3.2:3b", raiz.GetProperty("model").GetString());
        var mensajes = raiz.GetProperty("messages").EnumerateArray()
            .Select(m => (m.GetProperty("role").GetString(), m.GetProperty("content").GetString())).ToList();
        Assert.Equal(
            [("system", "Instrucciones de prueba."), ("user", "¿Cuántos años tiene?"), ("assistant", "36 años."), ("user", "¿Y meses?")],
            mensajes);
        Assert.Equal(0, raiz.GetProperty("temperature").GetInt32());
        Assert.Equal(ProveedorCompatibleConOpenAI.Semilla, raiz.GetProperty("seed").GetInt32());
        Assert.Equal(512, raiz.GetProperty("max_tokens").GetInt32());
        Assert.False(raiz.GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task Pedir_RespuestaCorrecta_DevuelveTextoModeloYTokensDelPedido()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Null(respuesta.Problema);
        Assert.Equal("El caso suma 36 años de servicios.", respuesta.Texto);
        Assert.Equal("llama3.2:3b", respuesta.Modelo);
        Assert.Equal(812, respuesta.TokensDelPedido);
    }

    [Fact]
    public void CuerpoDelPedido_MismoPedidoDosVeces_MismosBytes()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        Assert.Equal(proveedor.CuerpoDelPedido(DosMensajes), proveedor.CuerpoDelPedido(DosMensajes));
    }

    [Fact]
    public async Task Pedir_SinClave_NoMandaAutorizacion()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Null(manejador.UltimoPedido!.Headers.Authorization);
    }

    [Fact]
    public async Task Pedir_ConClaveLocal_MandaAutorizacionBearer()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Clave = "clave-ficticia" });

        await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal("Bearer", manejador.UltimoPedido!.Headers.Authorization!.Scheme);
        Assert.Equal("clave-ficticia", manejador.UltimoPedido.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task Pedir_ModeloInexistente_FaltaElModeloSinExcepcion()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: ManejadorHttpFalso.ModeloInexistente, estadoDelChat: HttpStatusCode.NotFound);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.FaltaElModelo, respuesta.Problema!.Tipo);
        Assert.Contains("ollama pull llama3.2:3b", respuesta.Problema.Mensaje, StringComparison.Ordinal);
        Assert.Equal(string.Empty, respuesta.Texto);
    }

    [Fact]
    public async Task Pedir_ServidorApagado_SinServidor()
    {
        using var manejador = ManejadorHttpFalso.Apagado();
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.SinServidor, respuesta.Problema!.Tipo);
    }

    [Fact]
    public async Task Pedir_ServidorLento_TiempoAgotadoSinExcepcion()
    {
        using var manejador = ManejadorHttpFalso.Lento();
        using var proveedor = Proveedor(manejador, Local with { TiempoMaximo = TimeSpan.FromMilliseconds(100) });

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.TiempoAgotado, respuesta.Problema!.Tipo);
    }

    [Fact]
    public async Task Pedir_CanceladoPorElAbogado_LanzaCancelacion()
    {
        using var manejador = ManejadorHttpFalso.Lento();
        using var proveedor = Proveedor(manejador);
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => proveedor.Pedir(DosMensajes, null, cancelacion.Token));
    }

    [Theory]
    [InlineData("esto no es JSON")]
    [InlineData("""{"model":"llama3.2:3b"}""")]
    [InlineData("""{"choices":[]}""")]
    [InlineData("[1,2]")]
    public async Task Pedir_RespuestaRotaOSinChoices_RespuestaInvalidaSinExcepcion(string cuerpo)
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: cuerpo);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
    }

    [Fact]
    public async Task Pedir_ErrorDelServidor_RespuestaInvalida()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: "{}", estadoDelChat: HttpStatusCode.InternalServerError);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
        Assert.Contains("500", respuesta.Problema.Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Comprobar_ModeloInstalado_ListoConLaLista()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        var estado = await proveedor.Comprobar(CancellationToken.None);

        var listo = Assert.IsType<EstadoDelProveedor.Listo>(estado);
        Assert.Equal(["llama3.2:3b", "qwen2.5:3b"], listo.ModelosInstalados);
        Assert.Equal("http://127.0.0.1:11434/v1/models", manejador.UltimoPedido!.RequestUri!.AbsoluteUri);
        Assert.Equal(HttpMethod.Get, manejador.UltimoPedido.Method);
    }

    [Fact]
    public async Task Comprobar_SinTagYConLatestInstalado_Listo()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(modelos: """{"data":[{"id":"llama3.2:latest"}]}""");
        using var proveedor = Proveedor(manejador, Local with { Modelo = "llama3.2" });

        Assert.IsType<EstadoDelProveedor.Listo>(await proveedor.Comprobar(CancellationToken.None));
    }

    [Fact]
    public async Task Comprobar_ModeloNoInstalado_FaltaElModeloConLosInstalados()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Modelo = "x" });

        var estado = await proveedor.Comprobar(CancellationToken.None);

        var falta = Assert.IsType<EstadoDelProveedor.FaltaElModelo>(estado);
        Assert.Equal("x", falta.Modelo);
        Assert.Equal(["llama3.2:3b", "qwen2.5:3b"], falta.ModelosInstalados);
    }

    [Fact]
    public async Task Comprobar_ServidorApagado_SinServidor()
    {
        using var manejador = ManejadorHttpFalso.Apagado();
        using var proveedor = Proveedor(manejador);

        var estado = await proveedor.Comprobar(CancellationToken.None);

        Assert.Contains("Ollama", Assert.IsType<EstadoDelProveedor.SinServidor>(estado).Mensaje, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("esto no es JSON")]
    [InlineData("""{"object":"list"}""")]
    public async Task Comprobar_JsonRoto_FalloSinExcepcion(string cuerpo)
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(modelos: cuerpo);
        using var proveedor = Proveedor(manejador);

        Assert.IsType<EstadoDelProveedor.Fallo>(await proveedor.Comprobar(CancellationToken.None));
    }

    [Fact]
    public async Task Comprobar_ServidorLento_FalloPorTiempoSinExcepcion()
    {
        using var manejador = ManejadorHttpFalso.Lento();
        using var proveedor = Proveedor(manejador, Local with { TiempoMaximo = TimeSpan.FromMilliseconds(100) });

        var estado = await proveedor.Comprobar(CancellationToken.None);

        Assert.Contains("no respondió", Assert.IsType<EstadoDelProveedor.Fallo>(estado).Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PedirYComprobar_DireccionExterna_NingunPedidoHttpYExternoNoHabilitado()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Direccion = new Uri("http://192.168.0.10:11434/v1") });

        var estado = await proveedor.Comprobar(CancellationToken.None);
        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.True(proveedor.EsExterno);
        Assert.IsType<EstadoDelProveedor.ExternoNoHabilitado>(estado);
        Assert.Equal(TipoDeProblema.ExternoNoHabilitado, respuesta.Problema!.Tipo);
        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public void Descripcion_Local_DiceLocalDireccionYModelo()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);

        Assert.False(proveedor.EsExterno);
        Assert.Equal("Local: http://127.0.0.1:11434/v1 (llama3.2:3b)", proveedor.Descripcion);
    }

    [Fact]
    public void Crear_ConfiguracionPorDefecto_EsLocal()
    {
        using var proveedor = ProveedorCompatibleConOpenAI.Crear(ConfiguracionDelProveedor.PorDefecto);

        Assert.False(proveedor.EsExterno);
    }
}
