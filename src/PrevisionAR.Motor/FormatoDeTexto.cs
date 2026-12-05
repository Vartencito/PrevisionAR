using System.Globalization;

namespace PrevisionAR.Motor;

/// <summary>
/// Formato fijo de números para las explicaciones del motor, sin depender de la configuración regional de la PC
/// (disparador "Formato de números con cultura fija" de docs/arquitectura.md).
/// </summary>
public static class FormatoDeTexto
{
    private static readonly NumberFormatInfo Argentino = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberGroupSizes = [3],
        NegativeSign = "-",
    });

    /// <summary>Importe en pesos con miles y dos decimales: "$ 1.234,56", "$ -2,55".</summary>
    public static string Pesos(decimal importe) => "$ " + importe.ToString("#,0.00", Argentino);
}
