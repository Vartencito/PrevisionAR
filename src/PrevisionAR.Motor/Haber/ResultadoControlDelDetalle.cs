namespace PrevisionAR.Motor.Haber;

/// <summary>Una prestación (PC o PAP) recalculada desde el detalle del beneficio.</summary>
/// <param name="Nombre">"PC" o "PAP".</param>
/// <param name="Meses">Meses del tramo (n + m + p).</param>
/// <param name="AniosDelTramo">Años del tramo con la fracción mayor de 6 meses, antes del tope de años.</param>
/// <param name="AniosComputables">Años que entran en la cuenta: los del tramo, con el tope de 35 años en la PC.</param>
/// <param name="Promedio">Promedio del tramo, ponderado si hay servicios mixtos (sin redondear).</param>
/// <param name="SinTope">1,5 % × años computables × promedio, truncado a centavos, antes del tope en haberes mínimos.</param>
/// <param name="Tope">Tope de la PC en haberes mínimos (0,208 × mínimo × años), sin truncar; nulo si no se controló.</param>
/// <param name="Calculada">Prestación calculada por el programa, truncada a centavos (con el tope, si se aplicó).</param>
/// <param name="Liquidada">Lo que liquidó ANSES, si se informó.</param>
/// <param name="TopeAplicado">Si se aplicó el tope de la PC en haberes mínimos (comparando los importes sin truncar).</param>
public sealed record PrestacionRecalculada(
    string Nombre,
    int Meses,
    int AniosDelTramo,
    int AniosComputables,
    decimal Promedio,
    decimal SinTope,
    decimal? Tope,
    decimal Calculada,
    decimal? Liquidada,
    bool TopeAplicado)
{
    /// <summary>Si se aplicó el tope de años (35 en la PC).</summary>
    public bool TopeDeAniosAplicado => AniosComputables < AniosDelTramo;

    /// <summary>Calculada menos liquidada. Positiva: a favor del beneficiario. Nula si no se informó lo liquidado.</summary>
    public decimal? Diferencia => Liquidada is { } liquidada ? Calculada - liquidada : null;

    /// <summary>
    /// La diferencia en palabras, sin signo y con su sentido ("$ 13,80 a favor del beneficiario"). Nula si no se informó
    /// lo liquidado. Es el único lugar que decide el sentido: lo usan la explicación y la pantalla.
    /// </summary>
    public string? DiferenciaEnTexto => Diferencia switch
    {
        null => null,
        > 0m => $"{FormatoDeTexto.Pesos(Diferencia.Value)} a favor del beneficiario",
        < 0m => $"{FormatoDeTexto.Pesos(-Diferencia.Value)} en contra del beneficiario",
        _ => "sin diferencia",
    };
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
