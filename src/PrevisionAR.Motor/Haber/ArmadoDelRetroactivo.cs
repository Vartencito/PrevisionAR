using System.Diagnostics;

namespace PrevisionAR.Motor.Haber;

/// <summary>Lo ya calculado que forma el retroactivo: R015 (con la prescripción adentro), R017 y R019 (ADR 0026).</summary>
public sealed record DatosDelRetroactivo(ResultadoDeDiferencias Diferencias, ResultadoDelAguinaldo? Aguinaldo, ResultadoDePagosACuenta? Pagos);

/// <summary>Las líneas del retroactivo, en orden, listas para los intereses (R016), y su capital.</summary>
/// <param name="Capital">Suma de todas las líneas: diferencias, aguinaldos y pagos a cuenta (negativos).</param>
public sealed record ResultadoDelRetroactivo(IReadOnlyList<NetoDelMes> Lineas, decimal Capital, IReadOnlyList<string> ReglasAplicadas);

/// <summary>
/// Junta en una sola lista los netos de las diferencias (R015), los aguinaldos (R017) y los pagos a cuenta (R019), en
/// orden de mes. No calcula nada: recibe cada resultado ya hecho. Es el único lugar que arma líneas para R016 (ADR 0026).
/// </summary>
public static class ArmadoDelRetroactivo
{
    public static ResultadoDelRetroactivo Armar(DatosDelRetroactivo datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Diferencias);

        var lineas = datos.Diferencias.Meses
            .Select(m => new NetoDelMes(m.Anio, m.Mes, m.Neto))
            .Concat(datos.Aguinaldo?.Semestres.Select(s => new NetoDelMes(s.Anio, s.Mes, s.Neto, ConceptoDelRetroactivo.Aguinaldo)) ?? [])
            .Concat(LineasDePagos(datos.Pagos))
            .OrderBy(l => l.Anio).ThenBy(l => l.Mes).ThenBy(l => l.Concepto)
            .ToList();

        var reglas = new List<string> { datos.Diferencias.Regla };
        if (datos.Diferencias.Prescripcion is { } prescripcion)
        {
            reglas.Add(prescripcion.Regla);
        }

        if (datos.Aguinaldo is { } aguinaldo)
        {
            reglas.Add(aguinaldo.Regla);
        }

        if (datos.Pagos is { Pagos.Count: > 0 } pagos)
        {
            reglas.Add(pagos.Regla);
        }

        return new ResultadoDelRetroactivo(lineas, lineas.Sum(l => l.Neto), reglas);
    }

    /// <summary>Una línea negativa por mes: los pagos del mismo mes se suman, porque R016 no admite dos líneas iguales.</summary>
    private static IEnumerable<NetoDelMes> LineasDePagos(ResultadoDePagosACuenta? pagos)
    {
        if (pagos is null)
        {
            return [];
        }

        var concepto = pagos.Imputacion switch
        {
            ImputacionDelPago.ConInteresesDesdeElMesDelPago => ConceptoDelRetroactivo.PagoACuentaAlMes,
            ImputacionDelPago.AlCierreSinIntereses => ConceptoDelRetroactivo.PagoACuentaAlCierre,
            _ => throw new UnreachableException($"Imputación sin tratar: {pagos.Imputacion}."),
        };
        return pagos.Pagos
            .GroupBy(p => (p.Anio, p.Mes))
            .Select(g => new NetoDelMes(g.Key.Anio, g.Key.Mes, -g.Sum(p => p.Importe), concepto));
    }
}
