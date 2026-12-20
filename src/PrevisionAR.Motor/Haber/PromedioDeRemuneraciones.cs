using PrevisionAR.Motor.Modelo;
using static PrevisionAR.Motor.FormatoDeTexto;

namespace PrevisionAR.Motor.Haber;

/// <summary>
/// R009 — Promedio de las 120 remuneraciones actualizadas, para probar el cálculo de ANSES al centavo.
/// Usa el importe actualizado de cada mes tal como lo informa ANSES en el PRPA (o el coeficiente que cargue el abogado): no elige ni publica índices.
/// Ficha: docs/normativa/R009-promedio-de-remuneraciones.md
/// </summary>
public static class PromedioDeRemuneraciones
{
    /// <summary>Decreto 679/95, reglamentación del art. 24: los 10 años son 120 meses con remuneraciones.</summary>
    public const int MesesDelPromedio = 120;

    // El mismo rango que el resto del motor (FechasAdmitidas).
    private static readonly int AnioMinimo = FechasAdmitidas.Minima.Year;
    private static readonly int AnioMaximo = FechasAdmitidas.Maxima.Year;

    /// <summary>Calcula el promedio, o dice qué impide calcularlo.</summary>
    public static ResultadoDelPromedio Calcular(DatosDelPromedio datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        var problemas = Problemas(datos);
        if (problemas.Count > 0)
        {
            return new ResultadoDelPromedio(Promedio: null, datos.PromedioAnses, Detalle: [], problemas, Explicacion: problemas)
            {
                SumatoriaAnses = datos.SumatoriaAnses,
            };
        }

        var (rentas, _) = MesesSimultaneos.RentasPorMes(datos.Autonomos);
        var (usados, afuera) = MasRecientes(datos.Meses);
        var detalle = usados
            .GroupBy(m => (m.Anio, m.Mes))
            .OrderBy(g => g.Key.Anio).ThenBy(g => g.Key.Mes)
            .Select(g => Actualizar(g.ToList(), datos.Tope, rentas.TryGetValue(g.Key, out var renta) ? renta : null))
            .ToList();

        // A VALIDAR (pregunta R009-1): se trunca solo el promedio, no cada mes. Es lo que cierra en CD-001 y CD-004.
        var promedio = Centavos.Truncar(detalle.Sum(m => m.Computada) / MesesDelPromedio);
        var resultado = new ResultadoDelPromedio(promedio, datos.PromedioAnses, detalle, Problemas: [], Explicacion: [])
        {
            SumatoriaAnses = datos.SumatoriaAnses,
            Autonomos = rentas.Count == 0 ? null : Autonomos(datos, detalle, rentas),
        };
        return resultado with { Explicacion = Explicar(datos, resultado, afuera) };
    }

    /// <summary>
    /// Ficha R009, criterio 5: el promedio es de los diez años inmediatamente anteriores al cese (Ley 24.241, art. 24
    /// inc. a). Si se cargan más de 120 meses distintos (el PRPA puede listar uno de más), se usan los 120 más recientes
    /// y se dice cuáles quedan afuera.
    /// </summary>
    private static (IReadOnlyList<RemuneracionMensual> Usados, IReadOnlyList<(int Anio, int Mes)> Afuera) MasRecientes(IReadOnlyList<RemuneracionMensual> meses)
    {
        var distintos = meses.Select(m => (m.Anio, m.Mes)).Distinct().OrderBy(m => m.Anio).ThenBy(m => m.Mes).ToList();
        var afuera = distintos.Take(Math.Max(0, distintos.Count - MesesDelPromedio)).ToList();
        var fuera = afuera.ToHashSet();
        return (meses.Where(m => !fuera.Contains((m.Anio, m.Mes))).ToList(), afuera);
    }

