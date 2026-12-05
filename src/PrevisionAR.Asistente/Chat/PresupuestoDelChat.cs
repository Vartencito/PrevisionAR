namespace PrevisionAR.Asistente.Chat;

/// <summary>
/// Reparto fijo de la ventana del modelo (ADR 0017, decisión 2). Puro.
/// Se estima del lado seguro, 1 token cada 3 caracteres (en español suele ser 1 cada 3,5 a 4), porque si el pedido no
/// entra, Ollama recorta el comienzo sin avisar.
/// </summary>
/// <param name="VentanaEnTokens">La configurada por el abogado; por defecto 4.096.</param>
public sealed record PresupuestoDelChat(int VentanaEnTokens)
{
    public const int CaracteresPorToken = 3;

    /// <summary>"max_tokens" de la respuesta.</summary>
    public const int TokensDeRespuesta = 512;

    /// <summary>Tope de las instrucciones fijas (un test lo controla).</summary>
    public const int MaximoDeCaracteresDeInstrucciones = 1500;

    /// <summary>Lugar fijo para los rótulos del último mensaje ("HECHOS:", "PREGUNTA:") y los saltos de renglón.</summary>
    private const int CaracteresDeRotulos = 100;

    /// <summary>Si el servidor informa que el pedido ocupó al menos el 95 % de la ventana, se considera recortado.</summary>
    public const int PorcentajeDeRecorte = 95;

    public int CaracteresTotales => VentanaEnTokens * CaracteresPorToken;

    /// <summary>Hasta el 20 % de la ventana para los turnos anteriores (los más nuevos que entren).</summary>
    public int CaracteresParaLaConversacion => CaracteresTotales / 5;

    /// <summary>
    /// Lo que queda para los hechos: la ventana menos la respuesta, las instrucciones, el recordatorio, la pregunta
    /// y los turnos anteriores que se van a reenviar. Nunca negativo.
    /// </summary>
    public int CaracteresParaElContexto(int caracteresDeLaConversacionAnterior, int caracteresDeLaPregunta)
    {
        var ocupado = (TokensDeRespuesta * CaracteresPorToken)
            + InstruccionesDelChat.Texto.Length
            + InstruccionesDelChat.Recordatorio.Length
            + CaracteresDeRotulos
            + caracteresDeLaConversacionAnterior
            + caracteresDeLaPregunta;
        return Math.Max(0, CaracteresTotales - ocupado);
    }

    /// <summary>Verdadero si "usage.prompt_tokens" indica que el pedido no entró entero.</summary>
    public bool FueRecortado(int? tokensDelPedido) =>
        tokensDelPedido is { } tokens && (long)tokens * 100 >= (long)VentanaEnTokens * PorcentajeDeRecorte;
}
