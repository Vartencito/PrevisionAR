namespace PrevisionAR.Motor.Haber;

/// <summary>
/// Un mes del PRPA. El PRPA informa la remuneración original y la actualizada (no el coeficiente): para ese caso
/// se usa <see cref="DelPrpa"/>. Si el abogado tiene el coeficiente, se construye directamente.
/// </summary>
/// <param name="Anio">Año del mes (por ejemplo 2020).</param>
/// <param name="Mes">Mes, de 1 a 12.</param>
/// <param name="Remuneracion">Remuneración del mes, sin aguinaldo (Ley 24.241, art. 25).</param>
/// <param name="Coeficiente">Coeficiente de actualización que aplicó ANSES a ese mes.</param>
public sealed record RemuneracionMensual(int Anio, int Mes, decimal Remuneracion, decimal Coeficiente)
{
    /// <summary>El mes como lo escribe ANSES: "03/2020".</summary>
    public string MesYAnio => $"{Mes:00}/{Anio}";

    /// <summary>Importe actualizado tal como lo informa el PRPA. Si está, se usa tal cual en lugar de remuneración × coeficiente.</summary>
    public decimal? ActualizadaInformada { get; init; }

    /// <summary>
    /// Un mes con los dos importes del PRPA. El coeficiente se deduce (actualizada ÷ original) solo para mostrarlo;
    /// el cálculo usa la actualizada tal cual, para no arrastrar diferencias de redondeo (ficha R009, criterio 9).
    /// </summary>
    public static RemuneracionMensual DelPrpa(int anio, int mes, decimal original, decimal actualizada) =>
        new(anio, mes, original, original > 0m ? actualizada / original : 0m) { ActualizadaInformada = actualizada };
}

/// <summary>
/// Datos para calcular el promedio de las 120 remuneraciones actualizadas (R009).
/// Ficha: docs/normativa/R009-promedio-de-remuneraciones.md
/// </summary>
/// <param name="Meses">Las remuneraciones cargadas del PRPA. Un mes puede tener más de una (pluriempleo): tienen que sumar 120 meses distintos.</param>
public sealed record DatosDelPromedio(IReadOnlyList<RemuneracionMensual> Meses)
{
    /// <summary>Base imponible máxima vigente al cese (Res. SSS 3/2021, art. 4, ap. 4). Opcional: sin ella no se aplica tope.</summary>
    public decimal? Tope { get; init; }

    /// <summary>Promedio que informa ANSES. Opcional: sin él, solo se calcula.</summary>
    public decimal? PromedioAnses { get; init; }

    /// <summary>"Sumatoria de Remuneraciones" (relación de dependencia) del detalle del beneficio. Opcional.</summary>
    public decimal? SumatoriaAnses { get; init; }

    /// <summary>
    /// Períodos del "Detalle de aportes autónomos" del PRPA. Opcional: con ellos se recortan en proporción los meses
    /// simultáneos y se calcula el promedio de autónomos (ficha R022).
    /// </summary>
    public IReadOnlyList<PeriodoDeAportesAutonomos> Autonomos { get; init; } = [];

    /// <summary>Sumatoria de autónomos del detalle del beneficio, para comparar (R022). Opcional.</summary>
    public decimal? SumatoriaAutonomosAnses { get; init; }

    /// <summary>"Haber Autónomos" del detalle del beneficio, para comparar (R022). Opcional.</summary>
    public decimal? PromedioAutonomosAnses { get; init; }
}
