namespace PrevisionAR.Asistente.Chat;

/// <summary>Para quién está armado el contexto. Un contexto Local nunca va a un proveedor externo.</summary>
public enum PrivacidadDelContexto
{
    /// <summary>Con nombres y referencias: solo para un modelo de esta PC.</summary>
    Local,

    /// <summary>Tapado por estructura (ADR 0017, decisión 3). Fase externa.</summary>
    TapadoParaEnvioExterno,
}

/// <summary>Lo que la Web le pasa al Asistente: solo texto. El Asistente no sabe qué es un caso (ADR 0017).</summary>
/// <param name="Hechos">Índice, resúmenes y detalles de casos, armados por el programa con los resultados del motor.</param>
public sealed record ContextoDelChat(string Hechos, PrivacidadDelContexto Privacidad);
