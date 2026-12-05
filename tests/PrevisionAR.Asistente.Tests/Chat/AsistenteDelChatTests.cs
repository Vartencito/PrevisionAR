using System.Security.Cryptography;
using System.Text;
using PrevisionAR.Asistente.Chat;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Chat;

/// <summary>ADR 0017, PR 2: armado del pedido, control de cada respuesta y conversación, sin modelo.</summary>
public class AsistenteDelChatTests
{
    private static readonly ContextoDelChat Contexto = new(
        "[C1] Caso ficticio. R001 Servicios con aportes: 36 años, 7 meses, 1 día (439 meses completos). R002: cumple.",
        PrivacidadDelContexto.Local);

    private static readonly PresupuestoDelChat Presupuesto = new(4096);

    private static Task<Conversacion> Preguntar(ProveedorFalso proveedor, Conversacion conversacion, string pregunta) =>
        AsistenteDelChat.Preguntar(conversacion, pregunta, Contexto, proveedor, Presupuesto, null, CancellationToken.None);

    [Fact]
    public void ArmarPedido_MismosDatosDosVeces_PedidosIdenticosByteAByte()
    {
        var conversacion = new Conversacion("Local", [
            new MensajeDelChat(RolDelMensaje.Abogado, "¿Cumple?", EstadoDelMensaje.Pregunta, [], null),
            new MensajeDelChat(RolDelMensaje.Asistente, "Sí, cumple (R002).", EstadoDelMensaje.RespuestaControlada, [], "falso"),
        ]);

        var primero = AsistenteDelChat.ArmarPedido(conversacion, "¿Cuántos meses?", Contexto, Presupuesto);
        var segundo = AsistenteDelChat.ArmarPedido(conversacion, "¿Cuántos meses?", Contexto, Presupuesto);

        Assert.Equal(Serializar(primero), Serializar(segundo));
    }

    [Fact]
    public void ArmarPedido_UltimoMensaje_HechosRecordatorioYPreguntaAlFinal()
    {
        var pedido = AsistenteDelChat.ArmarPedido(new Conversacion("Local", []), "¿Cumple?", Contexto, Presupuesto);

        var ultimo = Assert.Single(pedido.Mensajes);
        Assert.Equal(RolDelMensaje.Abogado, ultimo.Rol);
        Assert.StartsWith("HECHOS:\n" + Contexto.Hechos, ultimo.Texto, StringComparison.Ordinal);
        Assert.EndsWith(InstruccionesDelChat.Recordatorio + "\n\nPREGUNTA: ¿Cumple?", ultimo.Texto, StringComparison.Ordinal);
        Assert.Equal(InstruccionesDelChat.Texto, pedido.Instrucciones);
        Assert.Equal("chat-1", pedido.VersionDeLasInstrucciones);
        Assert.Equal(PresupuestoDelChat.TokensDeRespuesta, pedido.MaximoDeTokensDeRespuesta);
    }

    [Fact]
    public async Task Preguntar_RespuestaConNumeroQueNoEstaEnLoEnviado_DescartadaSinTexto()
    {
        var proveedor = ProveedorFalso.Responde("Le faltan 372 meses (R002).");

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cuánto le falta?");

        var respuesta = conversacion.Mensajes[^1];
        Assert.Equal(EstadoDelMensaje.RespuestaDescartada, respuesta.Estado);
        Assert.Equal(string.Empty, respuesta.Texto);
        Assert.Equal(["372 meses"], respuesta.NoEncontrados);
    }

    [Fact]
    public async Task Preguntar_RespuestaConNumerosDelContexto_Controlada()
    {
        var proveedor = ProveedorFalso.Responde("[C1] tiene 439 meses de servicios con aportes (R001).");

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cuántos meses tiene?");

        Assert.Equal(2, conversacion.Mensajes.Count);
        Assert.Equal(EstadoDelMensaje.Pregunta, conversacion.Mensajes[0].Estado);
        var respuesta = conversacion.Mensajes[1];
        Assert.Equal(EstadoDelMensaje.RespuestaControlada, respuesta.Estado);
        Assert.Equal("[C1] tiene 439 meses de servicios con aportes (R001).", respuesta.Texto);
        Assert.Equal("falso", respuesta.Modelo);
    }

    [Theory]
    [InlineData("Puede aplicar la Ley 27.705.")]
    [InlineData("Según R004, no cumple.")]
    public async Task Preguntar_RespuestaQueCitaNormaAusente_Descartada(string texto)
    {
        var proveedor = ProveedorFalso.Responde(texto);

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Puede jubilarse?");

        Assert.Equal(EstadoDelMensaje.RespuestaDescartada, conversacion.Mensajes[^1].Estado);
    }