    /// <summary>
    /// Un mes con todas sus remuneraciones. La actualizada del mes es la suma de las actualizadas de cada remuneración
    /// (el importe del PRPA, o remuneración × coeficiente). Decreto 679/95, art. 24, ap. 3: con pluriempleo el tope se
    /// aplica a la suma del mes, y no rige antes de 02/1994. En un mes simultáneo con autónomo, el tope se reemplaza por
    /// el recorte proporcional de R022.
    /// A VALIDAR (pregunta R009-2): el tope se aplica a la remuneración ya actualizada, mes por mes.
    /// </summary>
    private static MesActualizado Actualizar(List<RemuneracionMensual> lineas, decimal? tope, decimal? renta)
    {
        var actualizada = lineas.Sum(m => m.ActualizadaInformada ?? m.Remuneracion * m.Coeficiente);
        var mes = lineas.Count == 1 ? lineas[0] : Juntar(lineas, actualizada);
        var conTope = MesesSimultaneos.TieneTope(mes.Anio, mes.Mes);
        if (tope is { } t && conTope && renta is { } a && actualizada + a > t)
        {
            var (dependencia, rentaComputada) = MesesSimultaneos.Recortar(actualizada, a, t);
            return new MesActualizado(mes, actualizada, dependencia, TopeAplicado: false)
            {
                Lineas = lineas, Renta = a, RentaComputada = rentaComputada, RecorteSimultaneo = true,
            };
        }

        var supera = tope is { } tp && actualizada > tp;
        var topeAplicado = supera && conTope;
        return new MesActualizado(mes, actualizada, topeAplicado ? tope!.Value : actualizada, topeAplicado)
        {
            Lineas = lineas, Renta = renta, RentaComputada = renta, ExentoDelTope = supera && !conTope,
        };
    }

    // Para mostrar el mes como uno solo: originales sumadas y actualizadas sumadas; el coeficiente queda deducido.
    private static RemuneracionMensual Juntar(List<RemuneracionMensual> lineas, decimal actualizada)
    {
        var original = lineas.Sum(m => m.Remuneracion);
        return new RemuneracionMensual(lineas[0].Anio, lineas[0].Mes, original, actualizada / original)
        {
            ActualizadaInformada = lineas.All(m => m.ActualizadaInformada is not null) ? actualizada : null,
        };
    }

    // Ficha R022: la suma de las rentas de todos los meses de autónomo, con el recorte en los meses simultáneos.
    private static ResultadoDeAutonomos Autonomos(DatosDelPromedio datos, List<MesActualizado> detalle, IReadOnlyDictionary<(int Anio, int Mes), decimal> rentas)
    {
        var simultaneos = detalle.Where(m => m.Renta is not null).ToDictionary(m => (m.Mes.Anio, m.Mes.Mes));
        var suma = rentas.Sum(r => simultaneos.TryGetValue(r.Key, out var mes) ? mes.RentaComputada!.Value : r.Value);
        return new ResultadoDeAutonomos(
            suma, rentas.Count, Centavos.Truncar(suma / rentas.Count), simultaneos.Count, simultaneos.Values.Count(m => m.RecorteSimultaneo))
        {
            SumatoriaAnses = datos.SumatoriaAutonomosAnses,
            PromedioAnses = datos.PromedioAutonomosAnses,
            Periodos = datos.Autonomos,
        };
    }

