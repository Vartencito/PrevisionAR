namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>
/// Valores que fija ANSES para un mes en su resolución de movilidad (ficha R010). Importes en pesos, tal como los
/// publica la norma: no se recalculan.
/// </summary>
/// <param name="Anio">Año del mes.</param>
/// <param name="Mes">Mes, de 1 a 12.</param>
/// <param name="MovilidadPorcentaje">Movilidad del mes en porcentaje (2,17 = 2,17 %). La usa R013 para el haber mes a mes y el control de la carga (R010, criterio 7).</param>
/// <param name="HaberMinimo">Haber mínimo garantizado (Ley 24.241, art. 125).</param>
/// <param name="HaberMaximo">Haber máximo.</param>
/// <param name="Pbu">Prestación básica universal.</param>
/// <param name="BaseImponibleMinima">Base imponible mínima (art. 9), desde el período devengado de ese mes.</param>
/// <param name="BaseImponibleMaxima">Base imponible máxima (art. 9), desde el período devengado de ese mes.</param>
/// <param name="Norma">Cita breve de la resolución ("Res. ANSES 304/2026").</param>
/// <param name="Fuente">Link a la publicación oficial.</param>
public sealed record ValoresDelMes(
    int Anio,
    int Mes,
    decimal MovilidadPorcentaje,
    decimal HaberMinimo,
    decimal HaberMaximo,
    decimal Pbu,
    decimal BaseImponibleMinima,
    decimal BaseImponibleMaxima,
    string Norma,
    string Fuente)
{
    /// <summary>"11/2026".</summary>
    public string MesYAnio => FormatoDeMes(Anio, Mes);

    internal static string FormatoDeMes(int anio, int mes) => $"{mes:00}/{anio}";
}
