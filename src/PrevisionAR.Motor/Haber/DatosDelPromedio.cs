namespace PrevisionAR.Motor.Haber;

/// <summary>Un mes del PRPA: remuneración y coeficiente de actualización tal como los informa ANSES.</summary>
/// <param name="Anio">Año del mes (por ejemplo 2020).</param>
/// <param name="Mes">Mes, de 1 a 12.</param>
/// <param name="Remuneracion">Remuneración del mes, sin aguinaldo (Ley 24.241, art. 25).</param>
/// <param name="Coeficiente">Coeficiente de actualización que aplicó ANSES a ese mes.</param>
public sealed record RemuneracionMensual(int Anio, int Mes, decimal Remuneracion, decimal Coeficiente)
{
    /// <summary>El mes como lo escribe ANSES: "03/2020".</summary>
    public string MesYAnio => $"{Mes:00}/{Anio}";
}

/// <summary>
/// Datos para calcular el promedio de las 120 remuneraciones actualizadas (R009).
/// Ficha: docs/normativa/R009-promedio-de-remuneraciones.md
/// </summary>
/// <param name="Meses">Los meses cargados del PRPA. Tienen que ser 120, sin repetir.</param>
public sealed record DatosDelPromedio(IReadOnlyList<RemuneracionMensual> Meses)
{
    /// <summary>Base imponible máxima vigente al cese (Res. SSS 6/2009, art. 14). Opcional: sin ella no se aplica tope.</summary>
    public decimal? Tope { get; init; }

    /// <summary>Promedio que informa ANSES. Opcional: sin él, solo se calcula.</summary>
    public decimal? PromedioAnses { get; init; }
}
