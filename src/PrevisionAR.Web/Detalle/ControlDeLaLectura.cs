using System.Globalization;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>Cómo quedó cada renglón después del control con el índice.</summary>
public enum EstadoDelRenglon
{
    /// <summary>Original × coeficiente da el actualizado leído: los dos números están bien leídos.</summary>
    Verificado,

    /// <summary>Faltaba un importe y se calculó con el índice. El abogado lo revisa contra el PDF.</summary>
    Completado,

    /// <summary>Los dos importes están, pero no cierran con el índice: mal leído, o ANSES usó otro índice ese mes.</summary>
    NoCierra,

    /// <summary>Falta un importe y no se pudo calcular (sin serie o sin índice que cierre).</summary>
    Incompleto,
}

/// <summary>Un renglón después del control.</summary>
/// <param name="Esperado">Lo que da el índice para el actualizado, cuando no cierra (para mostrarlo al lado).</param>
public sealed record RenglonControlado(RenglonDelPrpa Renglon, EstadoDelRenglon Estado, decimal? Esperado);

/// <summary>
/// Resultado del control: los renglones, con qué índice se controlaron y los avisos para el abogado.
/// </summary>
/// <param name="MesDelIndice">
/// Primer mes del tramo cuyo índice reproduce el PRPA ("12/2025"), o <c>null</c> si no se encontró. Sirve solo para
/// controlar la lectura: el mes de adquisición lo decide el abogado (preguntas R009-9 y R009-10).
/// </param>
/// <param name="Truncado">Si el PRPA corta las actualizadas truncando (true) o redondeando (false) a 4 decimales.</param>
public sealed record ControlDeLaLecturaHecho(
    IReadOnlyList<RenglonControlado> Renglones,
    string? MesDelIndice,
    decimal? IndiceUsado,
    bool Truncado,
    IReadOnlyList<string> Avisos)
{
    public int Verificados => Renglones.Count(r => r.Estado == EstadoDelRenglon.Verificado);
}

/// <summary>
/// Controla los renglones leídos del PRPA con la serie oficial de índices (ADR 0024, ajuste 2). El PRPA trae, en cada
/// renglón, el importe original y el actualizado; con el índice correcto, actualizado = original × coeficiente. Si un
/// dígito se leyó mal, la cuenta no cierra y el renglón queda marcado. Si falta uno de los dos importes, se calcula con
/// el otro y queda marcado para revisar.
/// </summary>
/// <remarks>
/// No decide ningún criterio jurídico: busca qué índice y qué corte de decimales <b>reproducen los números del propio
/// PRPA</b>, solo para controlar la lectura. El mes del índice y los decimales del cálculo los sigue eligiendo el abogado
/// (preguntas R009-9 y R009-10).
/// </remarks>
public static class ControlDeLaLectura
{
    // Con menos de la mitad de los renglones cerrando, no se da por encontrado el índice: el control no serviría.
    private const decimal MinimoParaConfiar = 0.5m;

    private static readonly CultureInfo Argentina = CultureInfo.GetCultureInfo("es-AR");

    public static ControlDeLaLecturaHecho Controlar(IReadOnlyList<RenglonDelPrpa> renglones, SerieDeIndices? serie)
    {
        ArgumentNullException.ThrowIfNull(renglones);
        if (serie is null || renglones.Count == 0)
        {
            return SinControl(renglones, serie is null
                ? "No se pudieron controlar los renglones con el índice: el programa no tiene la serie de índices."
                : null);
        }

        var completos = renglones.Where(r => r.Original is not null && r.Actualizado is not null).ToList();
        var mejor = BuscarElIndiceQueCierra(completos, renglones, serie);
        if (mejor is null || mejor.Value.Cierran < Math.Max(1m, completos.Count * MinimoParaConfiar))
        {
            return SinControl(renglones,
                "No se encontró un índice de la serie que reproduzca los importes actualizados del PRPA. Revise los renglones a mano.");
        }

        var (anio, mes, indice, truncado, _) = mejor.Value;
        var hasta = serie.Indices.SkipWhile(i => i.Anio != anio || i.Mes != mes).TakeWhile(i => i.Indice == indice).Last();
        var tramo = hasta.Anio == anio && hasta.Mes == mes ? $"de {mes:00}/{anio}" : $"que rige de {mes:00}/{anio} a {hasta.MesYAnio}";
        var controlados = renglones.Select(r => ControlarRenglon(r, serie, indice, anio, mes, truncado)).ToList();
        var avisos = new List<string>
        {
            $"Control con el índice: {controlados.Count(c => c.Estado == EstadoDelRenglon.Verificado)} de {controlados.Count} " +
            $"renglones cierran con el índice {tramo} ({(truncado ? "truncando" : "redondeando")} a 4 decimales, como el PRPA). " +
            "Es solo para controlar la lectura: el mes del índice para el cálculo lo elige usted.",
        };

        var completados = controlados.Where(c => c.Estado == EstadoDelRenglon.Completado).Select(c => c.Renglon.MesYAnio).ToList();
        if (completados.Count > 0)
        {
            avisos.Add($"Completados con el índice (revíselos contra el PDF): {string.Join(", ", completados)}.");
        }

        var noCierran = controlados.Where(c => c.Estado == EstadoDelRenglon.NoCierra).ToList();
        if (noCierran.Count > 0)
        {
            avisos.Add("No cierran con el índice (mal leídos, o ANSES usó otro índice ese mes): " +
                       string.Join(", ", noCierran.Select(c => c.Esperado is { } esperado
                           ? $"{c.Renglon.MesYAnio} (según el índice: {esperado.ToString("0.0000", Argentina)})"
                           : $"{c.Renglon.MesYAnio} (sin índice para ese mes: revise el año)")) + ".");
        }

        var incompletos = controlados.Where(c => c.Estado == EstadoDelRenglon.Incompleto).Select(c => c.Renglon.MesYAnio).ToList();
        if (incompletos.Count > 0)
        {
            avisos.Add($"Les falta un importe que no se pudo calcular: {string.Join(", ", incompletos)}. Cárguelos a mano.");
        }

        return new ControlDeLaLecturaHecho(controlados, $"{mes:00}/{anio}", indice, truncado, avisos);
    }

