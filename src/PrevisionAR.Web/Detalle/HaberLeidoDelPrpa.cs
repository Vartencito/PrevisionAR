namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Lo que la lectura del PRPA le pasa al bloque "Haber al pago y movilidad" para completarse solo.
/// </summary>
/// <param name="Lectura">Número de lectura: cambia con cada PRPA leído, aunque los datos se repitan.</param>
/// <param name="ZonaAustral">Si la liquidación del PRPA trae la bonificación por zona austral; null si no se leyó la liquidación.</param>
public sealed record HaberLeidoDelPrpa(int Lectura, bool? ZonaAustral);
