using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Evidencia;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Chat;

/// <summary>
/// Conversa con el modelo y controla cada respuesta (ADR 0017). No sabe qué es un caso: recibe los hechos como texto.
/// La respuesta solo se devuelve para mostrarla; nunca vuelve al caso ni al motor.
/// </summary>
public static class AsistenteDelChat
{
    public const string AvisoDeRecorte = "El pedido no entró en la memoria del modelo y la respuesta no es confiable. Baje la cantidad de casos marcados o haga una pregunta más corta.";

    public const string AvisoDeRespuestaVacia = "El modelo no devolvió ninguna respuesta. Pruebe de nuevo.";

    /// <summary>
    /// Puro: mismos datos → mismo pedido. Instrucciones; turnos anteriores que pasaron el control y entran en el 20 %
    /// de la ventana, del más nuevo al más viejo; y un último mensaje con los hechos, el recordatorio y la pregunta.
    /// Los hechos van al final (no en las instrucciones) porque se vuelven a armar en cada pregunta.
    /// </summary>
    public static PedidoAlModelo ArmarPedido(Conversacion conversacion, string pregunta, ContextoDelChat contexto, PresupuestoDelChat presupuesto)
    {
        ArgumentNullException.ThrowIfNull(conversacion);
        ArgumentNullException.ThrowIfNull(pregunta);
        ArgumentNullException.ThrowIfNull(contexto);
        ArgumentNullException.ThrowIfNull(presupuesto);

        var mensajes = new List<MensajeAlModelo>(TurnosAnteriores(conversacion, presupuesto))
        {
            new(RolDelMensaje.Abogado, UltimoMensaje(contexto.Hechos, pregunta)),
        };
        return new PedidoAlModelo(InstruccionesDelChat.Texto, mensajes, InstruccionesDelChat.Version, PresupuestoDelChat.TokensDeRespuesta);
    }

    /// <summary>
    /// Cuánto lugar queda para los hechos con esta conversación y esta pregunta. La Web lo usa para armar el contexto
    /// sin pasarse.
    /// </summary>
    public static int CaracteresParaLosHechos(Conversacion conversacion, string pregunta, PresupuestoDelChat presupuesto)
    {
        ArgumentNullException.ThrowIfNull(conversacion);
        ArgumentNullException.ThrowIfNull(pregunta);
        ArgumentNullException.ThrowIfNull(presupuesto);
        var anteriores = TurnosAnteriores(conversacion, presupuesto).Sum(m => m.Texto.Length);
        return presupuesto.CaracteresParaElContexto(anteriores, pregunta.Length);
    }

