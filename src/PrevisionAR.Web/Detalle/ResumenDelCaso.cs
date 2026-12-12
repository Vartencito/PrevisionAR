using System.Globalization;
using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Los cinco informes de "Control del detalle", en el orden de la página. La página, los componentes y la hoja usan
/// estas constantes: un nombre mal escrito no compila, en vez de dejar un título sin número de anexo.
/// </summary>
public static class BloqueDelResumen
{
    public const string Control = "control del detalle";
    public const string Promedio = "promedio";
    public const string HaberAlPago = "haber al pago";
    public const string Reajuste = "reajuste";
    public const string Diferencias = "diferencias";

    public static readonly IReadOnlyList<string> EnOrden = [Control, Promedio, HaberAlPago, Reajuste, Diferencias];

    private static readonly Dictionary<string, string> Titulos = new()
    {
        [Control] = "Control del detalle del beneficio",
        [Promedio] = "Promedio de las 120 remuneraciones actualizadas",
        [HaberAlPago] = "Haber al pago y movilidad",
        [Reajuste] = "Reajuste de las 120 remuneraciones",
        [Diferencias] = "Haber reclamado y diferencias",
    };

    /// <summary>Título del informe; la única fuente (lo usan los títulos de la página y la hoja de resumen).</summary>
    public static string TituloDe(string bloque) =>
        Titulos.TryGetValue(bloque, out var titulo) ? titulo : throw new ArgumentException($"Bloque desconocido: {bloque}.", nameof(bloque));

    /// <summary>"Anexo IV – Reajuste de las 120 remuneraciones", o solo el título si no lleva número.</summary>
    public static string TituloConAnexo(string bloque, string? numero) => (numero is null ? "" : $"Anexo {numero} – ") + TituloDe(bloque);
}

/// <summary>Un parámetro elegido por el abogado, como lo muestra el encabezado de su anexo.</summary>
public sealed record ParametroDelResumen(string Nombre, string Valor);

/// <summary>
/// Lo que un informe (anexo) aporta a la hoja de resumen. Las frases llevan <see cref="ResumenDelCaso.MarcaDelAnexo"/>
/// donde va el número del anexo, que se conoce recién al juntar todos.
/// </summary>
/// <param name="Bloque">Nombre corto en minúscula, para "No calculado en este informe: …".</param>
/// <param name="Fichas">Códigos de las fichas del informe (para contar los criterios a validar).</param>
public sealed record ParteDelResumen(
    string Bloque, IReadOnlyList<string> Fichas, IReadOnlyList<ParametroDelResumen> Parametros, IReadOnlyList<string> Frases)
{
    /// <summary>Título del informe, sin el "Anexo N –".</summary>
    public string Titulo => BloqueDelResumen.TituloDe(Bloque);

    /// <summary>Hojas de Excel con los cuadros del informe, para "Exportar el cálculo a Excel" (#87).</summary>
    public IReadOnlyList<HojaDePlanilla> Hojas { get; init; } = [];

    /// <summary>Puntos a validar de sus fichas, según el catálogo (la misma fuente que los informes).</summary>
    public int CriteriosAValidar => Fichas.Sum(f => CatalogoDeFichas.Obtener(f).PuntosAValidar.Count);
}

/// <summary>Un informe presente, con su número de anexo y las frases ya citadas.</summary>
public sealed record AnexoDelResumen(string Numero, ParteDelResumen Parte, IReadOnlyList<string> Frases)
{
    public string Titulo => BloqueDelResumen.TituloConAnexo(Parte.Bloque, Numero);
}

/// <summary>
/// Hoja de resumen del caso (diseño: docs/conocimiento/diseno-hoja-de-resumen.md). Puro: <b>no calcula nada</b>; solo
/// repite, con una frase y la cita del anexo, números que ya devolvió el motor en cada informe (R007 a R016).
/// </summary>
public static class ResumenDelCaso
{
    public const string MarcaDelAnexo = "{anexo}";

    /// <summary>Orden de los informes en la página y en el impreso.</summary>
    public static IReadOnlyList<string> Bloques => BloqueDelResumen.EnOrden;

    private static readonly CultureInfo Argentino = CultureInfo.GetCultureInfo("es-AR");

    /// <summary>Numera en romano solo los informes calculados (en el orden de <see cref="Bloques"/>) y completa las citas.</summary>
    public static IReadOnlyList<AnexoDelResumen> Numerar(IEnumerable<ParteDelResumen?> partes)
    {
        var anexos = new List<AnexoDelResumen>();
        foreach (var parte in partes.OfType<ParteDelResumen>().OrderBy(p => OrdenDe(p.Bloque)))
        {
            var numero = Romano(anexos.Count + 1);
            anexos.Add(new AnexoDelResumen(numero, parte, parte.Frases.Select(f => f.Replace(MarcaDelAnexo, numero, StringComparison.Ordinal)).ToList()));
        }

        return anexos;
    }

