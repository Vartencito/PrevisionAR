using static PrevisionAR.Motor.FormatoDeTexto;

namespace PrevisionAR.Motor.Haber;

/// <summary>Datos de un mes para calcular el haber al pago (R012). Los valores del mes salen de R010.</summary>
/// <param name="Pbu">PBU del mes (tabla oficial).</param>
/// <param name="Pc">PC del mes (R007).</param>
/// <param name="Pap">PAP del mes (R007).</param>
/// <param name="HaberMinimo">Haber mínimo del mes.</param>
/// <param name="HaberMaximo">Haber máximo del mes (sin zona austral).</param>
/// <param name="ZonaAustral">Si la persona reside en la zona austral (Ley 19.485).</param>
public sealed record DatosDelHaberMensual(decimal Pbu, decimal Pc, decimal Pap, decimal HaberMinimo, decimal HaberMaximo, bool ZonaAustral)
{
    /// <summary>
    /// Si se aplica el haber máximo (Ley 24.463, art. 9, inc. 3). ANSES lo aplica siempre; solo el haber reclamado de un
    /// reajuste puede ir sin él, si lo elige el abogado (R012, enunciado 7, y R015).
    /// </summary>
    public bool AplicarHaberMaximo { get; init; } = true;
}

/// <summary>Resultado del haber al pago de un mes, antes del descuento de obra social (R012).</summary>
public sealed record ResultadoDelHaberMensual(
    decimal HaberPuro,
    decimal ComplementoAlMinimo,
    decimal BonificacionZonaAustral,
    decimal HaberMaximoAlPago,
    decimal DescuentoTopeMaximo,
    decimal HaberAntesDeObraSocial,
    IReadOnlyList<string> Explicacion)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.HaberMensual;
}

/// <summary>Los datos del mes no permiten calcular el haber (importes negativos, mínimo o máximo imposibles).</summary>
public sealed class DatosDelHaberMensualInvalidosException(string mensaje) : Exception(mensaje);

/// <summary>
/// R012 — Haber mensual al pago: suma PBU, PC y PAP, completa el haber mínimo, suma la zona austral y descuenta lo que
/// pasa el haber máximo. No calcula la obra social (pregunta REA-10). Ficha: docs/normativa/R012-haber-mensual-al-pago.md
/// </summary>
public static class HaberMensual
{
    /// <summary>Ley 19.485, art. 1 (texto del Decreto 1472/2008, art. 15): coeficiente de bonificación 1,40.</summary>
    public const decimal CoeficienteZonaAustral = 1.40m;

    public static ResultadoDelHaberMensual Calcular(DatosDelHaberMensual datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        Validar(datos);

        var puro = datos.Pbu + datos.Pc + datos.Pap;
        var complemento = Math.Max(0m, datos.HaberMinimo - puro);
        var conMinimo = puro + complemento;

        // A VALIDAR: el 40 % se toma sobre el haber limitado al máximo y el máximo sube × 1,40, como liquidó ANSES en
        // CD-001. La ley no dice cómo se combinan.
        // Sin el haber máximo (elegido por el abogado, R015), el 40 % va sobre todo el haber, como el informe de referencia.
        var baseZonaAustral = datos.AplicarHaberMaximo ? Math.Min(conMinimo, datos.HaberMaximo) : conMinimo;
        var zonaAustral = datos.ZonaAustral ? Centavos.Truncar(baseZonaAustral * (CoeficienteZonaAustral - 1m)) : 0m;
        var maximoAlPago = datos.ZonaAustral ? MaximoConZonaAustral(datos.HaberMaximo) : datos.HaberMaximo;
        var descuento = datos.AplicarHaberMaximo ? Math.Max(0m, conMinimo + zonaAustral - maximoAlPago) : 0m;
        var antesDeObraSocial = conMinimo + zonaAustral - descuento;

        return new ResultadoDelHaberMensual(puro, complemento, zonaAustral, maximoAlPago, descuento, antesDeObraSocial,
            Explicar(datos, puro, complemento, baseZonaAustral, zonaAustral, maximoAlPago, descuento, antesDeObraSocial));
    }

