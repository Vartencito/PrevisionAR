using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Un dato del PRPA al lado del que calcula el programa, con la fórmula. Las dos columnas se comparan al centavo: así
/// el abogado ve, valor por valor, si el programa llega a lo que liquidó ANSES (ADR 0027).
/// </summary>
/// <param name="Dato">Nombre del dato, como lo imprime el PRPA.</param>
/// <param name="Leido">Lo que dice el PRPA (lo que quedó en el campo, por si el abogado lo corrigió); null si no se leyó.</param>
/// <param name="Calculado">Lo que calcula el programa; null si todavía no se pudo calcular.</param>
/// <param name="Formula">Cómo se calcula, con los números del caso.</param>
/// <param name="Ficha">Ficha normativa del cálculo.</param>
/// <param name="Informativo">Dato del PRPA que el programa no calcula (se muestra, no se compara).</param>
public sealed record RenglonDeLaComparacion(string Dato, decimal? Leido, decimal? Calculado, string Formula, string Ficha, bool Informativo = false)
{
    /// <summary>Calculado − leído, a centavos; null si falta uno de los dos.</summary>
    public decimal? Diferencia => Leido is { } l && Calculado is { } c ? Math.Round(c, 2) - Math.Round(l, 2) : null;

    /// <summary>Si coinciden al centavo.</summary>
    public bool Coincide => Diferencia == 0m;

    /// <summary>"Coincide", "Difiere en $ x", "No se leyó del PRPA" o "Sin calcular".</summary>
    public string Estado => Informativo ? "Solo informativo" : (Leido, Calculado, Diferencia) switch
    {
        (null, _, _) => "No se leyó del PRPA",
        (_, null, _) => "Sin calcular",
        (_, _, 0m) => "Coincide",
        (_, _, var d) => $"Difiere en {(d > 0m ? "+" : "−")} {FormatoDeTexto.Pesos(Math.Abs(d!.Value))}",
    };
}

/// <summary>
/// Arma la tabla "Lo que dice el PRPA y lo que calcula el programa": sumatoria, promedio, PBU, PC, PAP, zona austral,
/// descuento por el haber máximo y total. Puro: recibe lo leído y los resultados del motor; no calcula nada nuevo.
/// </summary>
public static class ComparacionConElPrpa
{
    public static IReadOnlyList<RenglonDeLaComparacion> Armar(
        decimal? sumatoriaLeida, decimal? promedioLeido, LiquidacionLeida? liquidacion,
        ResultadoDelPromedio? promedio, ResultadoControlDelDetalle? control, HaberAlPagoCalculado? haber)
    {
        var meses = promedio?.Detalle.Count ?? 0;
        decimal? sumatoria = meses > 0 ? promedio!.Detalle.Sum(m => m.Computada) : null;
        var conTope = promedio?.Detalle.Count(m => m.TopeAplicado) ?? 0;
        var primerMes = haber?.PrimerMes;

        // El TOTAL impreso ya descontó la obra social, que el programa no calcula (pregunta REA-10). Lo comparable es el
        // haber antes de obra social: la suma de los conceptos leídos.
        decimal? antesDeObraSocial = liquidacion is { Pbu: { } pbu, Pc: { } pc, Pap: { } pap }
            ? pbu + pc + pap + (liquidacion.ZonaAustral ?? 0m) - Math.Abs(liquidacion.DescuentoLey24463 ?? 0m)
            : null;
        var obraSocial = liquidacion?.Total is { } total && antesDeObraSocial is { } a ? a - total : (decimal?)null;

        return
        [
            new("Sumatoria de remuneraciones", sumatoriaLeida, sumatoria,
                $"Suma de las {(meses > 0 ? meses : 120)} remuneraciones actualizadas con el índice de ANSES{(conTope > 0 ? $" ({conTope} con el tope)" : "")}",
                Reglas.PromedioDeRemuneraciones),
            new("Haber Rel. Dep. (promedio)", promedioLeido, promedio?.Promedio,
                sumatoria is { } s && meses > 0 ? $"{FormatoDeTexto.Pesos(s)} ÷ {meses}, truncado a centavos" : "Sumatoria ÷ 120, truncado a centavos",
                Reglas.PromedioDeRemuneraciones),
            new("PBU", liquidacion?.Pbu, haber?.Datos.Pbu,
                haber?.Datos.PrimerMes is { } m ? $"Valor oficial de la PBU de {m:MM/yyyy}" : "Valor oficial de la PBU del primer mes",
                Reglas.ValoresMensuales),
            Prestacion("PC", liquidacion?.Pc, control?.Pc),
            Prestacion("PAP", liquidacion?.Pap, control?.Pap),
            new("Zona austral", liquidacion?.ZonaAustral ?? (liquidacion is null ? null : 0m), primerMes?.BonificacionZonaAustral,
                haber?.Datos.ZonaAustral == true ? "Bonificación por zona austral sobre el haber" : "Sin zona austral",
                Reglas.HaberMensual),
            new("Descuento por el haber máximo (Ley 24.463)", liquidacion?.DescuentoLey24463 is { } d ? Math.Abs(d) : (liquidacion is null ? null : 0m),
                primerMes?.DescuentoTopeMaximo,
                primerMes is { } p ? $"Lo que supera el haber máximo al pago ({FormatoDeTexto.Pesos(p.HaberMaximoAlPago)})" : "Lo que supera el haber máximo al pago",
                Reglas.HaberMensual),
            new("Haber antes de obra social", antesDeObraSocial, primerMes?.HaberAntesDeObraSocial,
                "PBU + PC + PAP + complemento al mínimo + zona austral − descuento por el haber máximo (en el PRPA, la suma de sus conceptos)",
                Reglas.HaberMensual),
            new("Total impreso en el PRPA", liquidacion?.Total, null,
                obraSocial is { } os && antesDeObraSocial is > 0m
                    ? $"Haber antes de obra social menos {FormatoDeTexto.Pesos(os)} de descuentos ({os / antesDeObraSocial.Value * 100m:0.##} % del haber): la obra social de ANSES, que el programa no calcula (pregunta REA-10)"
                    : "Haber menos los descuentos de obra social, que el programa no calcula (pregunta REA-10)",
                Reglas.HaberMensual, Informativo: true),
        ];
    }

    // 1,5 % por año (Ley 24.241, arts. 24 y 30), tomado del motor para no repetir el número.
    private static readonly string Porcentaje =
        (ControlDelDetalle.PorcentajePorAnio * 100m).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + " %";

    private static RenglonDeLaComparacion Prestacion(string nombre, decimal? leida, PrestacionRecalculada? p)
    {
        var formula = p is null
            ? $"{Porcentaje} × años computables × promedio del tramo"
            : $"{Porcentaje} × {p.AniosComputables} años × {FormatoDeTexto.Pesos(Math.Round(p.Promedio, 2, MidpointRounding.ToZero))}, truncado a centavos" +
              (p.TopeAplicado ? $"; supera el tope de la PC y queda en {FormatoDeTexto.Pesos(p.Calculada)}" : "");
        return new(nombre, leida, p?.Calculada, formula, Reglas.ControlDelDetalle);
    }
}