    /// <summary>"No calculado en este informe: reajuste, diferencias." o null si están todos.</summary>
    public static string? NoCalculado(IReadOnlyList<AnexoDelResumen> anexos)
    {
        var faltan = Bloques.Where(b => anexos.All(a => a.Parte.Bloque != b)).ToList();
        return faltan.Count == 0 ? null : $"No calculado en este informe: {string.Join(", ", faltan)}.";
    }

    public static string Romano(int numero) => numero switch
    {
        >= 1 and <= 10 => new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" }[numero - 1],
        _ => throw new ArgumentOutOfRangeException(nameof(numero), numero, "Hay a lo sumo cinco anexos."),
    };

    private static int OrdenDe(string bloque)
    {
        var orden = BloqueDelResumen.EnOrden.ToList().IndexOf(bloque);
        return orden >= 0 ? orden : throw new ArgumentException($"Bloque desconocido: {bloque}.", nameof(bloque));
    }

    // ---- Una función por informe ------------------------------------------------------------------------------------

    public static ParteDelResumen DelControl(ResultadoControlDelDetalle r)
    {
        ArgumentNullException.ThrowIfNull(r);
        List<string> frases = [];
        if (r.Pc is { } pc && r.Pap is { } pap)
        {
            var liquidadas = pc.Liquidada is { } pcl && pap.Liquidada is { } papl ? $"; ANSES liquidó {Pesos(pcl)} y {Pesos(papl)}" : "";
            frases.Add($"La PC calculada es {Pesos(pc.Calculada)} y la PAP calculada {Pesos(pap.Calculada)}{liquidadas}. (Anexo {MarcaDelAnexo})");
        }
        else
        {
            frases.Add($"La PC y la PAP no se controlaron{(r.MotivoFueraDeAlcance is { } motivo ? ": " + motivo : ".")} (Anexo {MarcaDelAnexo})");
        }

        return new ParteDelResumen(BloqueDelResumen.Control, [Reglas.ControlDelDetalle], [], frases) { Hojas = [CalculoEnPlanilla.Control(r)] };
    }

    /// <param name="tope">Tope a la remuneración actualizada usado, con su cita; null si no se aplicó.</param>
    public static ParteDelResumen DelPromedio(ResultadoDelPromedio r, string? tope)
    {
        ArgumentNullException.ThrowIfNull(r);
        // La página solo lo llama con promedio; "sin calcular" queda por si otra pantalla lo usa sin él.
        var frase = r.Promedio is not { } promedio
            ? $"El promedio de las 120 remuneraciones con el índice de ANSES: sin calcular. (Anexo {MarcaDelAnexo})"
            : $"El promedio de las 120 remuneraciones con el índice de ANSES es {Pesos(promedio)}" + r.Diferencia switch
            {
                null => "",
                0m => ", y coincide con el del detalle de ANSES",
                { } d => $", {Pesos(Math.Abs(d))} {(d > 0m ? "más" : "menos")} que el del detalle de ANSES",
            } + $". (Anexo {MarcaDelAnexo}, Mes por mes)";
        return new ParteDelResumen(BloqueDelResumen.Promedio,
            [Reglas.PromedioDeRemuneraciones, Reglas.ActualizacionDeRemuneraciones],
            [new("Tope a la remuneración actualizada (promedio de ANSES)", tope ?? "sin tope")], [frase]) { Hojas = [CalculoEnPlanilla.Remuneraciones(r)] };
    }

    public static ParteDelResumen DelHaber(HaberAlPagoCalculado h)
    {
        ArgumentNullException.ThrowIfNull(h);
        var primer = h.PrimerMes;
        var tope = primer.DescuentoTopeMaximo > 0m ? $"; el haber máximo descuenta {Pesos(primer.DescuentoTopeMaximo)}" : "";
        var frase = $"El haber al pago del primer mes ({h.Datos.PrimerMes:MM/yyyy}) es {Pesos(primer.HaberAntesDeObraSocial)}, antes de obra social{tope}. (Anexo {MarcaDelAnexo}, Haber al pago del primer mes)";
        return new ParteDelResumen(BloqueDelResumen.HaberAlPago, [Reglas.HaberMensual, Reglas.MovilidadDelHaber],
            [new("Zona austral", h.Datos.ZonaAustral == true ? "sí" : "no")], [frase]) { Hojas = h.Movilidad is { } movilidad ? [CalculoEnPlanilla.Movilidad(movilidad)] : [] };
    }

