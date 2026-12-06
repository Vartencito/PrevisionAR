namespace PrevisionAR.Motor.Haber;

/// <summary>Un mes ya actualizado.</summary>
/// <param name="Mes">El mes tal como se cargó.</param>
/// <param name="Actualizada">Remuneración × coeficiente, sin redondear.</param>
/// <param name="Computada">Lo que entra en el promedio: la actualizada, o el tope si la supera.</param>
/// <param name="TopeAplicado">Si se tomó el tope en lugar de la actualizada.</param>
public sealed record MesActualizado(RemuneracionMensual Mes, decimal Actualizada, decimal Computada, bool TopeAplicado);

/// <summary>Resultado del promedio de las 120 remuneraciones actualizadas (R009).</summary>
/// <param name="Promedio">Promedio truncado a centavos; nulo si hay problemas en los datos.</param>
/// <param name="PromedioAnses">El promedio de ANSES, si se informó.</param>
/// <param name="Detalle">Cada mes actualizado, en orden cronológico; vacío si hay problemas.</param>
/// <param name="Problemas">Qué impide calcular, en lenguaje claro. Vacío si se calculó.</param>
/// <param name="Explicacion">Pasos del cálculo, cada uno con su norma.</param>
public sealed record ResultadoDelPromedio(
    decimal? Promedio,
    decimal? PromedioAnses,
    IReadOnlyList<MesActualizado> Detalle,
    IReadOnlyList<string> Problemas,
    IReadOnlyList<string> Explicacion)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.PromedioDeRemuneraciones;

    /// <summary>Promedio del programa menos el de ANSES. Nula si falta alguno de los dos.</summary>
    public decimal? Diferencia => Promedio is { } p && PromedioAnses is { } a ? p - a : null;

    /// <summary>Si el promedio del programa es igual al de ANSES, al centavo.</summary>
    public bool CoincideConAnses => Diferencia == 0m;

    /// <summary>
    /// La comparación con ANSES en una frase, con el signo explícito ("+$ 0,01": el programa da más que ANSES).
    /// Nula si falta alguno de los dos promedios. La usan la explicación y la pantalla.
    /// </summary>
    public string? ComparacionConAnses => Diferencia switch
    {
        null => null,
        0m => "Coincide al centavo con ANSES.",
        { } d => $"Promedio de ANSES: {FormatoDeTexto.Pesos(PromedioAnses!.Value)}. " +
                 $"Diferencia: {(d > 0m ? "+" : "−")}{FormatoDeTexto.Pesos(Math.Abs(d))} (programa menos ANSES).",
    };
}
