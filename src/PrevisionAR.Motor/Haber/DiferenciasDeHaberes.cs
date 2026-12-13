using System.Diagnostics;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>Qué hacer con el haber máximo (Ley 24.463, art. 9, inc. 3) en el haber reclamado. Lo elige el abogado (R015).</summary>
public enum CriterioDelHaberMaximo
{
    /// <summary>Aplicarlo, como liquida ANSES.</summary>
    Aplicar,

    /// <summary>No aplicarlo.</summary>
    NoAplicar,

    /// <summary>Aplicarlo solo si la quita no supera el 15 % (criterio judicial, A VALIDAR, REA-4).</summary>
    AplicarSiLaQuitaNoSupera15,

    /// <summary>
    /// El primer mes sin tope y, desde el segundo, el criterio del 15 %: lo que hizo el informe de referencia en CD-001.
    /// No se encontró norma que explique el primer mes (A VALIDAR, REA-17). Es el criterio precargado (ADR 0025).
    /// </summary>
    AplicarSiLaQuitaNoSupera15DesdeElSegundoMes,
}

/// <summary>Un mes a comparar: los tres haberes antes de obra social (R012 y R013).</summary>
/// <param name="Percibido">Haber que liquida ANSES.</param>
/// <param name="ReclamadoSinTope">Haber reclamado sin el haber máximo (R012, enunciado 7).</param>
/// <param name="ReclamadoConTope">Haber reclamado con el haber máximo.</param>
public sealed record MesAComparar(int Anio, int Mes, decimal Percibido, decimal ReclamadoSinTope, decimal ReclamadoConTope);

/// <summary>Datos de las diferencias. Los criterios los elige el abogado; nada viene supuesto (ficha R015).</summary>
/// <param name="Meses">Meses consecutivos o no, pero en orden y sin repetir.</param>
public sealed record DatosDeDiferencias(IReadOnlyList<MesAComparar> Meses, CriterioDelHaberMaximo Criterio)
{
    /// <summary>Fecha de solicitud, si el abogado pidió el proporcional del primer mes (enunciado 6). Sin ella, mes completo.</summary>
    public DateOnly? SolicitudParaElProporcional { get; init; }

    /// <summary>Porcentaje de obra social sobre la diferencia, como fracción (6 % = 0,06). Sin él, no se descuenta.</summary>
    public decimal? PorcentajeDeObraSocial { get; init; }

    /// <summary>Prescripción que eligió el abogado (R018, ADR 0026). Sin ella, se cobran todos los meses.</summary>
    public ResultadoDePrescripcion? Prescripcion { get; init; }
}

/// <summary>Un mes de las diferencias (enunciado 1 a 8).</summary>
/// <param name="QuitaDelTope">(sin tope − con tope) ÷ sin tope, en % y sin truncar.</param>
/// <param name="TopeAplicado">Si el reclamado elegido es el con tope.</param>
/// <param name="DiasDelProporcional">Días pagados del mes (de 30), por el proporcional del primer mes o por la prescripción (R018); null si va completo.</param>
/// <param name="DiferenciaAPagar">Diferencia después del proporcional.</param>
public sealed record DiferenciaDelMes(
    int Anio, int Mes, decimal Percibido, decimal ReclamadoSinTope, decimal ReclamadoConTope, decimal QuitaDelTope, bool TopeAplicado,
    decimal Reclamado, decimal Diferencia, int? DiasDelProporcional, decimal DiferenciaAPagar, decimal ObraSocial, decimal Neto)
{
    /// <summary>El mes quedó entero afuera por la prescripción (R018): se muestra con 0 para que se vea por qué.</summary>
    public bool Prescripto { get; init; }

    /// <summary>Lo que la prescripción (R018) le quitó al neto del mes: neto sin prescripción − neto con ella.</summary>
    public decimal NetoPrescripto { get; init; }

    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>Resultado: cada mes, el capital y los puntos que el abogado tiene que mirar.</summary>
/// <param name="Capital">Suma de los netos de todos los meses, incluidos los negativos (A VALIDAR, REA-18).</param>
/// <param name="AValidar">Convenciones usadas que el previsionalista todavía no confirmó.</param>
public sealed record ResultadoDeDiferencias(
    IReadOnlyList<DiferenciaDelMes> Meses, CriterioDelHaberMaximo Criterio, decimal Capital, bool HayMesesNegativos, IReadOnlyList<string> AValidar)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.DiferenciasDeHaberes;

    /// <summary>Prescripción aplicada (R018), o null: para la trazabilidad del retroactivo.</summary>
    public ResultadoDePrescripcion? Prescripcion { get; init; }

    /// <summary>Suma de lo que quedó afuera por la prescripción (R018, enunciado 5).</summary>
    public decimal Prescripto { get; init; }
}

