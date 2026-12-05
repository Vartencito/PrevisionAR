using System.Globalization;

namespace PrevisionAR.Motor.Haber;

/// <summary>
/// R007 — Control del detalle del beneficio: recalcula la PC y la PAP con los datos del detalle de ANSES
/// y marca las diferencias. No actualiza remuneraciones ni calcula promedios: los toma del detalle.
/// Ficha: docs/normativa/R007-control-detalle-del-beneficio.md
/// </summary>
public static class ControlDelDetalle
{
    /// <summary>Ley 24.241, arts. 24 y 30: 1,5 % por año computable.</summary>
    public const decimal PorcentajePorAnio = 0.015m;

    /// <summary>Ley 24.241, art. 24 inc. a) (según Ley 26.417, art. 12): la PC computa como máximo 35 años.</summary>
    public const int TopeDeAniosPc = 35;

    /// <summary>
    /// Fracción de meses que suma un año: "fracción mayor de seis meses" (Ley 24.241, art. 24 inc. a).
    /// A VALIDAR (pregunta P-42): con 6 meses exactos no suma (lo dice la ley y lo hace BlueCorp en CD-003).
    /// </summary>
    public const int MesesDeFraccionQueNoSuman = 6;

    /// <summary>Res. SSS 6/2009: tope de la PC = 0,208 haberes mínimos por cada año computado.</summary>
    public const decimal HaberesMinimosPorAnioTopePc = 0.208m;

    /// <summary>Decreto 313/2007: la PAP al 1,5 % rige para beneficios solicitados desde esta fecha; antes era 0,85 %.</summary>
    public static readonly DateOnly InicioDeAlcance = new(2007, 7, 1);

    /// <summary>Res. SSS 6/2009: el tope de la PC en haberes mínimos rige desde esta fecha.</summary>
    public static readonly DateOnly InicioTopePc = new(2009, 3, 1);

    /// <summary>Recalcula la PC y la PAP del detalle y las compara con lo liquidado.</summary>
    /// <exception cref="DetalleDelBeneficioInvalidoException">Si hay meses fuera de rango o falta el promedio de una clase con meses.</exception>
    public static ResultadoControlDelDetalle Controlar(DetalleDelBeneficio detalle)
    {
        ArgumentNullException.ThrowIfNull(detalle);
        Validar(detalle);

        if (detalle.FechaDeSolicitud < InicioDeAlcance)
        {
            const string motivo = "Solicitud anterior al 01/07/2007: la PAP de ese beneficio se calculaba al 0,85 % (Decreto 313/2007). Este control no lo calcula.";
            return new ResultadoControlDelDetalle(true, motivo, null, null, [motivo]);
        }

        var controlaTope = detalle.HaberMinimo is not null && detalle.FechaDeSolicitud >= InicioTopePc;
        var pc = Recalcular("PC", detalle.HastaJunio1994, detalle, TopeDeAniosPc, controlaTope ? detalle.HaberMinimo : null, detalle.PcLiquidada);
        var pap = Recalcular("PAP", detalle.DesdeJulio1994, detalle, topeDeAnios: null, haberMinimo: null, detalle.PapLiquidada);

        return new ResultadoControlDelDetalle(false, null, pc, pap, Explicar(detalle, pc, pap, controlaTope));
    }

    private static PrestacionRecalculada Recalcular(
        string nombre, TiempoDelDetalle tiempo, DetalleDelBeneficio detalle, int? topeDeAnios, decimal? haberMinimo, decimal? liquidada)
    {
        var meses = tiempo.TotalMeses;
        if (meses == 0)
        {
            return new PrestacionRecalculada(nombre, 0, 0, 0m, 0m, liquidada, TopeAplicado: false);
        }

        var anios = AniosComputables(meses, topeDeAnios);
        var promedio = Promedio(tiempo, detalle.PromedioDependencia ?? 0m, detalle.PromedioAutonomos ?? 0m);
        var prestacion = PorcentajePorAnio * anios * promedio;

        var topeAplicado = false;
        if (haberMinimo is { } minimo)
        {
            var tope = HaberesMinimosPorAnioTopePc * minimo * anios;
            if (prestacion > tope)
            {
                prestacion = tope;
                topeAplicado = true;
            }
        }

        return new PrestacionRecalculada(nombre, meses, anios, promedio, Truncar(prestacion), liquidada, topeAplicado);
    }

    /// <summary>Años enteros; una fracción mayor de 6 meses suma un año. Con tope, si corresponde.</summary>
    private static int AniosComputables(int meses, int? tope)
    {
        var anios = (meses / 12) + (meses % 12 > MesesDeFraccionQueNoSuman ? 1 : 0);
        return tope is { } t ? Math.Min(anios, t) : anios;
    }

    /// <summary>
    /// Promedio del tramo ponderado por los meses de cada clase (Ley 24.241, art. 24 inc. c). Los simultáneos pesan
    /// con la suma de los dos promedios (A VALIDAR, pregunta R005-P5; CD-002 cierra al centavo así).
    /// </summary>
    private static decimal Promedio(TiempoDelDetalle t, decimal dependencia, decimal autonomos)
    {
        var n = t.Dependencia.TotalMeses;
        var m = t.Autonomos.TotalMeses;
        var p = t.Simultaneos.TotalMeses;
        return ((n * dependencia) + (m * autonomos) + (p * (dependencia + autonomos))) / (n + m + p);
    }

