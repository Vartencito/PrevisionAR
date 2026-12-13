namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Lo que la lectura del PRPA le pasa al bloque "Haber al pago y movilidad" para completarse solo.
/// </summary>
/// <param name="Lectura">Número de lectura: cambia con cada PRPA leído, aunque los datos se repitan.</param>
/// <param name="ZonaAustral">Si la liquidación del PRPA trae la bonificación por zona austral; null si no se leyó la liquidación.</param>
/// <param name="Completado">"PC" o "PAP" si ese importe liquidado se completó con el total impreso (no se pudo controlar).</param>
/// <param name="Liquidacion">La liquidación mensual leída, para compararla con lo que calcula el programa (ADR 0027).</param>
public sealed record HaberLeidoDelPrpa(int Lectura, bool? ZonaAustral, string? Completado = null, LiquidacionLeida? Liquidacion = null)
{
    /// <summary>La cita de un importe completado con el total: no lo leyó el lector, salió de una resta.</summary>
    public const string CitaDelCompletado = "completada con el total impreso del PRPA, sin verificar";
}
