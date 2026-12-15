namespace PrevisionAR.Motor.Haber;

/// <summary>Años y meses tal como los informa el detalle del beneficio de ANSES.</summary>
public readonly record struct AniosYMeses(int Anios, int Meses)
{
    public static AniosYMeses Cero { get; } = new(0, 0);

    public int TotalMeses => (Anios * Computo.ConvencionDeComputo.MesesPorAnio) + Meses;
}

/// <summary>
/// "Tiempo tomado para el cálculo" de un tramo (antes o después del 7/94), separado por clase de servicio.
/// Los simultáneos cuentan una sola vez en el tiempo (ficha R007, enunciado 1). A VALIDAR: Ley 18.037, art. 16,
/// en forma supletoria (no se computa más tiempo que el calendario).
/// </summary>
/// <param name="Dependencia">Meses solo en relación de dependencia (n).</param>
/// <param name="Autonomos">Meses solo como autónomo (m).</param>
/// <param name="Simultaneos">Meses en las dos clases a la vez (p).</param>
public sealed record TiempoDelDetalle(AniosYMeses Dependencia, AniosYMeses Autonomos, AniosYMeses Simultaneos)
{
    public static TiempoDelDetalle Vacio { get; } = new(AniosYMeses.Cero, AniosYMeses.Cero, AniosYMeses.Cero);

    public int TotalMeses => Dependencia.TotalMeses + Autonomos.TotalMeses + Simultaneos.TotalMeses;
}

/// <summary>
/// Datos del "detalle del beneficio" de ANSES que usa R007 para recalcular la PC y la PAP.
/// Ficha: docs/normativa/R007-control-detalle-del-beneficio.md
/// </summary>
/// <param name="FechaDeSolicitud">Fecha de solicitud del beneficio.</param>
/// <param name="HastaJunio1994">Tiempo tomado antes del 7/94 (PC).</param>
/// <param name="DesdeJulio1994">Tiempo tomado desde el 7/94 (PAP).</param>
/// <param name="PromedioDependencia">"Haber Rel. Dep." del detalle: promedio de remuneraciones.</param>
/// <param name="PromedioAutonomos">"Haber Autónomos" del detalle: promedio de rentas.</param>
public sealed record DetalleDelBeneficio(
    DateOnly FechaDeSolicitud,
    TiempoDelDetalle HastaJunio1994,
    TiempoDelDetalle DesdeJulio1994,
    decimal? PromedioDependencia,
    decimal? PromedioAutonomos)
{
    /// <summary>PC liquidada por ANSES. Opcional: sin ella, solo se calcula.</summary>
    public decimal? PcLiquidada { get; init; }

    /// <summary>PAP liquidada por ANSES. Opcional: sin ella, solo se calcula.</summary>
    public decimal? PapLiquidada { get; init; }

    /// <summary>Haber mínimo vigente a la solicitud. Opcional: sin él, no se controla el tope de la PC.</summary>
    public decimal? HaberMinimo { get; init; }

    /// <summary>
    /// "Sumatoria de Remuneraciones" de relación de dependencia del detalle. Opcional: con ella, el promedio se recalcula
    /// redondeado a centavos (el detalle lo imprime truncado). Ficha R007, criterio 13.
    /// </summary>
    public decimal? SumatoriaDependencia { get; init; }

    /// <summary>"Sumatoria de Remuneraciones" de autónomos del detalle. Opcional, igual que la de dependencia.</summary>
    public decimal? SumatoriaAutonomos { get; init; }
}
