using System.Globalization;

namespace PrevisionAR.Motor.Modelo;

/// <summary>
/// Rango de fechas que acepta el motor: del 01/01/1900 al 31/12/2100.
/// </summary>
/// <remarks>
/// Es una validación de datos, no una regla previsional. Fuera de este rango no hay casos reales, y una fecha
/// extrema (un 31/12/9999 tipeado de más, un año con un dígito de menos) es casi seguro un error de carga. Además, el
/// cómputo recorre el calendario mes a mes: con el último día que admite .NET se pasaría de rango y fallaría sin un
/// mensaje útil. Con este límite el error es claro y la pantalla lo muestra como cualquier otro dato inválido.
/// </remarks>
public static class FechasAdmitidas
{
    /// <summary>Primer día admitido.</summary>
    public static readonly DateOnly Minima = new(1900, 1, 1);

    /// <summary>Último día admitido.</summary>
    public static readonly DateOnly Maxima = new(2100, 12, 31);

    /// <summary>El rango, para los mensajes de error ("entre el 01/01/1900 y el 31/12/2100").</summary>
    public static readonly string Rango =
        $"entre el {Formatear(Minima)} y el {Formatear(Maxima)}";

    /// <summary>Si la fecha está dentro del rango admitido (inclusive).</summary>
    public static bool Contiene(DateOnly fecha) => fecha >= Minima && fecha <= Maxima;

    // Formato fijo, sin depender de la configuración regional de la PC.
    private static string Formatear(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
