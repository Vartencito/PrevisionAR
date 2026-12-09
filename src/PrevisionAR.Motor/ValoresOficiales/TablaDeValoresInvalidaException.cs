namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>La tabla de valores mensuales está mal armada (ficha R010, criterio 5). El mensaje dice el mes y el problema.</summary>
public sealed class TablaDeValoresInvalidaException(string mensaje) : Exception(mensaje);
