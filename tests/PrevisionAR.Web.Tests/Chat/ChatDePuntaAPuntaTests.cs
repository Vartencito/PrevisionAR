using PrevisionAR.Asistente.Chat;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Web.Chat;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>
/// ADR 0017, decisión 7: un caso ficticio calculado con el motor, el contexto armado por la Web y el control del
/// Asistente. Un número que no salió del motor no pasa; los del motor, sí.
/// </summary>
public class ChatDePuntaAPuntaTests
{
    private static async Task<MensajeDelChat> Preguntar(string respuestaDelModelo)
    {
        var caso = CasosDePrueba.ConSuperposicion();
        var actual = CasosParaElChat.DeLaPantalla(null, caso, EvaluacionDeDerecho.Evaluar(caso.ADatosDelCaso()));
        var proveedor = new ProveedorFalso(respuestaDelModelo);
        var conversacion = Conversacion.Nueva(proveedor);
        var presupuesto = new PresupuestoDelChat(4096);
        const string pregunta = "Explicá este informe";
        var contexto = ArmadoDelContexto.Armar(new PedidoDeContexto(actual, [], [], pregunta, AsistenteDelChat.CaracteresParaLosHechos(conversacion, pregunta, presupuesto)));

        var resultado = await AsistenteDelChat.Preguntar(conversacion, contexto.PreguntaParaEnviar, contexto.ParaElAsistente, proveedor, presupuesto, null, CancellationToken.None);
        return resultado.Mensajes[^1];
    }

    [Fact]
    public async Task Preguntar_NumeroQueNoSalioDelMotor_Descartada()
    {
        var respuesta = await Preguntar("[Actual] tiene 440 meses de servicios (R001).");

        Assert.Equal(EstadoDelMensaje.RespuestaDescartada, respuesta.Estado);
        Assert.Equal(["440 meses"], respuesta.NoEncontrados);
    }

    [Fact]
    public async Task Preguntar_NumerosYNormasDelMotor_Controlada()
    {
        var respuesta = await Preguntar(
            "[Actual] tiene 36 años, 7 meses y 1 día de servicios con aportes, 439 meses (R001). Tiene una superposición del 01/01/2004 al 31/12/2005. "
            + "Su edad es de 750 meses y la requerida 720: cumple los requisitos de la PBU verificados por el programa (R002, Ley 24.241).");

        Assert.Equal(EstadoDelMensaje.RespuestaControlada, respuesta.Estado);
    }
}
