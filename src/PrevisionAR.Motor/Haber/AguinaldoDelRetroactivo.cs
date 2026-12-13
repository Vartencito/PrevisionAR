using System.Diagnostics;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>Sobre qué haber se calcula el aguinaldo (R017). Lo elige el abogado (A VALIDAR, REA-19).</summary>
public enum BaseDelAguinaldo
{
    /// <summary>El haber de junio o de diciembre (lectura literal del art. 31 de la Ley 24.241).</summary>
    HaberDelMesDePago,

    /// <summary>El mayor haber del semestre, como la Ley 23.041 para trabajadores.</summary>
    MayorHaberDelSemestre,
}

/// <summary>Cómo se mide el semestre del alta (R017). Lo elige el abogado (A VALIDAR, REA-20).</summary>
public enum ProporcionalDelAguinaldo
{
    /// <summary>Meses de 30 días, como el primer mes de R015: (31 − día) + 30 por mes siguiente, sobre 180.</summary>
    MesesDe30Dias,

    /// <summary>Días corridos desde la solicitud hasta el fin del semestre, sobre los días del semestre.</summary>
    DiasCorridos,
}

/// <summary>Un mes del cuadro de diferencias: lo que se cobró y lo que se reclama (R015).</summary>
public sealed record MesDelAguinaldo(int Anio, int Mes, decimal Percibido, decimal Reclamado);

/// <summary>Datos del aguinaldo. Los criterios los elige el abogado; nada viene supuesto (ficha R017).</summary>
/// <param name="Solicitud">Fecha desde la que se devenga el haber: define el proporcional del semestre del alta.</param>
/// <param name="PorcentajeDeObraSocial">El mismo de R015, como fracción (6 % = 0,06); null si no se descuenta.</param>
public sealed record DatosDelAguinaldo(
    IReadOnlyList<MesDelAguinaldo> Meses, DateOnly Solicitud, BaseDelAguinaldo Base, ProporcionalDelAguinaldo Proporcional,
    decimal? PorcentajeDeObraSocial)
{
    /// <summary>Prescripción que eligió el abogado (R018): un aguinaldo prescripto queda con neto 0.</summary>
    public ResultadoDePrescripcion? Prescripcion { get; init; }
}

/// <summary>El aguinaldo de un semestre (enunciado 1 a 6).</summary>
/// <param name="Mes">Mes de pago: 6 o 12.</param>
/// <param name="DiasConDerecho">Numerador de la fracción del semestre (igual al denominador si va completo).</param>
/// <param name="DiasDelSemestre">Denominador: 180 con meses de 30, los días reales con días corridos, 1 si va completo.</param>
/// <param name="Prescripto">Prescripto por R018: el neto queda en 0.</param>
public sealed record AguinaldoDelSemestre(
    int Anio, int Mes, decimal BasePercibida, decimal BaseReclamada, int DiasConDerecho, int DiasDelSemestre,
    decimal Percibido, decimal Reclamado, decimal Diferencia, decimal ObraSocial, decimal Neto, bool Prescripto)
{
    /// <summary>"completo", "176/180" o "177/181".</summary>
    public string Fraccion => DiasConDerecho == DiasDelSemestre ? "completo" : $"{DiasConDerecho}/{DiasDelSemestre}";

    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);

    /// <summary>Día en que se devenga: el último de junio o de diciembre (para R016 y R018).</summary>
    public DateOnly Devengado => new(Anio, Mes, Mes == 6 ? 30 : 31);

    /// <summary>Lo que la prescripción (R018) le quitó: el neto que habría tenido.</summary>
    public decimal NetoPrescripto { get; init; }
}

/// <summary>Resultado: un aguinaldo por semestre con su mes de pago en el cuadro, y la suma de los netos.</summary>
public sealed record ResultadoDelAguinaldo(
    IReadOnlyList<AguinaldoDelSemestre> Semestres, BaseDelAguinaldo Base, ProporcionalDelAguinaldo Proporcional, decimal Total,
    IReadOnlyList<string> AValidar)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.AguinaldoDelRetroactivo;

    /// <summary>Suma de lo que quedó afuera por la prescripción (R018, enunciado 5).</summary>
    public decimal Prescripto => Semestres.Sum(s => s.NetoPrescripto);
}

/// <summary>Los datos no permiten calcular el aguinaldo (criterio 6).</summary>
public sealed class DatosDelAguinaldoInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R017 — Aguinaldo (prestación anual complementaria, Ley 24.241, art. 31): 50 % de la base por semestre, proporcional en
/// el semestre del alta, para el percibido y el reclamado, y su diferencia. Ficha: docs/normativa/R017-aguinaldo-del-retroactivo.md
/// </summary>
public static class AguinaldoDelRetroactivo
{
    /// <summary>Días del semestre con meses de 30 (A VALIDAR, REA-20).</summary>
    public const int DiasDelSemestreDe30 = 180;

    public static ResultadoDelAguinaldo Calcular(DatosDelAguinaldo datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Meses);
        Validar(datos);

