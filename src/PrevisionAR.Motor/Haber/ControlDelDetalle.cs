using PrevisionAR.Motor.Computo;
using static PrevisionAR.Motor.FormatoDeTexto;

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
    /// La PAP no tiene tope de años: Decreto 679/95 (considerandos y reglamentación del art. 30) no fija límite.
    /// A VALIDAR (pregunta P-36): el abogado mencionó un tope de 35 años.
    /// </summary>
    public static int? TopeDeAniosPap => null;

    /// <summary>
    /// Fracción de meses que suma un año: "fracción mayor de seis meses" (Ley 24.241, art. 24 inc. a).
    /// A VALIDAR (pregunta P-42): con 6 meses exactos no suma (lo dice la ley y lo hace BlueCorp en CD-003).
    /// </summary>
    public const int MesesDeFraccionQueNoSuman = 6;

    /// <summary>Res. SSS 6/2009, art. 14: tope de la PC = 0,208 haberes mínimos por cada año computado.</summary>
    public const decimal HaberesMinimosPorAnioTopePc = 0.208m;

    /// <summary>Decreto 313/2007: la PAP al 1,5 % rige para beneficios solicitados desde esta fecha; antes era 0,85 %.</summary>
    public static readonly DateOnly InicioDeAlcance = new(2007, 7, 1);

    /// <summary>Res. SSS 6/2009, art. 14: el tope de la PC en haberes mínimos rige desde esta fecha.</summary>
    public static readonly DateOnly InicioTopePc = new(2009, 3, 1);

    private const int MesesPorAnio = ConvencionDeComputo.MesesPorAnio;

    /// <summary>Recalcula la PC y la PAP del detalle y las compara con lo liquidado.</summary>
    /// <exception cref="DetalleDelBeneficioInvalidoException">Si hay meses o importes fuera de rango, o falta el promedio de una clase con meses.</exception>
    public static ResultadoControlDelDetalle Controlar(DetalleDelBeneficio detalle)
    {
        ArgumentNullException.ThrowIfNull(detalle);

        // Primero el alcance: si el beneficio está fuera de esta regla, se avisa eso aunque los datos tengan errores.
        if (detalle.FechaDeSolicitud < InicioDeAlcance)
        {
            const string motivo = "Solicitud anterior al 01/07/2007: la PAP de ese beneficio se calculaba al 0,85 % (Decreto 313/2007). Este control no lo calcula.";
            return new ResultadoControlDelDetalle(FueraDeAlcance: true, MotivoFueraDeAlcance: motivo, Pc: null, Pap: null, Explicacion: [motivo]);
        }

        Validar(detalle);

        var controlaTope = detalle.HaberMinimo is not null && detalle.FechaDeSolicitud >= InicioTopePc;
        var pc = Recalcular(
            nombre: "PC",
            tiempo: detalle.HastaJunio1994,
            detalle: detalle,
            topeDeAnios: TopeDeAniosPc,
            haberMinimo: controlaTope ? detalle.HaberMinimo : null,
            liquidada: detalle.PcLiquidada);
        var pap = Recalcular(
            nombre: "PAP",
            tiempo: detalle.DesdeJulio1994,
            detalle: detalle,
            topeDeAnios: TopeDeAniosPap,
            haberMinimo: null,
            liquidada: detalle.PapLiquidada);

        return new ResultadoControlDelDetalle(
            FueraDeAlcance: false, MotivoFueraDeAlcance: null, Pc: pc, Pap: pap, Explicacion: Explicar(detalle, pc, pap, controlaTope));
    }

    private static PrestacionRecalculada Recalcular(
        string nombre, TiempoDelDetalle tiempo, DetalleDelBeneficio detalle, int? topeDeAnios, decimal? haberMinimo, decimal? liquidada)
    {
        var meses = tiempo.TotalMeses;
        if (meses == 0)
        {
            return new PrestacionRecalculada(
                nombre, Meses: 0, AniosDelTramo: 0, AniosComputables: 0, Promedio: 0m, SinTope: 0m, Tope: null, Calculada: 0m, Liquidada: liquidada, TopeAplicado: false);
        }

        var aniosDelTramo = (meses / MesesPorAnio) + (meses % MesesPorAnio > MesesDeFraccionQueNoSuman ? 1 : 0);
        var anios = topeDeAnios is { } t ? Math.Min(aniosDelTramo, t) : aniosDelTramo;
        var promedio = Promedio(tiempo, detalle.PromedioDependencia ?? 0m, PromedioDeAutonomos(detalle).Promedio);
        var sinTope = PorcentajePorAnio * anios * promedio;
        decimal? tope = haberMinimo is { } minimo ? HaberesMinimosPorAnioTopePc * minimo * anios : null;

        // El tope se aplica antes de truncar (caso 10 de la ficha).
        var topeAplicado = tope is { } tp && sinTope > tp;
        return new PrestacionRecalculada(
            nombre,
            Meses: meses,
            AniosDelTramo: aniosDelTramo,
            AniosComputables: anios,
            Promedio: promedio,
            SinTope: Truncar(sinTope),
            Tope: tope,
            Calculada: Truncar(topeAplicado ? tope!.Value : sinTope),
            Liquidada: liquidada,
            TopeAplicado: topeAplicado);
    }

    /// <summary>
    /// Promedio del tramo ponderado por los meses de cada clase (Ley 24.241, art. 24 inc. c).
    /// A VALIDAR: los simultáneos (p) cuentan UNA vez como tiempo (Ley 18.037, art. 16, en forma supletoria) y pesan
    /// con la suma de los dos promedios (pregunta R005-P5). CD-002 cierra al centavo así.
    /// </summary>
    private static decimal Promedio(TiempoDelDetalle t, decimal dependencia, decimal autonomos)
    {
        var n = t.Dependencia.TotalMeses;
        var m = t.Autonomos.TotalMeses;
        var p = t.Simultaneos.TotalMeses;
        return ((n * dependencia) + (m * autonomos) + (p * (dependencia + autonomos))) / (n + m + p);
    }

    /// <summary>
    /// Ficha R007, criterio 13 (A VALIDAR, pregunta R009-1). El promedio de dependencia (W) es el que imprime el detalle,
    /// truncado como en R009. El de autónomos (R) sale de su sumatoria ÷ meses de autónomo del detalle (m + p de los dos
    /// tramos), redondeado, si corresponde al impreso: el impreso es ese cociente truncado, o un centavo menos cuando la
    /// sumatoria impresa quedó redondeada hacia arriba. Es la única combinación que da lo liquidado por ANSES en los dos
    /// casos mixtos conocidos (el del curso y un PRPA real; ver la ficha).
    /// </summary>
    public static (decimal Promedio, int? Meses, bool SumatoriaNoCorresponde) PromedioDeAutonomos(DetalleDelBeneficio detalle)
    {
        var meses = detalle.HastaJunio1994.Autonomos.TotalMeses + detalle.HastaJunio1994.Simultaneos.TotalMeses
                    + detalle.DesdeJulio1994.Autonomos.TotalMeses + detalle.DesdeJulio1994.Simultaneos.TotalMeses;
        return PromedioDeLaClase(detalle.PromedioAutonomos, detalle.SumatoriaAutonomos, meses);
    }

    internal static (decimal Promedio, int? Meses, bool SumatoriaNoCorresponde) PromedioDeLaClase(decimal? impreso, decimal? sumatoria, int meses)
    {
        if (impreso is not { } p || p <= 0m || sumatoria is not { } s || s <= 0m || meses <= 0)
        {
            return (impreso ?? 0m, null, false);
        }

        var cociente = Truncar(s / meses);
        if (cociente == p || cociente - 0.01m == p)
        {
            return (Math.Round(s / meses, 2, MidpointRounding.AwayFromZero), meses, false);
        }

        return (p, null, true);
    }

    private static decimal Truncar(decimal importe) => Centavos.Truncar(importe);

    private static void Validar(DetalleDelBeneficio d)
    {
        ValidarTramo("antes del 7/94", d.HastaJunio1994, d);
        ValidarTramo("desde el 7/94", d.DesdeJulio1994, d);
        ValidarImporte("El promedio de dependencia", d.PromedioDependencia, puedeSerCero: false);
        ValidarImporte("El promedio de autónomos", d.PromedioAutonomos, puedeSerCero: false);
        ValidarImporte("El haber mínimo", d.HaberMinimo, puedeSerCero: false);
        ValidarImporte("La PC liquidada", d.PcLiquidada, puedeSerCero: true);
        ValidarImporte("La PAP liquidada", d.PapLiquidada, puedeSerCero: true);
    }

    private static void ValidarImporte(string nombre, decimal? importe, bool puedeSerCero)
    {
        if (importe < 0 || (!puedeSerCero && importe == 0))
        {
            throw new DetalleDelBeneficioInvalidoException(puedeSerCero ? $"{nombre} no puede ser negativa." : $"{nombre} tiene que ser mayor que cero.");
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

        if (tiempo.Meses >= MesesPorAnio)
        {
            var total = tiempo.TotalMeses;
            throw new DetalleDelBeneficioInvalidoException(
                $"El tiempo de {clase} {tramo} tiene {tiempo.Meses} meses: los meses van de 0 a 11 " +
                $"(deberían ser {total / MesesPorAnio}a {total % MesesPorAnio}m).");
        }
    }

    private static List<string> Explicar(DetalleDelBeneficio d, PrestacionRecalculada pc, PrestacionRecalculada pap, bool controlaTope)
    {
        var lineas = new List<string>
        {
            "Se toman el tiempo y los promedios tal como figuran en el detalle del beneficio; no se actualizan remuneraciones.",
            d.SumatoriaDependencia is null || d.PromedioDependencia is null ? string.Empty
                : $"Promedio de dependencia: el que imprime el detalle, {Pesos(d.PromedioDependencia.Value)}, truncado como en el promedio de las 120 remuneraciones (criterio observado en ANSES, a validar: pregunta R009-1).",
            ExplicarSumatoria(d),
            ExplicarPrestacion(pc, "Ley 24.241, art. 24 inc. a) a c): 1,5 % por año con aportes, fracción mayor de 6 meses = 1 año, máximo 35 años"),
        };

        if (!controlaTope)
        {
            lineas.Add("No se controló el tope de la PC en haberes mínimos (Res. SSS 6/2009, art. 14): falta el haber mínimo o la solicitud es anterior al 01/03/2009.");
        }
        else if (pc.Tope is { } tope)
        {
            var cuenta = $"0,208 × {Pesos(d.HaberMinimo!.Value)} × {Anios(pc.AniosComputables)} = {Pesos(Truncar(tope))}";
            lineas.Add(pc.TopeAplicado
                ? $"Tope de la PC: {cuenta}. La PC supera el tope y queda en {Pesos(pc.Calculada)} (Res. SSS 6/2009, art. 14)."
                : $"Tope de la PC: {cuenta}. La PC no lo supera (Res. SSS 6/2009, art. 14).");
        }

        lineas.Add(ExplicarDiferencia(pc));
        lineas.Add(ExplicarPrestacion(pap, "Ley 24.241, art. 30 inc. b) y Decreto 313/2007: 1,5 % por año con aportes desde 7/94, igual metodología que la PC; sin tope de años (Decreto 679/95)"));
        lineas.Add(ExplicarDiferencia(pap));
        lineas.Add("Los importes se truncan a centavos (criterio observado en ANSES, a validar).");
        lineas.RemoveAll(string.IsNullOrEmpty);
        return lineas;
    }

    private static string ExplicarSumatoria(DetalleDelBeneficio d)
    {
        var (promedio, meses, noCorresponde) = PromedioDeAutonomos(d);
        if (noCorresponde)
        {
            return $"La sumatoria de autónomos ({Pesos(d.SumatoriaAutonomos!.Value)}) no corresponde al promedio impreso ({Pesos(d.PromedioAutonomos!.Value)}) " +
                   "con los meses de autónomo del detalle: se usa el promedio impreso. Revise la sumatoria y el tiempo.";
        }

        if (meses is not { } k)
        {
            return string.Empty;
        }

        var cuenta = $"Promedio de autónomos: sumatoria {Pesos(d.SumatoriaAutonomos!.Value)} ÷ {k} meses de autónomo = {Pesos(promedio)}";
        return promedio == d.PromedioAutonomos
            ? $"{cuenta}, igual al que imprime el detalle."
            : $"{cuenta}, redondeado a centavos; el detalle imprime {Pesos(d.PromedioAutonomos!.Value)} " +
              "(criterio observado en ANSES, a validar: pregunta R009-1).";
    }

    private static string ExplicarPrestacion(PrestacionRecalculada p, string norma)
    {
        if (p.Meses == 0)
        {
            return $"{p.Nombre}: sin meses en el tramo, la prestación es cero ({norma}).";
        }

        var anios = p.TopeDeAniosAplicado
            ? $"{p.AniosDelTramo} años, con el tope de {p.AniosComputables}"
            : $"{Anios(p.AniosComputables)} computable{(p.AniosComputables == 1 ? "" : "s")}";
        return $"{p.Nombre}: {p.Meses} meses = {anios}; promedio {Pesos(Math.Round(p.Promedio, 2))}; " +
               $"1,5 % × {p.AniosComputables} × promedio = {Pesos(p.SinTope)} ({norma}).";
    }

    private static string Anios(int anios) => anios == 1 ? "1 año" : $"{anios} años";

    private static string ExplicarDiferencia(PrestacionRecalculada p)
    {
        if (p.DiferenciaEnTexto is not { } diferencia)
        {
            return string.Empty;
        }

        return $"{p.Nombre} calculada: {Pesos(p.Calculada)}. Liquidada por ANSES: {Pesos(p.Liquidada!.Value)}. Diferencia: {diferencia}.";
    }
}