    private static List<string> Problemas(DatosDelPromedio datos)
    {
        var problemas = new List<string>();
        // Ficha R009, criterio 11: con pluriempleo un mes tiene más de una remuneración; se cuentan los meses distintos.
        var cantidad = datos.Meses.Select(m => (m.Anio, m.Mes)).Distinct().Count();
        if (cantidad < MesesDelPromedio)
        {
            var faltan = MesesDelPromedio - cantidad;
            // Pregunta R005-P4 y P-45: no hay criterio confirmado para dividir con menos de 120 meses, así que no se calcula.
            problemas.Add($"{(faltan == 1 ? "Falta 1 mes" : $"Faltan {faltan} meses")} para llegar a {MesesDelPromedio} " +
                          "(pregunta R005-P4: con menos de 120 meses no se supone cómo divide ANSES).");
        }

        foreach (var mes in datos.Meses.Where(m => m.Mes is < 1 or > 12))
        {
            problemas.Add($"El mes {mes.MesYAnio} no existe.");
        }

        // Ningún aporte al SIPA es anterior a 1900 ni posterior a 2100: un año así es un error de tipeo.
        foreach (var mes in datos.Meses.Where(m => m.Anio < AnioMinimo || m.Anio > AnioMaximo))
        {
            problemas.Add($"{mes.MesYAnio}: el año tiene que estar entre {AnioMinimo} y {AnioMaximo}.");
        }

        foreach (var mes in datos.Meses)
        {
            if (mes.Remuneracion <= 0m)
            {
                problemas.Add($"{mes.MesYAnio}: la remuneración tiene que ser mayor que cero.");
            }

            if (mes.ActualizadaInformada is { } informada)
            {
                if (informada <= 0m)
                {
                    problemas.Add($"{mes.MesYAnio}: el importe actualizado tiene que ser mayor que cero.");
                }
            }
            else if (mes.Coeficiente <= 0m)
            {
                problemas.Add($"{mes.MesYAnio}: el coeficiente tiene que ser mayor que cero.");
            }
        }

        if (datos.Tope <= 0m)
        {
            problemas.Add("El tope tiene que ser mayor que cero.");
        }

        if (datos.SumatoriaAnses <= 0m)
        {
            problemas.Add("La sumatoria de ANSES tiene que ser mayor que cero.");
        }

        if (datos.PromedioAnses <= 0m)
        {
            problemas.Add("El promedio de ANSES tiene que ser mayor que cero.");
        }

        if (datos.SumatoriaAutonomosAnses <= 0m || datos.PromedioAutonomosAnses <= 0m)
        {
            problemas.Add("La sumatoria y el promedio de autónomos de ANSES tienen que ser mayores que cero.");
        }

        problemas.AddRange(MesesSimultaneos.RentasPorMes(datos.Autonomos).Problemas);

        return problemas;
    }

    private static string ComoSeActualiza(IReadOnlyList<MesActualizado> detalle)
    {
        var lineas = detalle.SelectMany(m => m.Lineas).ToList();
        var informadas = lineas.Count(m => m.ActualizadaInformada is not null);
        const string norma = "(Ley 26.417, art. 2)";
        return informadas switch
        {
            0 => $"Cada remuneración se multiplica por el coeficiente de actualización que informa ANSES para ese mes {norma}.",
            _ when informadas == lineas.Count => $"Se usa el importe actualizado que informa ANSES en el PRPA para cada mes, tal cual {norma}. El coeficiente que se muestra se deduce: actualizada ÷ original.",
            _ => $"En {informadas} {(informadas == 1 ? "remuneración" : "remuneraciones")} se usa el importe actualizado del PRPA, tal cual; en las demás, remuneración × coeficiente {norma}.",
        };
    }

    // Con pluriempleo un mes puede tener varias remuneraciones, pero dos renglones iguales del mismo mes suelen ser la
    // misma línea pegada dos veces: se suman igual (pueden ser dos empleos con el mismo sueldo) y se avisa para revisar.
    private static string Repetidas(IReadOnlyList<MesActualizado> detalle)
    {
        var meses = detalle
            .Where(m => m.Lineas.GroupBy(l => (l.Remuneracion, l.Coeficiente, l.ActualizadaInformada)).Any(g => g.Count() > 1))
            .Select(m => m.Mes.MesYAnio)
            .ToList();
        return meses.Count == 0
            ? string.Empty
            : $"Revise {string.Join(", ", meses)}: {(meses.Count == 1 ? "tiene" : "tienen")} dos renglones iguales. Si es la misma línea pegada dos veces, borre una: el programa las suma como dos remuneraciones.";
    }

