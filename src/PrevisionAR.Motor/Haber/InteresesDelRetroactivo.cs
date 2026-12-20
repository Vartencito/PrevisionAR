using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>
/// Una serie de tasa acumulada por día, como la del BCRA (Com. 14290): porcentaje acumulado desde su base. El abogado la
/// elige; el programa no trae ninguna supuesta (ficha R016).
/// </summary>
public sealed record SerieDeTasaAcumulada(string Nombre, IReadOnlyDictionary<DateOnly, decimal> Valores);

/// <summary>Qué es cada línea del retroactivo (ADR 0026). Un enum, no un texto: el comportamiento nunca compara cadenas.</summary>
public enum ConceptoDelRetroactivo
{
    /// <summary>Neto de la diferencia del mes (R015).</summary>
    HaberDelMes,

    /// <summary>Neto del aguinaldo del semestre (R017).</summary>
    Aguinaldo,

    /// <summary>Pago a cuenta restado desde su mes, con intereses negativos (R019).</summary>
    PagoACuentaAlMes,

    /// <summary>Pago a cuenta restado al cierre, sin intereses (R019).</summary>
    PagoACuentaAlCierre,
}

/// <summary>Una línea del retroactivo y su neto. Solo la arma ArmadoDelRetroactivo (ADR 0026).</summary>
public sealed record NetoDelMes(int Anio, int Mes, decimal Neto, ConceptoDelRetroactivo Concepto = ConceptoDelRetroactivo.HaberDelMes);

/// <summary>Datos de los intereses: los meses, la fecha de cierre y la serie que eligió el abogado.</summary>
public sealed record DatosDeIntereses(IReadOnlyList<NetoDelMes> Meses, DateOnly FechaDeCierre, SerieDeTasaAcumulada Tasa);

