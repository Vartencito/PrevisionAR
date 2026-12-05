namespace PrevisionAR.Motor.Haber;

/// <summary>Una prestación (PC o PAP) recalculada desde el detalle del beneficio.</summary>
/// <param name="Nombre">"PC" o "PAP".</param>
/// <param name="Meses">Meses del tramo (n + m + p).</param>
/// <param name="AniosComputables">Años computables, con la fracción mayor de 6 meses y el tope que correspondan.</param>
/// <param name="Promedio">Promedio del tramo, ponderado si hay servicios mixtos (sin redondear).</param>
/// <param name="Calculada">Prestación calculada por el programa, truncada a centavos.</param>
/// <param name="Liquidada">Lo que liquidó ANSES, si se informó.</param>
/// <param name="TopeAplicado">Si se aplicó el tope de la PC en haberes mínimos.</param>
public sealed record PrestacionRecalculada(
    string Nombre,
    int Meses,
    int AniosComputables,
    decimal Promedio,
    decimal Calculada,
    decimal? Liquidada,
    bool TopeAplicado)
{
    /// <summary>Calculada menos liquidada. Positiva: a favor del beneficiario. Nula si no se informó lo liquidado.</summary>
    public decimal? Diferencia => Liquidada is { } liquidada ? Calculada - liquidada : null;
}

/// <summary>Resultado del control del detalle del beneficio (R007).</summary>
/// <param name="FueraDeAlcance">El beneficio no se puede controlar con esta regla (por ejemplo, solicitud anterior al 01/07/2007).</param>
/// <param name="MotivoFueraDeAlcance">Por qué quedó fuera de alcance, en lenguaje claro.</param>
/// <param name="Pc">PC recalculada; nula si quedó fuera de alcance.</param>
/// <param name="Pap">PAP recalculada; nula si quedó fuera de alcance.</param>
/// <param name="Explicacion">Pasos del cálculo, cada uno con su norma.</param>
public sealed record ResultadoControlDelDetalle(
    bool FueraDeAlcance,
    string? MotivoFueraDeAlcance,
    PrestacionRecalculada? Pc,
    PrestacionRecalculada? Pap,
    IReadOnlyList<string> Explicacion)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.ControlDelDetalle;
}
