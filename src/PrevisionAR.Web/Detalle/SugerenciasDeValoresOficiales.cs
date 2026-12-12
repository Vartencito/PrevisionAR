using PrevisionAR.Motor;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;
using Control = PrevisionAR.Motor.Haber.ControlDelDetalle;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Un valor oficial que la pantalla ofrece con un botón "Usar" (ADR 0023, decisión 3), o el motivo por el que no lo
/// ofrece. Nunca entra al cálculo solo: el abogado lo acepta con un clic y puede cambiarlo después.
/// </summary>
/// <param name="Texto">Lo que se lee en pantalla ("Haber mínimo de 11/2026: $ 444.158,46 (Res. ANSES 304/2026)") o el motivo.</param>
/// <param name="Importe">El valor a usar; null cuando no hay valor (solo motivo).</param>
/// <param name="Cita">"Res. ANSES 304/2026, 11/2026", para el informe; null si no hay valor.</param>
public sealed record SugerenciaDeValor(string Texto, decimal? Importe, string? Cita)
{
    public bool TieneValor => Importe is not null;
}

/// <summary>
/// Arma las sugerencias de valores oficiales (ficha R010) para "Control del detalle". Puro: recibe la tabla y las
/// fechas; no decide qué mes corresponde a un caso (pregunta R009-2), solo ofrece los que tienen sentido.
/// </summary>
public static class SugerenciasDeValoresOficiales
{
    /// <summary>Texto cuando el programa no pudo cargar su archivo de valores (el resto de la pantalla sigue andando).</summary>
    public const string SinTabla = "El programa no pudo cargar sus valores oficiales: cargue el importe de la resolución de ANSES.";

    /// <summary>Aviso de la pregunta R009-2, siempre junto a las sugerencias del tope.</summary>
    public const string AvisoMesDelTope = "Qué mes corresponde (cese o solicitud) es una pregunta abierta al previsionalista (R009-2).";

    /// <summary>Aviso de la pregunta R009-6.</summary>
    public const string AvisoCentavosDelTope =
        "En un PRPA real ANSES topeó con 15 centavos menos que el valor publicado: con el valor oficial el promedio puede dar unos centavos más.";

    /// <summary>Texto cuando la fecha está fuera de lo que admite el programa.</summary>
    public static readonly string FueraDeRango = $"La fecha tiene que estar {FechasAdmitidas.Rango}.";

    /// <summary>Lo que dice el informe cuando el importe no es el de una sugerencia sin cambios.</summary>
    public const string CargadoPorElAbogado = "cargado por el abogado";

    /// <summary>
    /// Haber mínimo del mes de la solicitud (R007). Null si la solicitud es anterior al 01/03/2009: antes no hay tope de
    /// la PC en haberes mínimos, así que no hay nada que sugerir.
    /// </summary>
    public static SugerenciaDeValor? HaberMinimo(TablaDeValoresMensuales? tabla, DateOnly solicitud)
    {
        if (solicitud < Control.InicioTopePc)
        {
            return null;
        }

        return Sugerir(tabla, solicitud.Year, solicitud.Month, v => v.HaberMinimo, mes => $"Haber mínimo de {mes}");
    }

    /// <summary>
    /// Bases imponibles máximas que pueden servir de tope en R009: la del mes de la solicitud y, si se cargó y es de otro
    /// mes, la del cese. Ninguna va marcada como la correcta (R009-2 está abierta).
    /// </summary>
    public static IReadOnlyList<SugerenciaDeValor> Tope(TablaDeValoresMensuales? tabla, DateOnly solicitud, DateOnly? cese)
    {
        if (cese is not { } fechaDeCese || MismoMes(fechaDeCese, solicitud))
        {
            var etiqueta = cese is null ? "mes de la solicitud" : "mes del cese y de la solicitud";
            return [TopeDelMes(tabla, solicitud.Year, solicitud.Month, etiqueta)];
        }

        return
        [
            TopeDelMes(tabla, solicitud.Year, solicitud.Month, "mes de la solicitud"),
            TopeDelMes(tabla, fechaDeCese.Year, fechaDeCese.Month, "mes del cese"),
        ];
    }

    /// <summary>Base imponible máxima de un mes que elige el abogado ("Otro mes").</summary>
    public static SugerenciaDeValor TopeDeOtroMes(TablaDeValoresMensuales? tabla, int anio, int mes) =>
        TopeDelMes(tabla, anio, mes, etiqueta: null);