    [Fact]
    public async Task Preguntar_NumeroDeUnaRespuestaAnterior_NoCuentaComoEnviado()
    {
        // La respuesta anterior se controló con los hechos de su momento; los de ahora no tienen "500".
        var proveedor = ProveedorFalso.Responde("Tiene 500 meses.");
        var anterior = new Conversacion(proveedor.Descripcion, [
            new MensajeDelChat(RolDelMensaje.Abogado, "¿Cuántos meses?", EstadoDelMensaje.Pregunta, [], null),
            new MensajeDelChat(RolDelMensaje.Asistente, "Tiene 500 meses.", EstadoDelMensaje.RespuestaControlada, [], "falso"),
        ]);

        var conversacion = await Preguntar(proveedor, anterior, "¿Y ahora?");

        Assert.Equal(EstadoDelMensaje.RespuestaDescartada, conversacion.Mensajes[^1].Estado);
    }

    [Fact]
    public void ArmarPedido_ConversacionMasLargaQueElVeintePorCiento_SeCaenLosTurnosMasViejosYNuncaUnaDescartada()
    {
        var largo = new string('x', 900);
        var mensajes = new List<MensajeDelChat>();
        for (var i = 0; i < 6; i++)
        {
            mensajes.Add(new MensajeDelChat(RolDelMensaje.Abogado, $"pregunta {i} {largo}", EstadoDelMensaje.Pregunta, [], null));
            mensajes.Add(new MensajeDelChat(RolDelMensaje.Asistente, $"respuesta {i}", EstadoDelMensaje.RespuestaControlada, [], "falso"));
        }

        mensajes.Add(new MensajeDelChat(RolDelMensaje.Abogado, "pregunta descartada", EstadoDelMensaje.Pregunta, [], null));
        mensajes.Add(new MensajeDelChat(RolDelMensaje.Asistente, string.Empty, EstadoDelMensaje.RespuestaDescartada, ["372"], "falso"));
        mensajes.Add(new MensajeDelChat(RolDelMensaje.Abogado, "pregunta con error", EstadoDelMensaje.Pregunta, [], null));
        mensajes.Add(new MensajeDelChat(RolDelMensaje.Asistente, "Sin servidor.", EstadoDelMensaje.Error, [], "falso"));

        var pedido = AsistenteDelChat.ArmarPedido(new Conversacion("Local", mensajes), "¿Y?", Contexto, Presupuesto);

        var anteriores = pedido.Mensajes.Take(pedido.Mensajes.Count - 1).ToList();
        Assert.True(anteriores.Sum(m => m.Texto.Length) <= Presupuesto.CaracteresParaLaConversacion);
        // Entran los turnos más nuevos (los dos últimos de los seis), en orden y alternando roles.
        Assert.Equal(["pregunta 4", "respuesta 4", "pregunta 5", "respuesta 5"], anteriores.Select(m => m.Texto.Split(' ')[0] + " " + m.Texto.Split(' ')[1]));
        Assert.Equal([RolDelMensaje.Abogado, RolDelMensaje.Asistente, RolDelMensaje.Abogado, RolDelMensaje.Asistente], anteriores.Select(m => m.Rol));
        Assert.DoesNotContain(pedido.Mensajes, m => m.Texto.Contains("descartada", StringComparison.Ordinal) || m.Texto.Contains("con error", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Preguntar_PromptTokensDelNoventaYCincoPorCiento_DescartadaPorRecorte()
    {
        var proveedor = new ProveedorFalso(false, new RespuestaDelModelo("[C1] cumple (R002).", "falso", 3892));

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cumple?");

        var respuesta = conversacion.Mensajes[^1];
        Assert.Equal(EstadoDelMensaje.Error, respuesta.Estado);
        Assert.Equal(AsistenteDelChat.AvisoDeRecorte, respuesta.Texto);
    }

    [Fact]
    public async Task Preguntar_PromptTokensPorDebajoDelNoventaYCinco_Controlada()
    {
        var proveedor = new ProveedorFalso(false, new RespuestaDelModelo("[C1] cumple (R002).", "falso", 3891));

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cumple?");

        Assert.Equal(EstadoDelMensaje.RespuestaControlada, conversacion.Mensajes[^1].Estado);
    }

    [Fact]
    public async Task Preguntar_ProblemaDelProveedor_AvisoConSuMensaje()
    {
        var proveedor = new ProveedorFalso(false, RespuestaDelModelo.Fallida("falso", TipoDeProblema.SinServidor, "No se pudo conectar."));

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cumple?");

        Assert.Equal(EstadoDelMensaje.Error, conversacion.Mensajes[^1].Estado);
        Assert.Equal("No se pudo conectar.", conversacion.Mensajes[^1].Texto);
    }

    [Fact]
    public async Task Preguntar_RespuestaVacia_Aviso()
    {
        var proveedor = ProveedorFalso.Responde("   ");

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cumple?");

        Assert.Equal(AsistenteDelChat.AvisoDeRespuestaVacia, conversacion.Mensajes[^1].Texto);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Preguntar_PreguntaVacia_LanzaSinPedir(string pregunta)
    {
        var proveedor = ProveedorFalso.Responde("Hola.");

        await Assert.ThrowsAsync<ArgumentException>(() => Preguntar(proveedor, Conversacion.Nueva(proveedor), pregunta));
        Assert.Equal(0, proveedor.Pedidos);
    }

    [Fact]
    public async Task Preguntar_NormaQueSoloNombroElAbogado_Descartada()
    {
        var proveedor = ProveedorFalso.Responde("Sí, le aplica la Ley 27.705 (R002).");

        var conversacion = await Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Le aplica la Ley 27.705?");

        Assert.Equal(["Ley 27.705"], conversacion.Mensajes[^1].NoEncontrados);
    }

    [Fact]
    public async Task Preguntar_ContextoLocalAProveedorExterno_LanzaSinPedir()
    {
        var proveedor = new ProveedorFalso(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Preguntar(proveedor, Conversacion.Nueva(proveedor), "¿Cumple?"));
        Assert.Equal(0, proveedor.Pedidos);
    }

    [Fact]
    public async Task Preguntar_ConversacionDeOtroProveedor_LanzaSinPedir()
    {
        var proveedor = ProveedorFalso.Responde("Hola.");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Preguntar(proveedor, new Conversacion("Otro proveedor", []), "¿Cumple?"));
        Assert.Equal(0, proveedor.Pedidos);
    }

    [Fact]
    public void CaracteresParaLosHechos_VentanaPorDefecto_DejaLugarParaElCasoYLosResumenes()
    {
        var disponibles = AsistenteDelChat.CaracteresParaLosHechos(new Conversacion("Local", []), "¿Cumple?", Presupuesto);

        // ADR 0017, decisión 2: con 4.096 tokens quedan unos 7.000 caracteres o más para los hechos.
        Assert.InRange(disponibles, 7000, 12288);
    }

    [Fact]
    public void CaracteresParaLosHechos_VentanaMinuscula_NuncaNegativo() =>
        Assert.Equal(0, AsistenteDelChat.CaracteresParaLosHechos(new Conversacion("Local", []), "¿Cumple?", new PresupuestoDelChat(100)));

    [Fact]
    public void Instrucciones_MenosDeMilQuinientosCaracteresYSinDigitos()
    {
        Assert.True(InstruccionesDelChat.Texto.Length <= PresupuestoDelChat.MaximoDeCaracteresDeInstrucciones, $"{InstruccionesDelChat.Texto.Length} caracteres");
        // Sin números ni códigos de ejemplo: el modelo podría copiarlos y el control los descartaría.
        Assert.DoesNotContain(InstruccionesDelChat.Texto + InstruccionesDelChat.Recordatorio, char.IsDigit);
    }

    /// <summary>
    /// Si cambia el texto de las instrucciones, hay que subir InstruccionesDelChat.Version y agregar acá su huella
    /// (las respuestas de distintas versiones no son comparables).
    /// </summary>
    [Fact]
    public void Instrucciones_TextoCambiadoSinSubirLaVersion_Falla()
    {
        var huellas = new Dictionary<string, string>
        {
            ["chat-1"] = "9448B77E8E46DC8B4E5DFE6278F3DD15DF3EFB598B82C658EEDC49E250695BF4",
        };

        var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(InstruccionesDelChat.Texto + "\n" + InstruccionesDelChat.Recordatorio)));

        Assert.True(huellas.ContainsKey(InstruccionesDelChat.Version), $"Falta la huella de {InstruccionesDelChat.Version}: {huella}");
        Assert.Equal(huellas[InstruccionesDelChat.Version], huella);
    }

    private static string Serializar(PedidoAlModelo pedido) =>
        pedido.Instrucciones + "|" + pedido.VersionDeLasInstrucciones + "|" + pedido.MaximoDeTokensDeRespuesta + "|"
        + string.Join("|", pedido.Mensajes.Select(m => $"{m.Rol}:{m.Texto}"));
}
