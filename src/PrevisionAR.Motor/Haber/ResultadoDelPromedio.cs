namespace PrevisionAR.Motor.Haber;

/// <summary>Un mes ya actualizado. Con pluriempleo, el mes junta todas sus remuneraciones (Decreto 679/95, art. 24, ap. 3).</summary>
/// <param name="Mes">El mes tal como se cargó; con más de una remuneración, la suma de las originales y de las actualizadas.</param>
/// <param name="Actualizada">El importe actualizado del PRPA, o remuneración × coeficiente, sin redondear (con pluriempleo, la suma del mes).</param>
/// <param name="Computada">Lo que entra en el promedio: la actualizada, el tope si la supera o la parte de dependencia después del recorte de R022.</param>
/// <param name="TopeAplicado">Si se tomó el tope en lugar de la actualizada.</param>
public sealed record MesActualizado(RemuneracionMensual Mes, decimal Actualizada, decimal Computada, bool TopeAplicado)
{
    /// <summary>Las remuneraciones del mes tal como se cargaron: más de una es pluriempleo (ficha R009, criterio 11).</summary>
    public IReadOnlyList<RemuneracionMensual> Lineas { get; init; } = [Mes];

    /// <summary>Renta de autónomo del mes, si es un mes simultáneo (ficha R022).</summary>
    public decimal? Renta { get; init; }

    /// <summary>La renta que entra en la sumatoria de autónomos, después del recorte (R022).</summary>
    public decimal? RentaComputada { get; init; }

    /// <summary>Si la remuneración y la renta se recortaron en proporción (Decreto 679/95, art. 24, ap. 5 c).</summary>
    public bool RecorteSimultaneo { get; init; }

    /// <summary>Si superaba el tope pero es anterior a 02/1994, que no tiene tope (criterio 13).</summary>
    public bool ExentoDelTope { get; init; }
}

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

    /// <summary>Lado de autónomos (ficha R022): suma y promedio de las rentas. Nulo si no se cargaron períodos o hay problemas.</summary>
    public ResultadoDeAutonomos? Autonomos { get; init; }

    /// <summary>"Sumatoria de Remuneraciones" de ANSES, si se informó.</summary>
    public decimal? SumatoriaAnses { get; init; }

    /// <summary>
    /// Suma de las 120 remuneraciones computadas (después del tope), sin truncar. Nula si no se calculó.
    /// A VALIDAR (cuelga de R009-2): se supone que la sumatoria de ANSES también es posterior al tope.
    /// </summary>
    public decimal? Suma => Promedio is null ? null : Detalle.Sum(m => m.Computada);

    /// <summary>
    /// Suma del programa, truncada a centavos, menos la sumatoria de ANSES. Nula si falta alguna.
    /// A VALIDAR: ANSES imprime la sumatoria con 4 decimales pero los dos últimos en cero (en CD-001 imprime
    /// ",6400" cuando la suma exacta termina en ",6447"), así que se compara al centavo.
    /// </summary>
    public decimal? DiferenciaDeSuma => Suma is { } s && SumatoriaAnses is { } a ? Centavos.Truncar(s) - a : null;

    /// <summary>
    /// La comparación de la suma con ANSES en una frase. Si la suma coincide y el promedio no, el problema está en la división;
    /// si la suma no coincide, hay un mes mal cargado (ficha R009, criterio 10).
    /// </summary>
    public string? ComparacionDeSuma => DiferenciaDeSuma switch
    {
        null => null,
        0m when Diferencia is not (null or 0m) => "La suma coincide con la sumatoria de ANSES: la diferencia del promedio está en la división o el truncado.",
        0m => "La suma coincide con la sumatoria de ANSES.",
        { } d => $"Sumatoria de ANSES: {FormatoDeTexto.Pesos(SumatoriaAnses!.Value)}. Diferencia de la suma: {ConSigno(d)} " +
                 "(programa menos ANSES): revise los meses cargados.",
    };

    /// <summary>
    /// La comparación con ANSES en una frase, con el signo explícito ("+$ 0,01": el programa da más que ANSES).
    /// Nula si falta alguno de los dos promedios. La usan la explicación y la pantalla.
    /// </summary>
    public string? ComparacionConAnses => Diferencia switch
    {
        null => null,
        0m => "Coincide al centavo con ANSES.",
        { } d => $"Promedio de ANSES: {FormatoDeTexto.Pesos(PromedioAnses!.Value)}. " +
                 $"Diferencia: {ConSigno(d)} (programa menos ANSES).",
    };

    private static string ConSigno(decimal d) => $"{(d > 0m ? "+" : "−")}{FormatoDeTexto.Pesos(Math.Abs(d))}";
}