    /// <param name="cadena">La cadena de índices como la escribe el anexo ("ISBIC hasta 02/2009; …").</param>
    /// <param name="corte">El corte de decimales elegido, en texto.</param>
    /// <param name="tope">"no (tope liberado)" o "sí ($ X)".</param>
    public static ParteDelResumen DelReajuste(ReajusteCalculado r, string cadena, string corte, string tope)
    {
        ArgumentNullException.ThrowIfNull(r);
        string frase;
        if (r.Promedio?.Promedio is not { } promedio)
        {
            frase = $"Con los índices elegidos, el promedio reajustado: sin calcular (hay meses sin coeficiente). (Anexo {MarcaDelAnexo})";
        }
        else
        {
            var comparacion = r.Diferencia switch
            {
                null => "",
                0m => ": igual que con el índice de ANSES",
                { } d => $": {Pesos(Math.Abs(d))}{(r.DiferenciaPorcentual is { } p ? $" ({Math.Abs(p).ToString("0.00", Argentino)} %)" : "")} {(d > 0m ? "más" : "menos")} que con el índice de ANSES",
            };
            frase = $"Con los índices elegidos, el promedio reajustado es {Pesos(promedio)}{comparacion}. (Anexo {MarcaDelAnexo}, Promedio reajustado)";
        }

        return new ParteDelResumen(BloqueDelResumen.Reajuste, [Reglas.ReajusteConCadenaDeIndices],
            [new("Índices del reajuste", cadena), new("Corte de decimales", corte), new("Tope a las actualizadas del reajuste", tope)], [frase]) { Hojas = [CalculoEnPlanilla.Reajuste(r)] };
    }

    public static ParteDelResumen DeLasDiferencias(DiferenciasCalculadas d, ResultadoDeIntereses? intereses)
    {
        ArgumentNullException.ThrowIfNull(d);
        var meses = d.Diferencias.Meses;
        var primero = meses[0];
        var ultimo = meses[^1];
        List<ParametroDelResumen> parametros =
        [
            new("Haber máximo en el reclamado", TextoDelCriterio(d.Datos.Criterio)),
            new("Primer mes", primero.DiasDelProporcional is { } dias ? $"proporcional, {dias}/{DiferenciasDeHaberes.DiasDelMes} (solicitud {d.Solicitud:dd/MM/yyyy})" : "completo"),
            new("Obra social sobre la diferencia", d.Datos.PorcentajeDeObraSocial is { } os ? $"{os.ToString("0.##", Argentino)} %" : "no se descuenta"),
        ];
        var negativos = meses.Count(m => m.Neto < 0m);
        List<string> frases =
        [
            $"El primer mes ({primero.MesYAnio}), el haber reclamado es {Pesos(primero.Reclamado)} y el percibido {Pesos(primero.Percibido)}: diferencia de {ConSigno(primero.Diferencia)}. (Anexo {MarcaDelAnexo}, Diferencias mes a mes)",
            $"El retroactivo de {primero.MesYAnio} a {ultimo.MesYAnio} suma {ConSigno(d.Diferencias.Capital)} de capital{(negativos > 0 ? $", con {negativos} {(negativos == 1 ? "mes" : "meses")} en negativo" : "")}. (Anexo {MarcaDelAnexo}, Diferencias mes a mes)",
        ];
        List<string> fichas = [Reglas.DiferenciasDeHaberes];
        if (intereses is { } i)
        {
            parametros.Add(new("Tasa de interés y cierre", $"{i.Tasa}, al {i.FechaDeCierre:dd/MM/yyyy}"));
            frases.Add(i.Intereses is { } monto && i.Total is { } total
                ? $"Los intereses al {i.FechaDeCierre:dd/MM/yyyy} son {Pesos(monto)}; capital más intereses: {ConSigno(total)}. (Anexo {MarcaDelAnexo}, Intereses mes a mes)"
                : $"Los intereses al {i.FechaDeCierre:dd/MM/yyyy}: sin calcular (falta al menos un valor de la serie). (Anexo {MarcaDelAnexo}, Intereses mes a mes)");
            fichas.Add(Reglas.InteresesDelRetroactivo);
        }

        List<HojaDePlanilla> hojas = [CalculoEnPlanilla.Diferencias(d.Diferencias)];
        if (intereses is not null)
            hojas.Add(CalculoEnPlanilla.Intereses(intereses));
        return new ParteDelResumen(BloqueDelResumen.Diferencias, fichas, parametros, frases) { Hojas = hojas };
    }

    public static string TextoDelCriterio(CriterioDelHaberMaximo? criterio) => criterio switch
    {
        CriterioDelHaberMaximo.Aplicar => "aplicado",
        CriterioDelHaberMaximo.NoAplicar => "no aplicado",
        CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15 => "aplicado solo si la quita no supera el 15 %",
        CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes => "no aplicado el primer mes y desde el segundo solo si la quita no supera el 15 %",
        _ => throw new System.Diagnostics.UnreachableException($"Criterio sin texto: {criterio}."),
    };

    private static string Pesos(decimal importe) => FormatoDeTexto.Pesos(importe);

    private static string ConSigno(decimal importe) =>
        importe > 0m ? "+ " + Pesos(importe) : importe < 0m ? "− " + Pesos(-importe) : Pesos(0m);
}
