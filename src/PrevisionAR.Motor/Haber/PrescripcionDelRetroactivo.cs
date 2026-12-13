using System.Diagnostics;
using PrevisionAR.Motor.Modelo;

namespace PrevisionAR.Motor.Haber;

/// <summary>Qué hacer con el mes que contiene el límite de la prescripción (R018). Lo elige el abogado (A VALIDAR, REA-25).</summary>
public enum MesDeCorteDeLaPrescripcion
{
    /// <summary>Se cobra entero.</summary>
    Completo,

    /// <summary>Se cobra por (31 − día del límite) ÷ 30, como el primer mes de R015.</summary>
    Proporcional,
}

/// <summary>Datos de la prescripción: la fecha del reclamo administrativo y el mes de corte (ficha R018).</summary>
public sealed record DatosDePrescripcion(DateOnly FechaDelReclamo, MesDeCorteDeLaPrescripcion MesDeCorte);

/// <summary>El límite de la prescripción y qué parte de cada mes se cobra. R015 y R017 lo usan.</summary>
/// <param name="Limite">Primer día que se cobra: fecha del reclamo − 2 años (enunciado 1).</param>
public sealed record ResultadoDePrescripcion(DateOnly FechaDelReclamo, DateOnly Limite, MesDeCorteDeLaPrescripcion MesDeCorte)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.PrescripcionDelRetroactivo;

    /// <summary>
    /// Días de 30 que se cobran del mes: null = completo; 0 a 30 = mes prescripto (0) o mes de corte proporcional
    /// (31 − día del límite: con límite el 31 da 0, como el primer mes de R015) (enunciado 2).
    /// </summary>
    public int? DiasExigibles(int anio, int mes)
    {
        if (MesPrescripto(anio, mes))
        {
            return 0;
        }

        var primero = new DateOnly(anio, mes, 1);

        if (primero >= Limite)
        {
            return null;
        }

        return MesDeCorte switch
        {
            MesDeCorteDeLaPrescripcion.Completo => null,
            MesDeCorteDeLaPrescripcion.Proporcional => DiferenciasDeHaberes.DiasDelProporcional(Limite),
            _ => throw new UnreachableException($"Mes de corte sin tratar: {MesDeCorte}."),
        };
    }

    /// <summary>El mes termina antes del límite: queda entero afuera (criterio 1). El mes de corte nunca lo está.</summary>
    public bool MesPrescripto(int anio, int mes) => new DateOnly(anio, mes, 1).AddMonths(1).AddDays(-1) < Limite;

    /// <summary>Un aguinaldo prescribe entero si su día de devengamiento es anterior al límite (enunciado 4).</summary>
    public bool AguinaldoPrescripto(DateOnly devengado) => devengado < Limite;

    /// <summary>Puntos A VALIDAR que el informe muestra.</summary>
    public IReadOnlyList<string> AValidar =>
    [
        "Prescripción contada dos años hacia atrás desde el reclamo administrativo, como la práctica judicial (pregunta REA-25).",
        MesDeCorte == MesDeCorteDeLaPrescripcion.Completo
            ? "El mes que contiene el límite se cobra entero (pregunta REA-25)."
            : "El mes que contiene el límite se cobra proporcional, con un mes de 30 días (pregunta REA-25).",
        "Un aguinaldo prescribe entero si su último día de junio o diciembre es anterior al límite (pregunta REA-25).",
    ];
}

/// <summary>Los datos no permiten calcular la prescripción (criterio 5).</summary>
public sealed class DatosDePrescripcionInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R018 — Prescripción de las diferencias (Ley 18.037, art. 82): se cobra lo devengado desde dos años antes del reclamo.
/// Ficha: docs/normativa/R018-prescripcion-del-retroactivo.md
/// </summary>
public static class PrescripcionDelRetroactivo
{
    /// <summary>Años hacia atrás desde el reclamo (Ley 18.037, art. 82).</summary>
    public const int Anios = 2;

    public static ResultadoDePrescripcion Calcular(DatosDePrescripcion datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.FechaDelReclamo > FechasAdmitidas.Maxima || datos.FechaDelReclamo.AddYears(-Anios) < FechasAdmitidas.Minima)
        {
            throw new DatosDePrescripcionInvalidosException($"La fecha del reclamo tiene que estar {FechasAdmitidas.Rango}.");
        }

        // AddYears pasa el 29/02 al 28/02 (enunciado 1).
        return new ResultadoDePrescripcion(datos.FechaDelReclamo, datos.FechaDelReclamo.AddYears(-Anios), datos.MesDeCorte);
    }
}
