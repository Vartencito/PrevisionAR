using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Un dato del PRPA al lado del que calcula el programa, con la fórmula. Las dos columnas se comparan al centavo: así
/// el abogado ve, valor por valor, si el programa llega a lo que liquidó ANSES (ADR 0027).
/// </summary>
/// <param name="Dato">Nombre del dato, como lo imprime el PRPA.</param>
/// <param name="Leido">
/// Lo que dice el PRPA; null si no se leyó. Sumatoria, promedio, PC y PAP son lo que quedó en el campo (con la corrección
/// del abogado, si la hizo); PBU, zona austral, descuento y total, lo leído de la liquidación tal cual.
/// </param>
/// <param name="Calculado">Lo que calcula el programa; null si todavía no se pudo calcular.</param>
/// <param name="Formula">Cómo se calcula, con los números del caso.</param>
/// <param name="Ficha">Ficha normativa del cálculo.</param>
/// <param name="SinComparar">
/// Por qué este renglón no se compara (se muestra, pero no cuenta como coincidencia): dato solo informativo, importe
/// completado con el total o liquidación que no cierra. Null: se compara.
/// </param>
public sealed record RenglonDeLaComparacion(
    string Dato, decimal? Leido, decimal? Calculado, string Formula, string Ficha, string? SinComparar = null)
{
    /// <summary>Calculado − leído; null si falta uno de los dos. Exacto: los dos ya vienen cortados a centavos.</summary>
    public decimal? Diferencia => Leido is { } l && Calculado is { } c ? c - l : null;

    /// <summary>Si se compara y coinciden al centavo.</summary>
    public bool Coincide => SinComparar is null && Diferencia == 0m;

    /// <summary>"Coincide", "Difiere en $ x", "No se leyó del PRPA", "Sin calcular" o el motivo de no comparar.</summary>
    public string Estado => SinComparar ?? (Leido, Calculado, Diferencia) switch
    {
        (null, _, _) => "No se leyó del PRPA",
        (_, null, _) => "Sin calcular",
        (_, _, 0m) => "Coincide",
        (_, _, var d) => $"Difiere en {(d > 0m ? "+" : "−")} {FormatoDeTexto.Pesos(Math.Abs(d!.Value))}",
    };
}

/// <summary>
/// Arma la tabla "Lo que dice el PRPA y lo que calcula el programa": sumatoria, promedio, PBU, PC, PAP, zona austral,
/// descuento por el haber máximo y haber antes de obra social. Puro: recibe lo leído y los resultados del motor; no
/// calcula nada nuevo.
/// </summary>
public static class ComparacionConElPrpa
{
    public const string SoloInformativo = "Solo informativo";

    public const string NoCierra = "Sin verificar: la liquidación leída no suma el total impreso";

    public const string Completado = "Sin verificar: completado con el total impreso";