        var semestres = datos.Meses
            .Where(m => m.Mes is 6 or 12)
            .Select(pago => DelSemestre(pago, datos))
            .ToList();
        return new ResultadoDelAguinaldo(semestres, datos.Base, datos.Proporcional, semestres.Sum(s => s.Neto), AValidar(datos));
    }

    private static AguinaldoDelSemestre DelSemestre(MesDelAguinaldo pago, DatosDelAguinaldo datos)
    {
        var primerMes = pago.Mes == 6 ? 1 : 7;
        var delSemestre = datos.Meses.Where(m => m.Anio == pago.Anio && m.Mes >= primerMes && m.Mes <= pago.Mes).ToList();
        var (basePercibida, baseReclamada) = datos.Base switch
        {
            BaseDelAguinaldo.HaberDelMesDePago => (pago.Percibido, pago.Reclamado),
            BaseDelAguinaldo.MayorHaberDelSemestre => (delSemestre.Max(m => m.Percibido), delSemestre.Max(m => m.Reclamado)),
            _ => throw new UnreachableException($"Base del aguinaldo sin tratar: {datos.Base}."),
        };

        var inicio = new DateOnly(pago.Anio, primerMes, 1);
        var fin = new DateOnly(pago.Anio, pago.Mes, pago.Mes == 6 ? 30 : 31);
        var (dias, total) = datos.Solicitud > inicio && datos.Solicitud <= fin
            ? DiasConDerecho(datos.Solicitud, inicio, fin, datos.Proporcional)
            : (1, 1);
        var percibido = Centavos.Truncar(basePercibida * 0.5m * dias / total);
        var reclamado = Centavos.Truncar(baseReclamada * 0.5m * dias / total);
        var diferencia = reclamado - percibido;
        var obraSocial = DiferenciasDeHaberes.ObraSocial(diferencia, datos.PorcentajeDeObraSocial);
        var prescripto = datos.Prescripcion?.AguinaldoPrescripto(fin) == true;
        // Prescripto: obra social y neto en 0, para que el renglón no muestre un descuento de algo que no se cobra.
        return new AguinaldoDelSemestre(pago.Anio, pago.Mes, basePercibida, baseReclamada, dias, total,
            percibido, reclamado, diferencia, prescripto ? 0m : obraSocial, prescripto ? 0m : diferencia - obraSocial, prescripto)
        {
            NetoPrescripto = prescripto ? diferencia - obraSocial : 0m,
        };
    }

    /// <summary>Días con derecho y días del semestre del alta (enunciado 2).</summary>
    private static (int Dias, int Total) DiasConDerecho(DateOnly solicitud, DateOnly inicio, DateOnly fin, ProporcionalDelAguinaldo metodo) =>
        metodo switch
        {
            ProporcionalDelAguinaldo.MesesDe30Dias =>
                (DiferenciasDeHaberes.DiasDelProporcional(solicitud) + (DiferenciasDeHaberes.DiasDelMes * (fin.Month - solicitud.Month)), DiasDelSemestreDe30),
            ProporcionalDelAguinaldo.DiasCorridos => (fin.DayNumber - solicitud.DayNumber + 1, fin.DayNumber - inicio.DayNumber + 1),
            _ => throw new UnreachableException($"Proporcional del aguinaldo sin tratar: {metodo}."),
        };

    private static List<string> AValidar(DatosDelAguinaldo datos)
    {
        var lista = new List<string>
        {
            datos.Base == BaseDelAguinaldo.HaberDelMesDePago
                ? "Base: el haber de junio o diciembre; la Ley 24.241, art. 31, no dice \"el mayor del semestre\" (pregunta REA-19)."
                : "Base: el mayor haber del semestre, como la Ley 23.041 para trabajadores; el art. 31 de la Ley 24.241 no lo dice (pregunta REA-19).",
            datos.Proporcional == ProporcionalDelAguinaldo.MesesDe30Dias
                ? "Semestre del alta con meses de 30 días, como el primer mes de las diferencias (pregunta REA-20)."
                : "Semestre del alta con días corridos (pregunta REA-20).",
            "Aguinaldo de la diferencia = aguinaldo reclamado − aguinaldo percibido; se trunca a centavos (preguntas REA-21 y P-35).",
        };
        if (datos.PorcentajeDeObraSocial is not null)
        {
            lista.Add("Obra social del aguinaldo con el mismo porcentaje parejo de las diferencias (pregunta REA-22).");
        }

        if (datos.Prescripcion is not null)
        {
            lista.Add("Un aguinaldo prescribe entero si su último día de junio o diciembre es anterior al límite (ficha R018, pregunta REA-25).");
        }

        return lista;
    }

    private static void Validar(DatosDelAguinaldo d)
    {
        if (d.Meses.Count == 0)
        {
            throw new DatosDelAguinaldoInvalidosException("No hay meses para calcular el aguinaldo.");
        }

        if (d.PorcentajeDeObraSocial is < 0m or > 1m)
        {
            throw new DatosDelAguinaldoInvalidosException("El porcentaje de obra social tiene que estar entre 0 y 100 % (6 % se carga como 0,06).");
        }

        var anterior = int.MinValue;
        foreach (var m in d.Meses)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (m.Mes is < 1 or > 12 || m.Anio < FechasAdmitidas.Minima.Year || m.Anio > FechasAdmitidas.Maxima.Year)
            {
                throw new DatosDelAguinaldoInvalidosException($"Mes inválido: {m.Mes:00}/{m.Anio}.");
            }

            var numero = (m.Anio * 12) + m.Mes;
            if (numero <= anterior)
            {
                throw new DatosDelAguinaldoInvalidosException($"Los meses tienen que ir en orden y sin repetirse ({ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)}).");
            }

            anterior = numero;
            if (m.Percibido < 0m || m.Reclamado < 0m)
            {
                throw new DatosDelAguinaldoInvalidosException($"Los haberes de {ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)} no pueden ser negativos.");
            }
        }
    }
}