    /// <summary>
    /// A VALIDAR (pregunta REA-12): el máximo × 1,40 se redondea. El informe de referencia de CD-001 da el haber máximo
    /// oficial de 11/2026 × 1,40 redondeado (2.988.765,82 × 1,40 = 4.184.272,148 → 4.184.272,15); truncado daría ,14.
    /// </summary>
    private static decimal MaximoConZonaAustral(decimal haberMaximo) =>
        Math.Round(haberMaximo * CoeficienteZonaAustral, 2, MidpointRounding.AwayFromZero);

    private static void Validar(DatosDelHaberMensual d)
    {
        foreach (var (nombre, importe) in new[] { ("La PBU", d.Pbu), ("La PC", d.Pc), ("La PAP", d.Pap) })
        {
            if (importe < 0m)
            {
                throw new DatosDelHaberMensualInvalidosException($"{nombre} no puede ser negativa.");
            }
        }

        if (d.HaberMinimo <= 0m || d.HaberMaximo <= 0m)
        {
            throw new DatosDelHaberMensualInvalidosException("El haber mínimo y el máximo del mes tienen que ser mayores que cero.");
        }

        if (d.HaberMaximo < d.HaberMinimo)
        {
            throw new DatosDelHaberMensualInvalidosException("El haber máximo no puede ser menor que el mínimo. Revise los valores del mes.");
        }
    }

    private static List<string> Explicar(
        DatosDelHaberMensual d, decimal puro, decimal complemento, decimal baseZonaAustral, decimal zonaAustral, decimal maximoAlPago,
        decimal descuento, decimal antes)
    {
        var pasos = new List<string>
        {
            $"Haber puro = PBU {Pesos(d.Pbu)} + PC {Pesos(d.Pc)} + PAP {Pesos(d.Pap)} = {Pesos(puro)} (Ley 24.241, arts. 17, 20, 24 y 30).",
        };
        if (complemento > 0m)
        {
            pasos.Add($"Es menor que el haber mínimo ({Pesos(d.HaberMinimo)}): se completa con {Pesos(complemento)} (Ley 24.241, art. 125).");
        }

        if (d.ZonaAustral)
        {
            var porcentaje = ((CoeficienteZonaAustral - 1m) * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            var coeficiente = CoeficienteZonaAustral.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("es-AR"));
            pasos.Add($"Zona austral: {porcentaje} % de {Pesos(baseZonaAustral)} = {Pesos(zonaAustral)} " +
                      (d.AplicarHaberMaximo
                          ? "(Ley 19.485, art. 1). A VALIDAR: se toma sobre el haber limitado al máximo, como liquidó ANSES en CD-001."
                          : "(Ley 19.485, art. 1), sobre todo el haber porque no se aplica el haber máximo."));
            pasos.Add($"Haber máximo al pago: {Pesos(d.HaberMaximo)} × {coeficiente} = {Pesos(maximoAlPago)}. A VALIDAR: así lo aplicó ANSES en CD-001.");
            pasos.Add("Centavos: la zona austral se trunca, como en R007 (A VALIDAR, P-35); el máximo × 1,40 se redondea, como el informe de referencia (A VALIDAR).");
        }

        pasos.Add(!d.AplicarHaberMaximo
            ? $"El abogado eligió no aplicar el haber máximo al pago ({Pesos(maximoAlPago)}, Ley 24.463, art. 9, inc. 3): no se descuenta nada. A VALIDAR (REA-4)."
            : descuento > 0m
            ? $"Supera el haber máximo al pago ({Pesos(maximoAlPago)}): se descuentan {Pesos(descuento)} (Ley 24.463, art. 9, inc. 3)."
            : $"No supera el haber máximo al pago ({Pesos(maximoAlPago)}).");
        pasos.Add($"Haber antes del descuento de obra social: {Pesos(antes)}. La obra social no se calcula todavía (pregunta REA-10).");
        return pasos;
    }
}