/// <summary>Los datos no permiten calcular las diferencias (criterio 7).</summary>
public sealed class DatosDeDiferenciasInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R015 — Diferencias de haberes: reclamado − percibido mes a mes, con el criterio del haber máximo, el proporcional del
/// primer mes y la obra social que eligió el abogado. Capital sin intereses. Ficha: docs/normativa/R015-diferencias-de-haberes.md
/// </summary>
public static class DiferenciasDeHaberes
{
    /// <summary>Quita máxima del criterio judicial del 15 % (A VALIDAR, REA-4).</summary>
    public const decimal QuitaAdmitida = 15m;

    /// <summary>Días del mes para el proporcional (A VALIDAR, REA-17: el informe de referencia usa 30).</summary>
    public const int DiasDelMes = 30;

    public static ResultadoDeDiferencias Calcular(DatosDeDiferencias datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Meses);
        Validar(datos);

        var meses = datos.Meses.Select((m, i) => Comparar(m, i == 0 ? DiasDelPrimerMes(m, datos.SolicitudParaElProporcional) : null, i == 0, datos)).ToList();
        var hayNegativos = meses.Any(m => m.Diferencia < 0m);
        return new ResultadoDeDiferencias(meses, datos.Criterio, meses.Sum(m => m.Neto), hayNegativos, AValidar(datos, hayNegativos))
        {
            Prescripcion = datos.Prescripcion,
            Prescripto = meses.Sum(m => m.NetoPrescripto),
        };
    }

    private static DiferenciaDelMes Comparar(MesAComparar m, int? dias, bool esElPrimero, DatosDeDiferencias datos)
    {
        var quita = m.ReclamadoSinTope == 0m ? 0m : (m.ReclamadoSinTope - m.ReclamadoConTope) / m.ReclamadoSinTope * 100m;
        var topeAplicado = datos.Criterio switch
        {
            CriterioDelHaberMaximo.Aplicar => true,
            CriterioDelHaberMaximo.NoAplicar => false,
            CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15 => quita <= QuitaAdmitida,
            CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes => !esElPrimero && quita <= QuitaAdmitida,
            _ => throw new UnreachableException($"Criterio del haber máximo sin tratar: {datos.Criterio}."),
        };
        var reclamado = topeAplicado ? m.ReclamadoConTope : m.ReclamadoSinTope;
        var diferencia = reclamado - m.Percibido;
        // Días del mes: el menor entre el proporcional de la solicitud y lo que deja la prescripción (R018). Se trunca una
        // sola vez, sobre la diferencia completa (ADR 0026).
        var exigibles = datos.Prescripcion?.DiasExigibles(m.Anio, m.Mes);
        var diasDelMes = (dias, exigibles) switch
        {
            (null, null) => (int?)null,
            ({ } a, null) => a,
            (null, { } b) => b,
            ({ } a, { } b) => Math.Min(a, b),
        };
        var aPagar = APagar(diferencia, diasDelMes);
        var obraSocial = ObraSocial(aPagar, datos.PorcentajeDeObraSocial);
        var neto = aPagar - obraSocial;
        var sinPrescripcion = APagar(diferencia, dias);
        return new DiferenciaDelMes(m.Anio, m.Mes, m.Percibido, m.ReclamadoSinTope, m.ReclamadoConTope, quita, topeAplicado,
            reclamado, diferencia, diasDelMes, aPagar, obraSocial, neto)
        {
            Prescripto = datos.Prescripcion?.MesPrescripto(m.Anio, m.Mes) == true,
            NetoPrescripto = exigibles is null ? 0m : sinPrescripcion - ObraSocial(sinPrescripcion, datos.PorcentajeDeObraSocial) - neto,
        };
    }

    private static decimal APagar(decimal diferencia, int? dias) =>
        dias is { } d ? Centavos.Truncar(diferencia * d / DiasDelMes) : diferencia;

    /// <summary>
    /// Obra social de un importe a favor: porcentaje parejo truncado a centavos; nada si es negativo o no se eligió. Un
    /// solo lugar para R015 y R017 (A VALIDAR, REA-10).
    /// </summary>
    public static decimal ObraSocial(decimal aPagar, decimal? porcentaje) =>
        porcentaje is { } p && aPagar > 0m ? Centavos.Truncar(aPagar * p) : 0m;

    /// <summary>
    /// Días del primer mes: 31 − día de la solicitud, entre 0 y 30 (enunciado 6), solo si es el mes de la solicitud. En
    /// febrero también cuenta 30 (29/02 → 2 días): es la convención del mes de 30 (A VALIDAR, REA-17).
    /// </summary>
    private static int? DiasDelPrimerMes(MesAComparar primero, DateOnly? solicitud) =>
        solicitud is { } s && s.Year == primero.Anio && s.Month == primero.Mes ? DiasDelProporcional(s) : null;

    /// <summary>Días que se pagan del mes de la solicitud (enunciado 6): 31 − día, entre 0 y 30. La pantalla lo usa en su nota.</summary>
    public static int DiasDelProporcional(DateOnly solicitud) => Math.Clamp(DiasDelMes + 1 - solicitud.Day, 0, DiasDelMes);

    private static List<string> AValidar(DatosDeDiferencias datos, bool hayNegativos)
    {
        var lista = new List<string> { "Los importes se truncan a centavos, como R007 y R012 (pregunta P-35)." };
        if (datos.Criterio == CriterioDelHaberMaximo.NoAplicar)
        {
            lista.Add("Sin el haber máximo, la zona austral va sobre todo el haber, como el informe de referencia (ficha R012, pregunta REA-4).");
        }

        if (datos.Criterio == CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes)
        {
            lista.Add("Primer mes sin el haber máximo y, desde el segundo, el criterio del 15 %, como el informe de referencia; no se encontró norma para el primer mes (pregunta REA-17).");
        }

        if (datos.Criterio is CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15 or CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes)
        {
            lista.Add("Criterio del 15 %: la quita se mide sobre el haber reclamado sin tope, con zona austral y antes de obra social (pregunta REA-4).");
        }

        if (datos.SolicitudParaElProporcional is not null)
        {
            lista.Add("Proporcional del primer mes con un mes de 30 días, como el informe de referencia; no se encontró norma (pregunta REA-17).");
        }

        if (datos.PorcentajeDeObraSocial is not null)
        {
            lista.Add("Obra social como un porcentaje parejo de la diferencia; la Ley 19.032, art. 8, tiene una escala de 3 % y 6 % (pregunta REA-10).");
        }

        if (hayNegativos)
        {
            lista.Add("Hay meses en que el reclamado es menor que el percibido: entran negativos en el capital (pregunta REA-18).");
        }

        return lista;
    }

    private static void Validar(DatosDeDiferencias d)
    {
        if (d.Meses.Count == 0)
        {
            throw new DatosDeDiferenciasInvalidosException("No hay meses para comparar.");
        }

        if (d.PorcentajeDeObraSocial is < 0m or > 1m)
        {
            throw new DatosDeDiferenciasInvalidosException("El porcentaje de obra social tiene que estar entre 0 y 100 % (6 % se carga como 0,06).");
        }

        var anterior = int.MinValue;
        foreach (var m in d.Meses)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (m.Mes is < 1 or > 12)
            {
                throw new DatosDeDiferenciasInvalidosException("El mes va de 1 a 12.");
            }

            if (m.Anio < FechasAdmitidas.Minima.Year || m.Anio > FechasAdmitidas.Maxima.Year)
            {
                throw new DatosDeDiferenciasInvalidosException($"El año va de {FechasAdmitidas.Minima.Year} a {FechasAdmitidas.Maxima.Year}.");
            }

            var numero = (m.Anio * 12) + m.Mes;
            if (numero <= anterior)
            {
                throw new DatosDeDiferenciasInvalidosException($"Los meses tienen que ir en orden y sin repetirse ({ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)}).");
            }

            anterior = numero;
            if (m.Percibido < 0m || m.ReclamadoSinTope < 0m || m.ReclamadoConTope < 0m)
            {
                throw new DatosDeDiferenciasInvalidosException($"Los haberes de {ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)} no pueden ser negativos.");
            }

            if (m.ReclamadoConTope > m.ReclamadoSinTope)
            {
                throw new DatosDeDiferenciasInvalidosException(
                    $"En {ValoresDelMes.FormatoDeMes(m.Anio, m.Mes)} el reclamado con tope es mayor que el sin tope: revise los haberes.");
            }
        }
    }
}
