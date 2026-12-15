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

        var detalle = datos.Meses
            .OrderBy(m => m.Anio).ThenBy(m => m.Mes)
            .Select(m => Actualizar(m, datos.Tope))
            .ToList();

        // A VALIDAR (pregunta R009-1): se trunca solo el promedio, no cada mes. Es lo que cierra en CD-001 y CD-004.
        var promedio = Centavos.Truncar(detalle.Sum(m => m.Computada) / MesesDelPromedio);
        var resultado = new ResultadoDelPromedio(promedio, datos.PromedioAnses, detalle, Problemas: [], Explicacion: [])
        {
            SumatoriaAnses = datos.SumatoriaAnses,
        };
        return resultado with { Explicacion = Explicar(datos, resultado) };
    }

    /// <summary>
    /// El importe actualizado del PRPA, o remuneración × coeficiente; si se informó el tope y la actualizada lo supera, entra el tope.
    /// A VALIDAR (pregunta R009-2): el tope se aplica a la remuneración ya actualizada, mes por mes.
    /// </summary>
    private static MesActualizado Actualizar(RemuneracionMensual mes, decimal? tope)
    {
        var actualizada = mes.ActualizadaInformada ?? mes.Remuneracion * mes.Coeficiente;
        var topeAplicado = tope is { } t && actualizada > t;
        return new MesActualizado(mes, actualizada, topeAplicado ? tope!.Value : actualizada, topeAplicado);
    }

    private static List<string> Problemas(DatosDelPromedio datos)
    {
        var problemas = new List<string>();
        var cantidad = datos.Meses.Count;
        if (cantidad < MesesDelPromedio)
        {
            var faltan = MesesDelPromedio - cantidad;
            // Pregunta R005-P4 y P-45: no hay criterio confirmado para dividir con menos de 120 meses, así que no se calcula.
            problemas.Add($"{(faltan == 1 ? "Falta 1 mes" : $"Faltan {faltan} meses")} para llegar a {MesesDelPromedio} " +
                          "(pregunta R005-P4: con menos de 120 meses no se supone cómo divide ANSES).");
        }
        else if (cantidad > MesesDelPromedio)
        {
            problemas.Add($"Hay {cantidad} meses; el promedio usa {MesesDelPromedio}.");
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

        foreach (var repetido in datos.Meses.GroupBy(m => (m.Anio, m.Mes)).Where(g => g.Count() > 1).Select(g => g.First()))
        {
            problemas.Add($"{repetido.MesYAnio} está repetido.");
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

        return problemas;
    }

    private static string ComoSeActualiza(IReadOnlyList<MesActualizado> detalle)
    {
        var informadas = detalle.Count(m => m.Mes.ActualizadaInformada is not null);
        const string norma = "(Ley 26.417, art. 2)";
        return informadas switch
        {
            0 => $"Cada remuneración se multiplica por el coeficiente de actualización que informa ANSES para ese mes {norma}.",
            MesesDelPromedio => $"Se usa el importe actualizado que informa ANSES en el PRPA para cada mes, tal cual {norma}. El coeficiente que se muestra se deduce: actualizada ÷ original.",
            _ => $"En {informadas} meses se usa el importe actualizado del PRPA, tal cual; en los demás, remuneración × coeficiente {norma}.",
        };
    }

    private static List<string> Explicar(DatosDelPromedio datos, ResultadoDelPromedio r)
    {
        var desde = r.Detalle[0].Mes.MesYAnio;
        var hasta = r.Detalle[^1].Mes.MesYAnio;
        var lineas = new List<string>
        {
            $"Se toman las {MesesDelPromedio} remuneraciones cargadas, de {desde} a {hasta} (Ley 24.241, art. 24 inc. a); Decreto 679/95, reglamentación del art. 24: 120 meses con remuneraciones).",
            "No se incluye el aguinaldo (SAC): no debe cargarse (Ley 24.241, art. 25).",
            ComoSeActualiza(r.Detalle),
        };

        if (datos.Tope is { } tope)
        {
            var conTope = r.Detalle.Count(m => m.TopeAplicado);
            lineas.Add(conTope == 0
                ? $"Ninguna remuneración actualizada supera el tope de {Pesos(tope)} (Res. SSS 3/2021, art. 4, ap. 4)."
                : $"{(conTope == 1 ? "1 mes supera" : $"{conTope} meses superan")} el tope de {Pesos(tope)} y se toma el tope (Res. SSS 3/2021, art. 4, ap. 4).");
        }
        else
        {
            lineas.Add("No se informó el tope (base imponible máxima vigente al cese): no se controló (Res. SSS 3/2021, art. 4, ap. 4).");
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

        return lineas;
    }
}