    /// <param name="sumatoriaLeida">Campo "Sumatoria" de la pantalla.</param>
    /// <param name="promedioLeido">Campo "Haber Rel. Dep." de la pantalla.</param>
    /// <param name="pcLeida">Campo "PC liquidada" de la pantalla.</param>
    /// <param name="papLeida">Campo "PAP liquidada" de la pantalla.</param>
    /// <param name="liquidacion">Liquidación mensual leída del PRPA; null si no se leyó.</param>
    /// <param name="promedio">Promedio calculado (R009).</param>
    /// <param name="control">Control de la PC y la PAP (R007).</param>
    /// <param name="haber">Haber al pago (R012).</param>
    public static IReadOnlyList<RenglonDeLaComparacion> Armar(
        decimal? sumatoriaLeida, decimal? promedioLeido, decimal? pcLeida, decimal? papLeida, LiquidacionLeida? liquidacion,
        ResultadoDelPromedio? promedio, ResultadoControlDelDetalle? control, HaberAlPagoCalculado? haber)
    {
        var meses = promedio?.Detalle.Count ?? 0;
        // Como R009 (ResultadoDelPromedio.DiferenciaDeSuma): ANSES imprime la sumatoria cortada al centavo
        // ("…,6400" cuando la suma exacta es "…,6447"), así que la del programa se muestra y compara truncada.
        decimal? sumatoria = promedio?.Suma is { } suma ? Math.Round(suma, 2, MidpointRounding.ToZero) : null;
        var conTope = promedio?.Detalle.Count(m => m.TopeAplicado) ?? 0;
        var primerMes = haber?.PrimerMes;

        // Lo que no se pudo verificar contra el total impreso no puede decir "Coincide": podría coincidir con un error.
        var completado = liquidacion?.Completado;
        var noCierra = liquidacion is { CierraConElTotal: false } && completado is null ? NoCierra : null;
        var delTotal = noCierra ?? (completado is null ? null : Completado);

        // El TOTAL impreso ya descontó la obra social, que el programa no calcula (pregunta REA-10). Lo comparable es el
        // haber antes de obra social: la suma de los conceptos leídos (el lector no lee el complemento al mínimo).
        decimal? antesDeObraSocial = liquidacion is { Pbu: { } pbu, Pc: { } pc, Pap: { } pap }
            ? pbu + pc + pap + (liquidacion.ZonaAustral ?? 0m) - Math.Abs(liquidacion.DescuentoLey24463 ?? 0m)
            : null;
        var descuentos = liquidacion?.Total is { } total && antesDeObraSocial is { } a ? a - total : (decimal?)null;

        return
        [
            new("Sumatoria de remuneraciones", sumatoriaLeida, sumatoria,
                $"Suma de las {(meses > 0 ? meses : 120)} remuneraciones actualizadas con el índice de ANSES{(conTope > 0 ? $" ({conTope} con el tope)" : "")}, truncada a centavos",
                Reglas.PromedioDeRemuneraciones),
            new("Haber Rel. Dep. (promedio)", promedioLeido, promedio?.Promedio,
                sumatoria is { } s && meses > 0 ? $"{FormatoDeTexto.Pesos(s)} ÷ {meses}, truncado a centavos" : "Sumatoria ÷ 120, truncado a centavos",
                Reglas.PromedioDeRemuneraciones),
            new("PBU", liquidacion?.Pbu, haber?.Datos.Pbu,
                haber?.Datos.PrimerMes is { } m ? $"Valor oficial de la PBU de {m:MM/yyyy}" : "Valor oficial de la PBU del primer mes",
                Reglas.ValoresMensuales),
            Prestacion("PC", pcLeida, control?.Pc, completado == "PC" ? Completado : null),
            Prestacion("PAP", papLeida, control?.Pap, completado == "PAP" ? Completado : null),
            new("Zona austral", liquidacion?.ZonaAustral ?? (liquidacion is null ? null : 0m), primerMes?.BonificacionZonaAustral,
                haber?.Datos.ZonaAustral == true ? "Bonificación por zona austral sobre el haber" : "Sin zona austral",
                Reglas.HaberMensual, noCierra),
            new("Descuento por el haber máximo (Ley 24.463)", liquidacion?.DescuentoLey24463 is { } d ? Math.Abs(d) : (liquidacion is null ? null : 0m),
                primerMes?.DescuentoTopeMaximo,
                primerMes is { } p ? $"Lo que supera el haber máximo al pago ({FormatoDeTexto.Pesos(p.HaberMaximoAlPago)})" : "Lo que supera el haber máximo al pago",
                Reglas.HaberMensual, noCierra),
            new("Haber antes de obra social", antesDeObraSocial, primerMes?.HaberAntesDeObraSocial,
                "PBU + PC + PAP + complemento al mínimo + zona austral − descuento por el haber máximo. En el PRPA, la suma de " +
                "los conceptos leídos (sin el complemento al mínimo, que el programa no lee)",
                Reglas.HaberMensual, delTotal),
            new("Total impreso en el PRPA", liquidacion?.Total, null,
                delTotal is null && descuentos is >= 0m && antesDeObraSocial is > 0m
                    ? $"Haber antes de obra social menos {FormatoDeTexto.Pesos(descuentos.Value)} de descuentos, entre ellos la obra social " +
                      $"({descuentos.Value / antesDeObraSocial.Value * 100m:0.##} % del haber). El programa no los calcula (pregunta REA-10)"
                    : "Haber menos los descuentos, entre ellos la obra social, que el programa no calcula (pregunta REA-10)",
                Reglas.HaberMensual, SoloInformativo),
        ];
    }

    /// <summary>
    /// La frase de arriba de la tabla. Todo coincide solo si no hay diferencias, ni datos sin leer o sin calcular, ni
    /// importes sin verificar.
    /// </summary>
    public static (bool TodoCoincide, string Texto) Resumen(IReadOnlyList<RenglonDeLaComparacion> renglones)
    {
        ArgumentNullException.ThrowIfNull(renglones);
        var comparables = renglones.Where(r => r.SinComparar is null).ToList();
        var coinciden = comparables.Count(r => r.Coincide);
        var difieren = comparables.Count(r => r.Diferencia is not null && !r.Coincide);
        var faltan = comparables.Count - coinciden - difieren;
        var sinVerificar = renglones.Count(r => r.SinComparar is not null && r.SinComparar != SoloInformativo);

        var partes = new List<string>
        {
            coinciden == comparables.Count
                ? $"Los {coinciden} valores comparados coinciden al centavo con los del PRPA."
                : $"Coinciden al centavo {coinciden} de {comparables.Count} valores.",
        };
        if (difieren > 0)
        {
            partes.Add($"{difieren} {(difieren == 1 ? "difiere" : "difieren")}: revise ese dato contra el PDF (puede estar mal leído) o el criterio del cálculo.");
        }

        if (faltan > 0)
        {
            partes.Add($"{faltan} sin leer o sin calcular todavía.");
        }

        if (sinVerificar > 0)
        {
            partes.Add($"{sinVerificar} sin verificar contra el total impreso: revíselos contra el PDF.");
        }

        return (difieren == 0 && faltan == 0 && sinVerificar == 0, string.Join(" ", partes));
    }

    // 1,5 % por año (Ley 24.241, arts. 24 y 30), tomado del motor para no repetir el número.
    private static readonly string Porcentaje =
        (ControlDelDetalle.PorcentajePorAnio * 100m).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + " %";

    private static RenglonDeLaComparacion Prestacion(string nombre, decimal? leida, PrestacionRecalculada? p, string? sinComparar)
    {
        // El motor usa el promedio sin cortar (ponderado si hay servicios mixtos); acá se muestra truncado a centavos.
        var formula = p is null
            ? $"{Porcentaje} × años computables × promedio del tramo"
            : $"{Porcentaje} × {p.AniosComputables} años × {FormatoDeTexto.Pesos(Math.Round(p.Promedio, 2, MidpointRounding.ToZero))} " +
              "(promedio del tramo, mostrado a centavos), truncado a centavos" +
              (p.TopeAplicado ? $"; supera el tope de la PC y queda en {FormatoDeTexto.Pesos(p.Calculada)}" : "");
        return new(nombre, leida, p?.Calculada, formula, Reglas.ControlDelDetalle, sinComparar);
    }
}
