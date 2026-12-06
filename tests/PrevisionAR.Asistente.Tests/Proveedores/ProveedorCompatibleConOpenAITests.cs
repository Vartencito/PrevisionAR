using PrevisionAR.Asistente.Envios;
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

    /// <summary>
    /// Los bytes exactos del cuerpo: la huella del permiso de la fase externa depende de que no cambien entre
    /// versiones. Si este test falla por un cambio deliberado del formato, hay que decirlo en el PR.
    /// </summary>
    [Fact]
    public void CuerpoDelPedido_FormatoFijo_BytesEsperados()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);
        var pedido = new PedidoAlModelo("Instrucción", [new MensajeAlModelo(RolDelMensaje.Abogado, "¿Cuántos?")], "chat-1", 512);

        var cuerpo = System.Text.Encoding.UTF8.GetString(proveedor.CuerpoDelPedido(pedido));

        Assert.Equal(
            """{"model":"llama3.2:3b","messages":[{"role":"system","content":"Instrucci\u00F3n"},{"role":"user","content":"\u00BFCu\u00E1ntos?"}],"temperature":0,"seed":17,"max_tokens":512,"stream":false}""",
            cuerpo);
    }

    [Fact]
    public void CuerpoDelPedido_MensajeConImagen_MandaTextoEImagenComoPartes()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador);
        var mensaje = new MensajeAlModelo(RolDelMensaje.Abogado, "Transcriba") { Imagenes = [new ImagenDelMensaje("image/png", [1, 2, 3])] };
        var pedido = new PedidoAlModelo("I", [mensaje], "transcripcion-1", 100);

        var cuerpo = System.Text.Encoding.UTF8.GetString(proveedor.CuerpoDelPedido(pedido));

        Assert.Equal(
            """{"model":"llama3.2:3b","messages":[{"role":"system","content":"I"},{"role":"user","content":[{"type":"text","text":"Transcriba"},{"type":"image_url","image_url":{"url":"data:image/png;base64,AQID"}}]}],"temperature":0,"seed":17,"max_tokens":100,"stream":false}""",
            cuerpo);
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
    [InlineData("""{"choices":[1]}""")]
    [InlineData("""{"choices":[null]}""")]
    [InlineData("""{"choices":[{"message":"hola"}]}""")]
    public async Task Pedir_RespuestaRotaOSinChoices_RespuestaInvalidaSinExcepcion(string cuerpo)
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: cuerpo);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"812\"")]
    public async Task Pedir_PromptTokensQueNoEsNumero_SinTokensYSinProblema(string tokens)
    {
        var cuerpo = """{"choices":[{"message":{"role":"assistant","content":"Hola."}}],"usage":{"prompt_tokens":""" + tokens + "}}";
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: cuerpo);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Null(respuesta.Problema);
        Assert.Null(respuesta.TokensDelPedido);
        Assert.Equal("Hola.", respuesta.Texto);
    }

    [Fact]
    public async Task Pedir_RespuestaCortadaPorElLargo_RespuestaCortada()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: """{"choices":[{"message":{"role":"assistant","content":"El caso tiene"},"finish_reason":"length"}]}""");
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaCortada, respuesta.Problema!.Tipo);
        Assert.Equal(string.Empty, respuesta.Texto);
    }

    [Fact]
    public async Task Pedir_404SinMencionarElModelo_RespuestaInvalidaNoFaltaElModelo()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: "404 page not found", estadoDelChat: HttpStatusCode.NotFound);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
    }

    [Theory]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    [InlineData(HttpStatusCode.PermanentRedirect)]
    [InlineData(HttpStatusCode.Found)]
    public async Task Pedir_ServidorLocalRedirigeAOtraPc_UnSoloPedidoYProblema(HttpStatusCode redireccion)
    {
        using var manejador = ManejadorHttpFalso.Redirige(redireccion, "http://192.168.0.10:11434/v1/chat/completions");
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);
        var estado = await proveedor.Comprobar(CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
        Assert.IsType<EstadoDelProveedor.Fallo>(estado);
        Assert.Equal(2, manejador.Pedidos);
    }

    [Fact]
    public void CrearManejador_SinRedireccionesNiProxy()
    {
        using var manejador = ProveedorCompatibleConOpenAI.CrearManejador();

        Assert.False(manejador.AllowAutoRedirect);
        Assert.False(manejador.UseProxy);
    }

    [Theory]
    [InlineData("ftp://localhost/v1")]
    [InlineData("file:///C:/modelos")]
    public void Crear_DireccionQueNoEsHttp_Lanza(string direccion) =>
        Assert.Throws<ArgumentException>(() => ProveedorCompatibleConOpenAI.Crear(Local with { Direccion = new Uri(direccion) }));

    [Fact]
    public void Crear_DireccionNula_Lanza() =>
        Assert.Throws<ArgumentException>(() => ProveedorCompatibleConOpenAI.Crear(Local with { Direccion = null! }));

    [Fact]
    public void Crear_ModeloVacio_Lanza() =>
        Assert.Throws<ArgumentException>(() => ProveedorCompatibleConOpenAI.Crear(Local with { Modelo = " " }));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_TiempoMaximoNoPositivo_Lanza(int segundos) =>
        Assert.Throws<ArgumentException>(() => ProveedorCompatibleConOpenAI.Crear(Local with { TiempoMaximo = TimeSpan.FromSeconds(segundos) }));

    [Theory]
    [InlineData("http://127.0.0.1:11434/v1/")]
    [InlineData("http://127.0.0.1:11434/v1")]
    public async Task Pedir_DireccionConOSinBarraFinal_MismaUrl(string direccion)
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Direccion = new Uri(direccion) });

        await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal("http://127.0.0.1:11434/v1/chat/completions", manejador.UltimoPedido!.RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task Pedir_DireccionSinV1_SeUsaTalCual()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Direccion = new Uri("http://localhost:1234") });

        await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal("http://localhost:1234/chat/completions", manejador.UltimoPedido!.RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task Comprobar_CanceladoPorElAbogado_LanzaCancelacion()
    {
        using var manejador = ManejadorHttpFalso.Lento();
        using var proveedor = Proveedor(manejador);
        using var cancelacion = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => proveedor.Comprobar(cancelacion.Token));
    }

    [Fact]
    public void Descripcion_DireccionConUsuarioYClave_NoLosMuestra()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, Local with { Direccion = new Uri("http://usuario:secreto@127.0.0.1:11434/v1") });

        Assert.Equal("Local: http://127.0.0.1:11434/v1 (llama3.2:3b)", proveedor.Descripcion);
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

    private static readonly ConfiguracionDelProveedor ExternaAceptada =
        new(new Uri("https://nube.example.com/v1"), "llama3.2:3b", "clave-ficticia", 4096, TimeSpan.FromMinutes(1)) { ExternoAceptado = true };

    private static readonly PedidoAlModelo ConImagen = new(
        "I", [new MensajeAlModelo(RolDelMensaje.Abogado, "Transcriba") { Imagenes = [new ImagenDelMensaje("image/png", [1, 2, 3])] }], "transcripcion-1", 100);

    [Fact]
    public async Task Pedir_ExternoAceptadoSinPermiso_NingunPedidoHttp()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);

        var respuesta = await proveedor.Pedir(ConImagen, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.ExternoNoHabilitado, respuesta.Problema!.Tipo);
        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public async Task Pedir_PermisoDeOtroPedido_LanzaSinConectarse()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);
        var permiso = PermisoDeEnvio.Conceder(ExternaAceptada.Direccion, [DosMensajes]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => proveedor.Pedir(ConImagen, permiso, CancellationToken.None));

        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public async Task Pedir_PermisoDeOtroDestino_LanzaSinConectarse()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);
        var permiso = PermisoDeEnvio.Conceder(new Uri("https://otra.example.com/v1"), [ConImagen]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => proveedor.Pedir(ConImagen, permiso, CancellationToken.None));

        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public async Task Pedir_PermisoQueCubreElPedido_LoMandaConLaClave()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);
        var permiso = PermisoDeEnvio.Conceder(ExternaAceptada.Direccion, [ConImagen]);

        var respuesta = await proveedor.Pedir(ConImagen, permiso, CancellationToken.None);

        Assert.Null(respuesta.Problema);
        Assert.Equal(1, manejador.Pedidos);
        Assert.Equal("Bearer", manejador.UltimoPedido!.Headers.Authorization!.Scheme);
    }

    [Fact]
    public async Task Pedir_ExternoSinAvisoAceptadoConPermiso_NingunPedidoHttp()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada with { ExternoAceptado = false });

        var respuesta = await proveedor.Pedir(ConImagen, PermisoDeEnvio.Conceder(ExternaAceptada.Direccion, [ConImagen]), CancellationToken.None);

        Assert.Equal(TipoDeProblema.ExternoNoHabilitado, respuesta.Problema!.Tipo);
        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public void Crear_ExternoAceptadoConHttp_Rechaza()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();

        Assert.Throws<ArgumentException>(() => Proveedor(manejador, ExternaAceptada with { Direccion = new Uri("http://nube.example.com/v1") }));
    }

    [Fact]
    public async Task Comprobar_ExternoAceptado_PideLaListaDeModelos()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);

        var estado = await proveedor.Comprobar(CancellationToken.None);

        Assert.IsType<EstadoDelProveedor.Listo>(estado);
        Assert.Equal(1, manejador.Pedidos);
    }

    [Fact]
    public async Task Comprobar_ExternoAceptado_MandaLaClave()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);

        await proveedor.Comprobar(CancellationToken.None);

        Assert.Equal("Bearer", manejador.UltimoPedido!.Headers.Authorization!.Scheme);
        Assert.Equal("clave-ficticia", manejador.UltimoPedido.Headers.Authorization.Parameter);
    }

    /// <summary>
    /// El chat nunca pasa permiso (ADR 0019): aunque el aviso esté aceptado y el contexto venga tapado, no sale ningún
    /// pedido. (Con el contexto sin tapar, el chat ni siquiera lo intenta.)
    /// </summary>
    [Fact]
    public async Task Chat_ProveedorExternoAceptado_NingunPedidoHttp()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama();
        using var proveedor = Proveedor(manejador, ExternaAceptada);
        var contexto = new PrevisionAR.Asistente.Chat.ContextoDelChat("[C1] Caso ficticio.", PrevisionAR.Asistente.Chat.PrivacidadDelContexto.TapadoParaEnvioExterno);

        await PrevisionAR.Asistente.Chat.AsistenteDelChat.Preguntar(
            PrevisionAR.Asistente.Chat.Conversacion.Nueva(proveedor), "¿Cumple?", contexto, proveedor, new PrevisionAR.Asistente.Chat.PresupuestoDelChat(4096), null, CancellationToken.None);

        Assert.Equal(0, manejador.Pedidos);
    }

    [Fact]
    public async Task Pedir_ModeloQueNoAceptaImagenes_ModeloSinVisionConMensajeClaro()
    {
        const string Rechazo = """{"error":{"message":"Multimodal data provided, but model does not support multimodal requests.","type":"invalid_request_error"}}""";
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: Rechazo, estadoDelChat: HttpStatusCode.BadRequest);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.ModeloSinVision, respuesta.Problema!.Tipo);
        Assert.Contains("no lee imágenes", respuesta.Problema.Mensaje, StringComparison.Ordinal);
        Assert.Contains("llama3.2:3b", respuesta.Problema.Mensaje, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pedir_ErrorConMensajeDelServidor_LoMuestraJuntoAlCodigo()
    {
        using var manejador = ManejadorHttpFalso.ComoOllama(chat: """{"error":"memoria insuficiente"}""", estadoDelChat: HttpStatusCode.InternalServerError);
        using var proveedor = Proveedor(manejador);

        var respuesta = await proveedor.Pedir(DosMensajes, null, CancellationToken.None);

        Assert.Equal(TipoDeProblema.RespuestaInvalida, respuesta.Problema!.Tipo);
        Assert.Equal("El servidor respondió con un error (500): memoria insuficiente", respuesta.Problema.Mensaje);
    }

    [Theory]
    [InlineData("""{"capabilities":["completion","vision"]}""", true)]
    [InlineData("""{"capabilities":["completion","tools"]}""", false)]
    [InlineData("""{"modelfile":"..."}""", null)]
    [InlineData("no es json", null)]
    public async Task LeeImagenes_RespuestaDeOllama_SegunCapacidades(string show, bool? esperado)
    {
        using var manejador = ManejadorHttpFalso.ConCapacidades(show);
        using var proveedor = Proveedor(manejador);

        var leeImagenes = await proveedor.LeeImagenes(CancellationToken.None);

        Assert.Equal(esperado, leeImagenes);
        Assert.Equal("http://127.0.0.1:11434/api/show", manejador.UltimoPedido!.RequestUri!.AbsoluteUri);
        Assert.Contains("\"model\":\"llama3.2:3b\"", manejador.UltimoCuerpo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LeeImagenes_ServidorSinApiShow_Null()
    {
        using var manejador = ManejadorHttpFalso.ConCapacidades("{}", HttpStatusCode.NotFound);
        using var proveedor = Proveedor(manejador);

        Assert.Null(await proveedor.LeeImagenes(CancellationToken.None));
    }

    [Fact]
    public async Task LeeImagenes_ServidorApagado_Null()
    {
        using var manejador = ManejadorHttpFalso.Apagado();
        using var proveedor = Proveedor(manejador);

        Assert.Null(await proveedor.LeeImagenes(CancellationToken.None));
    }

    [Fact]
    public async Task LeeImagenes_DireccionExterna_NingunPedidoHttp()
    {
        using var manejador = ManejadorHttpFalso.ConCapacidades("""{"capabilities":["vision"]}""");
        using var proveedor = Proveedor(manejador, ExternaAceptada);

        Assert.Null(await proveedor.LeeImagenes(CancellationToken.None));
        Assert.Equal(0, manejador.Pedidos);
    }
}
