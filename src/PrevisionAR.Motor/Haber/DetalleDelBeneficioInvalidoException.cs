namespace PrevisionAR.Motor.Haber;

/// <summary>Los datos cargados del detalle del beneficio no permiten recalcular (meses fuera de rango, promedio faltante).</summary>
public sealed class DetalleDelBeneficioInvalidoException(string mensaje) : Exception(mensaje);