    /// <summary>Trunca a centavos. A VALIDAR (pregunta P-35): cinco cuentas de ANSES dan truncado, ninguna redondeado.</summary>
    private static decimal Truncar(decimal importe) => Math.Round(importe, 2, MidpointRounding.ToZero);

    private static void Validar(DetalleDelBeneficio d)
    {
        ValidarTramo("antes del 7/94", d.HastaJunio1994, d);
        ValidarTramo("desde el 7/94", d.DesdeJulio1994, d);
        if (d.HaberMinimo is <= 0)
        {
            throw new DetalleDelBeneficioInvalidoException("El haber mínimo tiene que ser mayor que cero.");
        }
    }

    private static void ValidarTramo(string tramo, TiempoDelDetalle t, DetalleDelBeneficio d)
    {
        ValidarTiempo(tramo, "dependencia", t.Dependencia);
        ValidarTiempo(tramo, "autónomos", t.Autonomos);
        ValidarTiempo(tramo, "simultáneos", t.Simultaneos);

        var usaDependencia = t.Dependencia.TotalMeses > 0 || t.Simultaneos.TotalMeses > 0;
        var usaAutonomos = t.Autonomos.TotalMeses > 0 || t.Simultaneos.TotalMeses > 0;
        if (usaDependencia && d.PromedioDependencia is null)
        {
            throw new DetalleDelBeneficioInvalidoException($"Hay meses en dependencia {tramo} pero falta el promedio de dependencia (\"Haber Rel. Dep.\").");
        }

        if (usaAutonomos && d.PromedioAutonomos is null)
        {
            throw new DetalleDelBeneficioInvalidoException($"Hay meses de autónomos {tramo} pero falta el promedio de autónomos (\"Haber Autónomos\").");
        }
    }

    private static void ValidarTiempo(string tramo, string clase, AniosYMeses tiempo)
    {
        if (tiempo.Anios < 0 || tiempo.Meses < 0)
        {
            throw new DetalleDelBeneficioInvalidoException($"El tiempo de {clase} {tramo} no puede ser negativo.");
        }

        if (tiempo.Meses > 11)
        {
            throw new DetalleDelBeneficioInvalidoException(
                $"El tiempo de {clase} {tramo} tiene {tiempo.Meses} meses: los meses van de 0 a 11 (12 meses son un año más).");
        }
    }

    private static List<string> Explicar(DetalleDelBeneficio d, PrestacionRecalculada pc, PrestacionRecalculada pap, bool controlaTope)
    {
        var lineas = new List<string>
        {
            "Se toman el tiempo y los promedios tal como figuran en el detalle del beneficio; no se actualizan remuneraciones.",
            ExplicarPrestacion(pc, "Ley 24.241, art. 24 inc. a) a c): 1,5 % por año con aportes, fracción mayor de 6 meses = 1 año, máximo 35 años"),
            ExplicarPrestacion(pap, "Ley 24.241, art. 30 inc. b) y Decreto 313/2007: 1,5 % por año con aportes desde 7/94, igual metodología que la PC"),
        };

        if (controlaTope)
        {
            lineas.Add(pc.TopeAplicado
                ? $"La PC supera el tope de 0,208 haberes mínimos por año ({Pesos(d.HaberMinimo!.Value)} de haber mínimo): se aplica el tope (Res. SSS 6/2009)."
                : "La PC no supera el tope de 0,208 haberes mínimos por año (Res. SSS 6/2009).");
        }
        else
        {
            lineas.Add("No se controló el tope de la PC en haberes mínimos (Res. SSS 6/2009): falta el haber mínimo o la solicitud es anterior al 01/03/2009.");
        }

        lineas.Add("Los importes se truncan a centavos (criterio observado en ANSES, a validar).");
        return lineas;
    }

    private static string ExplicarPrestacion(PrestacionRecalculada p, string norma)
    {
        if (p.Meses == 0)
        {
            return $"{p.Nombre}: sin meses en el tramo, la prestación es cero ({norma}).";
        }

        var texto = $"{p.Nombre}: {p.Meses} meses = {p.AniosComputables} años computables; promedio {Pesos(Math.Round(p.Promedio, 2))}; " +
                    $"1,5 % × {p.AniosComputables} × promedio = {Pesos(p.Calculada)} ({norma}).";
        if (p.Diferencia is { } diferencia)
        {
            texto += $" Liquidado por ANSES: {Pesos(p.Liquidada!.Value)}. Diferencia: {Pesos(diferencia)}" +
                     (diferencia > 0 ? " a favor del beneficiario." : diferencia < 0 ? " en contra del beneficiario." : ".");
        }

        return texto;
    }

    /// <summary>Importe con formato argentino fijo (1.234,56), sin depender de la configuración regional.</summary>
    private static string Pesos(decimal importe) =>
        "$ " + importe.ToString("#,0.00", CultureInfo.InvariantCulture).Replace(",", "\u0001", StringComparison.Ordinal)
            .Replace(".", ",", StringComparison.Ordinal).Replace("\u0001", ".", StringComparison.Ordinal);
}