    /// <summary>PBU de un mes (R012, primer mes del haber al pago).</summary>
    public static SugerenciaDeValor Pbu(TablaDeValoresMensuales? tabla, int anio, int mes) =>
        Sugerir(tabla, anio, mes, v => v.Pbu, m => $"PBU de {m}");

    /// <summary>Haber mínimo de un mes cualquiera (R012).</summary>
    public static SugerenciaDeValor HaberMinimoDelMes(TablaDeValoresMensuales? tabla, int anio, int mes) =>
        Sugerir(tabla, anio, mes, v => v.HaberMinimo, m => $"Haber mínimo de {m}");

    /// <summary>Haber máximo de un mes, sin zona austral (R012).</summary>
    public static SugerenciaDeValor HaberMaximo(TablaDeValoresMensuales? tabla, int anio, int mes) =>
        Sugerir(tabla, anio, mes, v => v.HaberMaximo, m => $"Haber máximo de {m}");

    /// <summary>"Valores oficiales del programa: hasta 12/2026 (Res. ANSES 327/2026)".</summary>
    public static string Version(TablaDeValoresMensuales? tabla) =>
        tabla is null ? SinTabla : $"Valores oficiales del programa: {tabla.Version}.";

    /// <summary>
    /// Aviso cuando el abogado usó el haber mínimo de un mes y después cambió la fecha de solicitud a otro, sin tocar el
    /// importe. No se cambia solo: el valor cargado es suyo. Null si no corresponde avisar (no usó la sugerencia, la
    /// cambió a mano o el mes coincide).
    /// </summary>
    public static string? AvisoDeOtroMes(SugerenciaDeValor? usada, DateOnly? mesUsado, decimal? cargado, DateOnly solicitud) =>
        usada is { Importe: { } importe } && importe == cargado && mesUsado is { } usado && !MismoMes(usado, solicitud)
            ? $"El haber mínimo cargado es el de {Mes(usado.Year, usado.Month)}; la solicitud es de {Mes(solicitud.Year, solicitud.Month)}."
            : null;

    /// <summary>
    /// Cita del informe para un importe: la de la sugerencia si el importe es el mismo que se usó, o "cargado por el
    /// abogado" si lo escribió o lo cambió. Null si no hay importe.
    /// </summary>
    public static string? CitaDelImporte(decimal? cargado, SugerenciaDeValor? usada) =>
        cargado is null ? null
        : usada is { Importe: { } importe, Cita: { } cita } && importe == cargado ? cita
        : CargadoPorElAbogado;

    private static SugerenciaDeValor TopeDelMes(TablaDeValoresMensuales? tabla, int anio, int mes, string? etiqueta) =>
        Sugerir(tabla, anio, mes, v => v.BaseImponibleMaxima,
            m => etiqueta is null ? $"Base imponible máxima de {m}" : $"Base imponible máxima de {m}, {etiqueta}");

    private static SugerenciaDeValor Sugerir(
        TablaDeValoresMensuales? tabla, int anio, int mes, Func<ValoresDelMes, decimal> valor, Func<string, string> titulo)
    {
        if (tabla is null)
        {
            return new SugerenciaDeValor(SinTabla, null, null);
        }

        // Mientras se tipea una fecha, el año pasa por valores como 0002 o 0202: se avisa en vez de buscar, porque
        // una excepción al dibujar cortaría la sesión del abogado.
        if (anio < FechasAdmitidas.Minima.Year || anio > FechasAdmitidas.Maxima.Year)
        {
            return new SugerenciaDeValor(FueraDeRango, null, null);
        }

        var busqueda = tabla.Buscar(anio, mes);
        if (busqueda.Valores is not { } valores)
        {
            return new SugerenciaDeValor(busqueda.Motivo!, null, null);
        }

        var importe = valor(valores);
        return new SugerenciaDeValor(
            $"{titulo(valores.MesYAnio)}: {FormatoDeTexto.Pesos(importe)} ({valores.Norma})",
            importe,
            $"{valores.Norma}, {valores.MesYAnio}");
    }

    private static bool MismoMes(DateOnly a, DateOnly b) => a.Year == b.Year && a.Month == b.Month;

    private static string Mes(int anio, int mes) => $"{mes:00}/{anio}";
}
