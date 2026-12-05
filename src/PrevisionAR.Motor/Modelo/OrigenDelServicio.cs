namespace PrevisionAR.Motor.Modelo;

/// <summary>
/// De dónde sale el reconocimiento de un período (ADR 0008, issue #40).
/// Cada regla filtra los orígenes que su ficha permite; R004 sumará los de moratoria.
/// </summary>
public enum OrigenDelServicio
{
    /// <summary>Servicios con aportes (Decreto 679/95, art. 2). Lo computa R001.</summary>
    ConAportes,

    /// <summary>Servicios sin aportes: no suman para la PBU (Ley 24.241, art. 19 inc. c).</summary>
    SinAportes,
}
