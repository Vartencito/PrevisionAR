namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>
/// Índice de actualización de remuneraciones de un mes, tal como lo publica el anexo de la disposición trimestral de la
/// Subsecretaría de Seguridad Social (ficha R011). Base diciembre 2001 = 100. No se redondea ni se recalcula.
/// </summary>
/// <param name="Anio">Año del mes.</param>
/// <param name="Mes">Mes, de 1 a 12.</param>
/// <param name="Indice">Valor del índice, con todos los decimales del anexo.</param>
public sealed record IndiceDelMes(int Anio, int Mes, decimal Indice)
{
    /// <summary>"11/2025".</summary>
    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>
/// Una disposición trimestral: hasta qué mes publica la serie y a quién alcanza, según su art. 1 (ficha R011).
/// </summary>
/// <param name="Norma">Cita breve ("Disp. SSSS 15/2026").</param>
/// <param name="Anexo">Código del anexo (IF-…), para buscarlo.</param>
/// <param name="Fuente">Link a la publicación oficial.</param>
/// <param name="CesesDesde">Rige para quienes cesen desde esta fecha.</param>
/// <param name="SolicitudesDesde">Rige para quienes soliciten el beneficio desde esta fecha.</param>
/// <param name="UltimoAnio">Año del último mes que publica el anexo.</param>
/// <param name="UltimoMes">Último mes que publica el anexo.</param>
public sealed record DisposicionDeIndices(
    string Norma,
    string Anexo,
    string Fuente,
    DateOnly CesesDesde,
    DateOnly SolicitudesDesde,
    int UltimoAnio,
    int UltimoMes);

/// <summary>Resultado de buscar el índice de un mes: el valor, o el motivo por el que no hay (nunca las dos cosas).</summary>
public sealed record BusquedaDeIndice(decimal? Indice, string? Motivo)
{
    /// <summary>Ficha que respalda la búsqueda.</summary>
    public string Regla { get; init; } = Reglas.ActualizacionDeRemuneraciones;
}

/// <summary>
/// Coeficiente de un mes devengado: índice del mes de adquisición ÷ índice del mes devengado, sin redondear, con los dos
/// índices para mostrarlos; o el motivo por el que no hay (ficha R011, criterio 1).
/// </summary>
public sealed record BusquedaDeCoeficiente(decimal? Coeficiente, decimal? IndiceDeAdquisicion, decimal? IndiceDelMes, string? Motivo)
{
    /// <summary>Ficha que respalda la búsqueda.</summary>
    public string Regla { get; init; } = Reglas.ActualizacionDeRemuneraciones;
}

/// <summary>La serie o sus disposiciones están mal armadas (ficha R011, criterio 9).</summary>
public sealed class SerieDeIndicesInvalidaException(string message) : Exception(message);