/// <summary>Intereses de un mes, o el motivo por el que no tiene (nunca las dos cosas).</summary>
/// <param name="DiaInicial">Día anterior al inicio: el último día del mes devengado (enunciado 1).</param>
/// <param name="Porcentaje">Tasa del mes en %, con 4 decimales; null si no gana intereses.</param>
/// <param name="Intereses">Intereses del mes; 0 si no los gana; null si falta un valor de la serie.</param>
public sealed record InteresesDelMes(
    int Anio, int Mes, decimal Neto, DateOnly DiaInicial, decimal? ValorInicial, decimal? ValorFinal, decimal? Porcentaje, decimal? Intereses,
    string? Motivo)
{
    /// <summary>Qué es la línea (ADR 0026).</summary>
    public ConceptoDelRetroactivo Concepto { get; init; }

    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>Resultado: cada mes, el capital, los intereses y el total (sin calcular si a la serie le falta un día).</summary>
public sealed record ResultadoDeIntereses(
    IReadOnlyList<InteresesDelMes> Meses, string Tasa, DateOnly FechaDeCierre, decimal Capital, decimal? Intereses, IReadOnlyList<string> AValidar)
{
    public decimal? Total => Intereses is { } i ? Capital + i : null;

    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.InteresesDelRetroactivo;
}

/// <summary>Los datos no permiten calcular los intereses (criterio 6).</summary>
public sealed class DatosDeInteresesInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R016 — Intereses del retroactivo: neto de cada mes × [(100 + valor del cierre) ÷ (100 + valor del último día del mes)
/// − 1], con la serie que eligió el abogado (Com. 14290 del BCRA). Ficha: docs/normativa/R016-intereses-del-retroactivo.md
/// </summary>
public static class InteresesDelRetroactivo
{
    /// <summary>Decimales de la tasa (4 en %), como el informe de referencia (A VALIDAR).</summary>
    public const int DecimalesDeLaTasa = 6;

    public static ResultadoDeIntereses Calcular(DatosDeIntereses datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Meses);
        ArgumentNullException.ThrowIfNull(datos.Tasa);
        Validar(datos);

        var meses = datos.Meses.Select(m => DelMes(m, datos)).ToList();
        var faltaAlguno = meses.Any(m => m.Intereses is null);
        return new ResultadoDeIntereses(meses, datos.Tasa.Nombre, datos.FechaDeCierre, meses.Sum(m => m.Neto),
            faltaAlguno ? null : meses.Sum(m => m.Intereses!.Value), AValidar(meses, datos.FechaDeCierre));
    }

    private static InteresesDelMes DelMes(NetoDelMes m, DatosDeIntereses datos)
    {
        var diaInicial = new DateOnly(m.Anio, m.Mes, DateTime.DaysInMonth(m.Anio, m.Mes));
        InteresesDelMes SinIntereses(string motivo) => new(m.Anio, m.Mes, m.Neto, diaInicial, null, null, null, 0m, motivo) { Concepto = m.Concepto };

        if (m.Concepto == ConceptoDelRetroactivo.PagoACuentaAlCierre)
        {
            return SinIntereses("Pago a cuenta restado al cierre, sin intereses (ficha R019).");
        }

        if (diaInicial >= datos.FechaDeCierre)
        {
            return SinIntereses(m.Concepto == ConceptoDelRetroactivo.PagoACuentaAlMes
                ? "Pago posterior al cierre: se resta sin intereses (ficha R019)."
                : "Todavía no se debía a la fecha de cierre.");
        }

        // Un pago a cuenta restado desde su mes gana intereses negativos (R019); los demás netos negativos no (REA-18).
        if (m.Neto <= 0m && m.Concepto != ConceptoDelRetroactivo.PagoACuentaAlMes)
        {
            return SinIntereses("Neto negativo o cero: no gana intereses (A VALIDAR, pregunta REA-18).");
        }

        var tasa = datos.Tasa.Valores;
        foreach (var dia in new[] { diaInicial, datos.FechaDeCierre })
        {
            if (!tasa.ContainsKey(dia))
            {
                return new InteresesDelMes(m.Anio, m.Mes, m.Neto, diaInicial, null, null, null, null,
                    $"La serie \"{datos.Tasa.Nombre}\" no tiene el valor del {dia:dd/MM/yyyy}.") { Concepto = m.Concepto };
            }
        }

        var (inicial, final) = (tasa[diaInicial], tasa[datos.FechaDeCierre]);
        var factor = Math.Round(((100m + final) / (100m + inicial)) - 1m, DecimalesDeLaTasa, MidpointRounding.ToZero);
        return new InteresesDelMes(m.Anio, m.Mes, m.Neto, diaInicial, inicial, final, factor * 100m, RedondearACentavos(m.Neto * factor), null)
        {
            Concepto = m.Concepto,
        };
    }

    /// <summary>
    /// A VALIDAR: los intereses se redondean, como el informe de referencia de CD-001 (un interés que termina en ,945 queda en ,95). No hay un
    /// cálculo de ANSES para comparar; el resto del programa trunca (P-35).
    /// </summary>
    private static decimal RedondearACentavos(decimal importe) => Math.Round(importe, 2, MidpointRounding.AwayFromZero);

    private static List<string> AValidar(List<InteresesDelMes> meses, DateOnly fechaDeCierre)
    {
        var lista = new List<string>
        {
            "Cada mes gana intereses desde el mes siguiente al devengado (día anterior: el último del mes), como el informe de referencia (pregunta REA-5).",
            "La tasa se trunca a 4 decimales en % y los intereses se redondean a centavos, como el informe de referencia.",
        };
        if (meses.Any(m => m.Neto <= 0m && m.DiaInicial < fechaDeCierre && m.Concepto is ConceptoDelRetroactivo.HaberDelMes or ConceptoDelRetroactivo.Aguinaldo))
        {
            lista.Add("Los meses con neto negativo o cero no ganan intereses (pregunta REA-18).");
        }

        return lista;
    }

    private static void Validar(DatosDeIntereses d)
    {
        if (d.Meses.Count == 0)
        {
            throw new DatosDeInteresesInvalidosException("No hay meses para calcular intereses.");
        }

        if (d.FechaDeCierre < FechasAdmitidas.Minima || d.FechaDeCierre > FechasAdmitidas.Maxima)
        {
            throw new DatosDeInteresesInvalidosException($"La fecha de cierre tiene que estar {FechasAdmitidas.Rango}.");
        }

        if (d.Tasa.Valores.Values.Any(v => v <= -100m))
        {
            throw new DatosDeInteresesInvalidosException($"La serie \"{d.Tasa.Nombre}\" tiene un valor menor o igual a −100: revise la serie.");
        }

        // En orden no decreciente; un mes puede repetirse con otro concepto (ADR 0026), nunca con el mismo.
        var anterior = (Numero: int.MinValue, Conceptos: new HashSet<ConceptoDelRetroactivo>());
        foreach (var m in d.Meses)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (m.Mes is < 1 or > 12 || m.Anio < FechasAdmitidas.Minima.Year || m.Anio > FechasAdmitidas.Maxima.Year)
            {
                throw new DatosDeInteresesInvalidosException($"Mes inválido: {m.Mes:00}/{m.Anio}.");
            }

            var numero = (m.Anio * 12) + m.Mes;
            if (numero < anterior.Numero)
            {
                throw new DatosDeInteresesInvalidosException($"Los meses tienen que ir en orden y sin repetirse ({ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)}).");
            }

            if (numero > anterior.Numero)
            {
                anterior = (numero, []);
            }

            if (!anterior.Conceptos.Add(m.Concepto))
            {
                throw new DatosDeInteresesInvalidosException($"Los meses tienen que ir en orden y sin repetirse con el mismo concepto ({ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)}).");
            }
        }
    }
}
