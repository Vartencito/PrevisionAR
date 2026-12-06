namespace PrevisionAR.Motor.Haber;

/// <summary>Redondeo de importes del haber, en un solo lugar para R007 y R009.</summary>
internal static class Centavos
{
    /// <summary>
    /// Trunca a centavos. A VALIDAR (preguntas P-35 y R009-1): las cuentas de ANSES de CD-001, CD-002 y CD-004 dan
    /// truncado, ninguna redondeado.
    /// </summary>
    public static decimal Truncar(decimal importe) => Math.Round(importe, 2, MidpointRounding.ToZero);
}