    private static ControlDeLaLecturaHecho SinControl(IReadOnlyList<RenglonDelPrpa> renglones, string? aviso) =>
        new(renglones.Select(r => new RenglonControlado(r, SinVerificar(r), null)).ToList(),
            null, null, true, aviso is null ? [] : [aviso]);

    // Prueba cada mes de la serie desde el último renglón en adelante (el mes de adquisición no puede ser anterior) y
    // los dos cortes de decimales. Se queda con el que más renglones hace cerrar; ante empate, el primero.
    private static (int Anio, int Mes, decimal Indice, bool Truncado, int Cierran)? BuscarElIndiceQueCierra(
        List<RenglonDelPrpa> completos, IReadOnlyList<RenglonDelPrpa> todos, SerieDeIndices serie)
    {
        // El mes de adquisición no puede ser anterior al último renglón. Un renglón fuera de la serie (año mal leído) no
        // cuenta: si no, apagaría todo el control.
        var dentro = todos.Where(r => serie.Buscar(r.Anio, r.Mes).Indice is not null).ToList();
        if (dentro.Count == 0)
        {
            return null;
        }

        var ultimo = dentro.Max(r => (r.Anio * 12) + r.Mes - 1);
        (int, int, decimal, bool, int)? mejor = null;
        decimal? indiceProbado = null;
        foreach (var candidato in serie.Indices.Where(i => (i.Anio * 12) + i.Mes - 1 >= ultimo))
        {
            // Meses seguidos con el mismo índice dan los mismos coeficientes: se prueba una sola vez.
            if (candidato.Indice == indiceProbado)
            {
                continue;
            }

            indiceProbado = candidato.Indice;
            foreach (var truncado in new[] { true, false })
            {
                var cierran = completos.Count(r =>
                    Actualizada(serie, candidato.Indice, r, r.Original!.Value, truncado) is { } calculada && calculada == r.Actualizado);
                if (mejor is null || cierran > mejor.Value.Item5)
                {
                    mejor = (candidato.Anio, candidato.Mes, candidato.Indice, truncado, cierran);
                }
            }
        }

        return mejor;
    }

    private static RenglonControlado ControlarRenglon(RenglonDelPrpa r, SerieDeIndices serie, decimal indice, int anio, int mes, bool truncado)
    {
        var coeficiente = serie.CoeficienteConIndice(indice, anio, mes, r.Anio, r.Mes).Coeficiente;
        if (coeficiente is null)
        {
            return new RenglonControlado(r, SinVerificar(r), null);
        }

        switch (r.Original, r.Actualizado)
        {
            case ({ } original, { } actualizado):
                var esperado = Cortar(original * coeficiente.Value, truncado);
                return esperado == actualizado
                    ? new RenglonControlado(r, EstadoDelRenglon.Verificado, null)
                    : new RenglonControlado(r, EstadoDelRenglon.NoCierra, esperado);

            case ({ } original, null):
                return new RenglonControlado(r with { Actualizado = Cortar(original * coeficiente.Value, truncado) }, EstadoDelRenglon.Completado, null);

            case (null, { } actualizado):
                // Los originales del PRPA son pesos con centavos (los 4 decimales finales vienen en cero). Se acepta solo
                // si al volver a actualizarlo da exactamente el actualizado leído.
                var candidato = Math.Round(actualizado / coeficiente.Value, 2, MidpointRounding.AwayFromZero);
                return Cortar(candidato * coeficiente.Value, truncado) == actualizado
                    ? new RenglonControlado(r with { Original = candidato }, EstadoDelRenglon.Completado, null)
                    : new RenglonControlado(r, EstadoDelRenglon.Incompleto, null);

            default:
                return new RenglonControlado(r, EstadoDelRenglon.Incompleto, null);
        }
    }

    private static EstadoDelRenglon SinVerificar(RenglonDelPrpa r) =>
        r.Original is not null && r.Actualizado is not null ? EstadoDelRenglon.NoCierra : EstadoDelRenglon.Incompleto;

    private static decimal? Actualizada(SerieDeIndices serie, decimal indice, RenglonDelPrpa r, decimal original, bool truncado)
    {
        var delMes = serie.Buscar(r.Anio, r.Mes).Indice;
        return delMes is null ? null : Cortar(original * (indice / delMes.Value), truncado);
    }

    private static decimal Cortar(decimal valor, bool truncado) =>
        truncado ? Math.Truncate(valor * 10_000m) / 10_000m : Math.Round(valor, 4, MidpointRounding.AwayFromZero);
}
