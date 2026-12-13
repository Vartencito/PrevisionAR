using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>Cómo se resta un pago a cuenta (R019). Lo elige el abogado (A VALIDAR, REA-23).</summary>
public enum ImputacionDelPago
{
    /// <summary>Línea negativa del mes del pago, con intereses negativos hasta el cierre (R016).</summary>
    ConInteresesDesdeElMesDelPago,

    /// <summary>Se resta del total al cierre, sin intereses.</summary>
    AlCierreSinIntereses,
}

/// <summary>Un pago que ANSES ya hizo, cargado por el abogado.</summary>
public sealed record PagoACuenta(int Anio, int Mes, decimal Importe, string Concepto)
{
    public string MesYAnio => ValoresDelMes.FormatoDeMes(Anio, Mes);
}

/// <summary>Los pagos y cómo se restan.</summary>
public sealed record DatosDePagosACuenta(IReadOnlyList<PagoACuenta> Pagos, ImputacionDelPago Imputacion);

/// <summary>Resultado: los pagos validados, su total y cómo se restan.</summary>
public sealed record ResultadoDePagosACuenta(IReadOnlyList<PagoACuenta> Pagos, ImputacionDelPago Imputacion, decimal Total)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.PagosACuenta;

    /// <summary>Lo que se resta del total al cierre (0 si se restan con intereses).</summary>
    public decimal AlCierre => Imputacion == ImputacionDelPago.AlCierreSinIntereses ? Total : 0m;

    public IReadOnlyList<string> AValidar =>
    [
        Imputacion == ImputacionDelPago.ConInteresesDesdeElMesDelPago
            ? "Cada pago a cuenta resta desde el mes del pago y lleva intereses negativos con la misma tasa (pregunta REA-23)."
            : "Los pagos a cuenta se restan del total al cierre, sin intereses (pregunta REA-23).",
    ];
}

/// <summary>Los datos no permiten restar los pagos (criterio 4).</summary>
public sealed class DatosDePagosACuentaInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R019 — Pagos a cuenta del retroactivo: valida los pagos que carga el abogado y los deja listos para restar como él
/// eligió. Ficha: docs/normativa/R019-pagos-a-cuenta.md
/// </summary>
public static class PagosACuenta
{
    public static ResultadoDePagosACuenta Calcular(DatosDePagosACuenta datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(datos.Pagos);
        foreach (var p in datos.Pagos)
        {
            ArgumentNullException.ThrowIfNull(p);
            if (p.Mes is < 1 or > 12 || p.Anio < FechasAdmitidas.Minima.Year || p.Anio > FechasAdmitidas.Maxima.Year)
            {
                throw new DatosDePagosACuentaInvalidosException($"Pago a cuenta con un mes inválido: {p.Mes:00}/{p.Anio}.");
            }

            if (p.Importe <= 0m)
            {
                throw new DatosDePagosACuentaInvalidosException($"El pago a cuenta de {p.MesYAnio} tiene que ser mayor que cero.");
            }

            if (string.IsNullOrWhiteSpace(p.Concepto))
            {
                throw new DatosDePagosACuentaInvalidosException($"Escriba el concepto del pago a cuenta de {p.MesYAnio}.");
            }
        }

        var ordenados = datos.Pagos.OrderBy(p => p.Anio).ThenBy(p => p.Mes).ToList();
        return new ResultadoDePagosACuenta(ordenados, datos.Imputacion, ordenados.Sum(p => p.Importe));
    }
}