    private static string MesesAfuera(IReadOnlyList<(int Anio, int Mes)> afuera) => afuera.Count == 0
            ? string.Empty
            : $"Se cargaron {MesesDelPromedio + afuera.Count} meses: se usan los {MesesDelPromedio} más recientes, los inmediatamente anteriores al cese " +
              $"(Ley 24.241, art. 24 inc. a). {(afuera.Count == 1 ? "Queda" : "Quedan")} afuera: {string.Join(", ", afuera.Select(m => $"{m.Mes:00}/{m.Anio}"))}. " +
              "Revise que el último mes cargado sea el del cese.";

    private static List<string> Explicar(DatosDelPromedio datos, ResultadoDelPromedio r, IReadOnlyList<(int Anio, int Mes)> afuera)
    {
        var desde = r.Detalle[0].Mes.MesYAnio;
        var hasta = r.Detalle[^1].Mes.MesYAnio;
        var conVarias = r.Detalle.Count(m => m.Lineas.Count > 1);
        var lineas = new List<string>
        {
            $"Se toman los {MesesDelPromedio} meses {(afuera.Count == 0 ? "cargados" : "usados")}, de {desde} a {hasta} (Ley 24.241, art. 24 inc. a); Decreto 679/95, reglamentación del art. 24: 120 meses con remuneraciones).",
            MesesAfuera(afuera),
            conVarias == 0 ? string.Empty
                : $"{(conVarias == 1 ? "1 mes tiene" : $"{conVarias} meses tienen")} más de una remuneración (pluriempleo): se suman las del mes y el tope se aplica a la suma (Decreto 679/95, art. 24, ap. 3).",
            "No se incluye el aguinaldo (SAC): no debe cargarse (Ley 24.241, art. 25).",
            ComoSeActualiza(r.Detalle),
            Repetidas(r.Detalle),
        };

        if (datos.Tope is { } tope)
        {
            var conTope = r.Detalle.Count(m => m.TopeAplicado);
            var exentos = r.Detalle.Count(m => m.ExentoDelTope);
            if (exentos > 0)
            {
                lineas.Add($"{(exentos == 1 ? "1 mes anterior a 02/1994 supera" : $"{exentos} meses anteriores a 02/1994 superan")} el tope y se toma{(exentos == 1 ? "" : "n")} entero{(exentos == 1 ? "" : "s")}: lo devengado antes del 01/02/1994 no tiene tope (Decreto 679/95, art. 24, ap. 3 b).");
            }

            lineas.Add(conTope == 0
                ? $"Ninguna remuneración actualizada supera {(r.Detalle.Any(m => m.RecorteSimultaneo) ? "sola " : "")}el tope de {Pesos(tope)} (Res. SSS 3/2021, art. 4, ap. 4)."
                : $"{(conTope == 1 ? "1 mes supera" : $"{conTope} meses superan")} el tope de {Pesos(tope)} y se toma el tope (Res. SSS 3/2021, art. 4, ap. 4).");
        }
        else
        {
            lineas.Add("No se informó el tope (base imponible máxima vigente al cese): no se controló (Res. SSS 3/2021, art. 4, ap. 4).");
        }

        if (r.Autonomos is { } autonomos)
        {
            lineas.AddRange(MesesSimultaneos.Explicar(autonomos, datos.Tope, MesesDelPromedio));
        }

        lineas.Add($"Promedio = suma de las remuneraciones actualizadas ÷ {MesesDelPromedio} = {Pesos(r.Promedio!.Value)}, truncado a centavos (criterio observado en ANSES, a validar).");

        if (r.ComparacionConAnses is { } comparacion)
        {
            lineas.Add(comparacion);
        }

        if (r.ComparacionDeSuma is { } suma)
        {
            lineas.Add(suma);
        }

        lineas.RemoveAll(string.IsNullOrEmpty);
        return lineas;
    }
}