    /// <summary>
    /// Pide, controla la respuesta y devuelve la conversación con la pregunta y la respuesta (o el aviso).
    /// Un contexto Local nunca va a un proveedor externo, y una conversación no cambia de proveedor: los dos casos
    /// son errores de programación y lanzan.
    /// </summary>
    public static async Task<Conversacion> Preguntar(
        Conversacion conversacion,
        string pregunta,
        ContextoDelChat contexto,
        IProveedorDeIA proveedor,
        PresupuestoDelChat presupuesto,
        PermisoDeEnvio? permiso,
        CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(conversacion);
        ArgumentNullException.ThrowIfNull(contexto);
        ArgumentNullException.ThrowIfNull(proveedor);
        ArgumentException.ThrowIfNullOrWhiteSpace(pregunta);
        if (proveedor.EsExterno && contexto.Privacidad == PrivacidadDelContexto.Local)
        {
            throw new InvalidOperationException("Un contexto sin tapar no puede ir a un proveedor externo.");
        }

        if (!string.Equals(conversacion.DescripcionDelProveedor, proveedor.Descripcion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("La conversación es de otro proveedor: empiece una conversación nueva.");
        }

        var pedido = ArmarPedido(conversacion, pregunta, contexto, presupuesto);
        var respuesta = await proveedor.Pedir(pedido, permiso, cancelacion).ConfigureAwait(false);

        var preguntaDelAbogado = new MensajeDelChat(RolDelMensaje.Abogado, pregunta, EstadoDelMensaje.Pregunta, [], null);
        var resultado = Evaluar(respuesta, contexto.Hechos, pregunta, presupuesto);
        return conversacion with { Mensajes = [.. conversacion.Mensajes, preguntaDelAbogado, resultado] };
    }

    private static MensajeDelChat Evaluar(RespuestaDelModelo respuesta, string hechos, string pregunta, PresupuestoDelChat presupuesto)
    {
        if (respuesta.Problema is { } problema)
        {
            return Aviso(problema.Mensaje, respuesta.Modelo);
        }

        if (presupuesto.FueRecortado(respuesta.TokensDelPedido))
        {
            return Aviso(AvisoDeRecorte, respuesta.Modelo);
        }

        if (string.IsNullOrWhiteSpace(respuesta.Texto))
        {
            return Aviso(AvisoDeRespuestaVacia, respuesta.Modelo);
        }

        // Se controla contra lo que el programa armó en este pedido, no contra respuestas anteriores: esas se
        // controlaron con los datos de su momento, que pueden haber cambiado. Las normas, solo contra los hechos:
        // que el abogado pregunte por una ley no la vuelve un resultado del programa.
        var control = ControlDeLaRespuesta.Controlar(respuesta.Texto, hechos, pregunta);
        return control.Aprobada
            ? new MensajeDelChat(RolDelMensaje.Asistente, respuesta.Texto.Trim(), EstadoDelMensaje.RespuestaControlada, [], respuesta.Modelo)
            : new MensajeDelChat(RolDelMensaje.Asistente, string.Empty, EstadoDelMensaje.RespuestaDescartada, control.NoEncontrados, respuesta.Modelo);
    }

    private static MensajeDelChat Aviso(string texto, string modelo) =>
        new(RolDelMensaje.Asistente, texto, EstadoDelMensaje.Error, [], modelo);

    private static string UltimoMensaje(string hechos, string pregunta) =>
        string.Join('\n', "HECHOS:", hechos, string.Empty, InstruccionesDelChat.Recordatorio, string.Empty, "PREGUNTA: " + pregunta);

    /// <summary>
    /// Pares pregunta-respuesta cuya respuesta pasó el control, del más nuevo al más viejo mientras entren en el 20 %
    /// de la ventana, devueltos en orden cronológico. Una pregunta cuya respuesta se descartó o falló no se reenvía.
    /// </summary>
    private static List<MensajeAlModelo> TurnosAnteriores(Conversacion conversacion, PresupuestoDelChat presupuesto)
    {
        var pares = new List<(MensajeDelChat Pregunta, MensajeDelChat Respuesta)>();
        for (var i = 0; i + 1 < conversacion.Mensajes.Count; i++)
        {
            var actual = conversacion.Mensajes[i];
            var siguiente = conversacion.Mensajes[i + 1];
            if (actual.Estado == EstadoDelMensaje.Pregunta && siguiente.Estado == EstadoDelMensaje.RespuestaControlada)
            {
                pares.Add((actual, siguiente));
                i++;
            }
        }

        var elegidos = new List<(MensajeDelChat Pregunta, MensajeDelChat Respuesta)>();
        var usado = 0;
        for (var i = pares.Count - 1; i >= 0; i--)
        {
            var largo = pares[i].Pregunta.Texto.Length + pares[i].Respuesta.Texto.Length;
            if (usado + largo > presupuesto.CaracteresParaLaConversacion)
            {
                break;
            }

            usado += largo;
            elegidos.Insert(0, pares[i]);
        }

        return [.. elegidos.SelectMany(p => new[]
        {
            new MensajeAlModelo(RolDelMensaje.Abogado, p.Pregunta.Texto),
            new MensajeAlModelo(RolDelMensaje.Asistente, p.Respuesta.Texto),
        })];
    }
}
