namespace PrevisionAR.Motor.Requisitos;

/// <summary>
/// Los datos de la persona o la fecha de cálculo no permiten verificar requisitos (por ejemplo, nacimiento posterior a
/// la fecha de cálculo, o una fecha fuera de <see cref="Modelo.FechasAdmitidas"/>). El mensaje no lleva datos personales:
/// lo anota el registro de actividad.
/// </summary>
public sealed class DatosPersonalesInvalidosException(string mensaje) : Exception(mensaje);
