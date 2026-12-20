using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// El cálculo de "Control del detalle" como planilla de Excel (issue #87, formato de ADR 0022): una hoja de resumen y una
/// por cada cuadro mes a mes, con todos los decimales que devolvió el motor. Puro: no calcula nada, solo copia.
/// </summary>
public static class CalculoEnPlanilla
{
    public static string NombreSugerido(DateOnly hoy) => $"calculo-{hoy:yyyy-MM-dd}.xlsx";

    /// <summary>El mismo nombre, para el CSV (todas las hojas seguidas en un archivo).</summary>
    public static string NombreSugeridoCsv(DateOnly hoy) => $"calculo-{hoy:yyyy-MM-dd}.csv";

    /// <summary>Hoja "Resumen": los parámetros y las frases de la hoja de resumen, con su anexo.</summary>
    /// <param name="valoresOficiales">Versión de la tabla de ANSES, el mismo texto que la hoja impresa (trazabilidad).</param>
    public static HojaDePlanilla Resumen(IReadOnlyList<AnexoDelResumen> anexos, DateOnly solicitud, string version, string valoresOficiales)
    {
        ArgumentNullException.ThrowIfNull(anexos);
        List<IReadOnlyList<Celda>> filas =
        [
            [Celda.Texto("Dato"), Celda.Texto("Fecha de solicitud"), Celda.Fecha(solicitud)],
            [Celda.Texto("Dato"), Celda.Texto("Previsión AR"), Celda.Texto(version)],
            [Celda.Texto("Dato"), Celda.Texto("Valores oficiales"), Celda.Texto(valoresOficiales)],
        ];
        foreach (var a in anexos)
        {
            filas.Add([Celda.Texto("Anexo " + a.Numero), Celda.Texto(a.Parte.Titulo), Celda.Texto("Fichas " + string.Join(" y ", a.Parte.Fichas))]);
            filas.AddRange(a.Parte.Parametros.Select(p => (IReadOnlyList<Celda>)[Celda.Texto("Parámetro"), Celda.Texto(p.Nombre), Celda.Texto(p.Valor)]));
            filas.AddRange(a.Frases.Select(f => (IReadOnlyList<Celda>)[Celda.Texto("Resultado"), Celda.Texto(f)]));
            filas.Add([Celda.Texto("A validar"), Celda.Texto($"Criterios todavía no confirmados por un previsionalista (anexo {a.Numero})"), Celda.Entero(a.Parte.CriteriosAValidar)]);
        }

        if (ResumenDelCaso.NoCalculado(anexos) is { } falta)
            filas.Add([Celda.Texto("Nota"), Celda.Texto(falta)]);

        filas.Add([Celda.Texto("Aviso"), Celda.Texto("Versión de prueba con criterios a validar. Herramienta de apoyo: no reemplaza el criterio profesional.")]);
        return new HojaDePlanilla("Resumen", ["Tipo", "Concepto", "Valor"], filas);
    }

    /// <summary>El libro entero: la hoja "Resumen" y los cuadros de cada anexo, en el mismo orden.</summary>
    public static Planilla Armar(IReadOnlyList<AnexoDelResumen> anexos, DateOnly solicitud, string version, string valoresOficiales) =>
        new([Resumen(anexos, solicitud, version, valoresOficiales), .. anexos.SelectMany(a => a.Parte.Hojas)]);

    /// <summary>PC y PAP recalculadas contra las liquidadas (R007).</summary>
    public static HojaDePlanilla Control(ResultadoControlDelDetalle r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var filas = new[] { r.Pc, r.Pap }.OfType<PrestacionRecalculada>().Select(p => (IReadOnlyList<Celda>)
        [
            Celda.Texto(p.Nombre), Celda.Entero(p.AniosComputables), Celda.Numero(p.Promedio), Celda.Numero(p.Calculada), Celda.Numero(p.Liquidada), Celda.Numero(p.Diferencia),
        ]).ToList();
        if (r.FueraDeAlcance)
            filas.Add([Celda.Texto("Fuera de alcance"), Celda.Texto(r.MotivoFueraDeAlcance)]);
        return new HojaDePlanilla("Control PC y PAP", ["Prestación", "Años computables", "Promedio", "Calculada", "Liquidada", "Diferencia"], filas);
    }

    /// <summary>Las 120 remuneraciones con el índice de ANSES (R009 y R011).</summary>
    public static HojaDePlanilla Remuneraciones(ResultadoDelPromedio r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return new HojaDePlanilla("Promedio ANSES", ["Mes", "Remuneración", "Coeficiente", "Actualizada", "Computada (entra en el promedio)", "Tope aplicado"],
            r.Detalle.Select(m => (IReadOnlyList<Celda>)
            [
                Celda.Texto(m.Mes.MesYAnio), Celda.Numero(m.Mes.Remuneracion), Celda.Numero(DiezDecimales(m.Mes.Coeficiente)),
                Celda.Numero(m.Actualizada), Celda.Numero(m.Computada), Celda.SiNo(m.TopeAplicado),
            ]).Append([Celda.Texto("Promedio"), Celda.Vacia, Celda.Vacia, Celda.Vacia, Celda.Numero(r.Promedio)]).ToList());
    }

    /// <summary>Haber al pago mes a mes (R012 y R013).</summary>
    public static HojaDePlanilla Movilidad(ResultadoDeMovilidad r)
    {
        ArgumentNullException.ThrowIfNull(r);
        return new HojaDePlanilla("Haber y movilidad",
            ["Mes", "Aumento del mes %", "PBU", "PC", "PAP", "Haber puro", "Complemento al mínimo", "Zona austral", "Descuento haber máximo", "Haber antes de obra social"],
            // El primer mes ya trae su aumento en la PC y la PAP que liquidó ANSES: va vacío, como en la pantalla y el PDF.
            r.Meses.Select((m, i) => (IReadOnlyList<Celda>)
            [
                Celda.Texto(m.MesYAnio), i == 0 ? Celda.Vacia : Celda.Numero(m.Valores.MovilidadPorcentaje), Celda.Numero(m.Valores.Pbu), Celda.Numero(m.Pc), Celda.Numero(m.Pap),
                Celda.Numero(m.Haber.HaberPuro), Celda.Numero(m.Haber.ComplementoAlMinimo), Celda.Numero(m.Haber.BonificacionZonaAustral),
                Celda.Numero(m.Haber.DescuentoTopeMaximo), Celda.Numero(m.Haber.HaberAntesDeObraSocial),
            ]).ToList());
    }

    /// <summary>Las remuneraciones con la cadena de índices del abogado (R014) y su promedio (R009).</summary>
    public static HojaDePlanilla Reajuste(ReajusteCalculado r)
    {
        ArgumentNullException.ThrowIfNull(r);
        // Caso mixto (R014, enunciado 8): dos columnas más con lo que entra al promedio después del recorte de los meses simultáneos.
        var autonomos = r.Promedio?.Autonomos;
        var computados = r.Promedio?.Detalle.ToDictionary(d => (d.Mes.Anio, d.Mes.Mes)) ?? [];
        var filas = (r.Reajuste?.Meses ?? []).Select(m =>
        {
            IReadOnlyList<Celda> fila =
            [
                Celda.Texto(m.MesYAnio), Celda.Numero(m.Remuneracion), Celda.Numero(DiezDecimales(m.Coeficiente)), Celda.Numero(m.Actualizada), Celda.Texto(m.Tramos), Celda.Texto(m.Motivo),
            ];
            if (autonomos is null)
                return fila;
            var computado = computados.GetValueOrDefault((m.Anio, m.Mes));
            return [.. fila, Celda.Numero(computado?.Computada), Celda.Numero(computado?.RentaComputada)];
        }).ToList();
        filas.Add([Celda.Texto("Promedio reajustado"), Celda.Vacia, Celda.Vacia, Celda.Numero(r.Promedio?.Promedio)]);
        if (autonomos is not null)
            filas.Add([Celda.Texto("Promedio de autónomos reajustado"), Celda.Vacia, Celda.Vacia, Celda.Numero(autonomos.Promedio)]);
        string[] columnas = ["Mes", "Remuneración", "Coeficiente", "Reajustada", "Tramos", "Motivo"];
        return new HojaDePlanilla("Reajuste", autonomos is null ? columnas : [.. columnas, "Computada en el promedio", "Renta de autónomo computada"], filas);
    }

    /// <summary>Diferencias mes a mes (R015).</summary>
    public static HojaDePlanilla Diferencias(ResultadoDeDiferencias r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var filas = r.Meses.Select(m => (IReadOnlyList<Celda>)
        [
            Celda.Texto(m.MesYAnio), Celda.Numero(m.Percibido), Celda.Numero(m.ReclamadoSinTope), Celda.Numero(m.ReclamadoConTope), Celda.Numero(DiezDecimales(m.QuitaDelTope)),
            Celda.SiNo(m.TopeAplicado), Celda.Numero(m.Reclamado), Celda.Numero(m.Diferencia), m.DiasDelProporcional is { } d ? Celda.Entero(d) : Celda.Vacia,
            Celda.Numero(m.DiferenciaAPagar), Celda.Numero(m.ObraSocial), Celda.Numero(m.Neto), Celda.SiNo(m.Prescripto),
        ]).ToList();
        filas.Add([Celda.Texto("Capital de las diferencias"), .. Enumerable.Repeat(Celda.Vacia, 10), Celda.Numero(r.Capital)]);
        return new HojaDePlanilla("Diferencias",
            ["Mes", "Percibido", "Reclamado sin tope", "Reclamado con tope", "Quita del tope %", "Tope aplicado", "Reclamado", "Diferencia", "Días pagados", "A pagar", "Obra social", "Neto", "Prescripto"],
            filas);
    }

    /// <summary>Intereses mes a mes (R016).</summary>
    public static HojaDePlanilla Intereses(ResultadoDeIntereses r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var filas = r.Meses.Select(m => (IReadOnlyList<Celda>)
        [
            Celda.Texto(m.MesYAnio), Celda.Texto(TextoDelConcepto(m.Concepto)), Celda.Numero(m.Neto), Celda.Fecha(m.DiaInicial), Celda.Numero(m.ValorInicial),
            Celda.Numero(m.ValorFinal), Celda.Numero(m.Porcentaje), Celda.Numero(m.Intereses), Celda.Texto(m.Motivo),
        ]).ToList();
        // Sin total de intereses, las celdas quedan vacías: falta al menos un valor de la serie (ver Motivo).
        filas.Add([Celda.Texto($"Capital e intereses al {r.FechaDeCierre:dd/MM/yyyy} ({r.Tasa})"), Celda.Vacia, Celda.Numero(r.Capital), .. Enumerable.Repeat(Celda.Vacia, 4), Celda.Numero(r.Intereses)]);
        filas.Add([Celda.Texto("Capital más intereses"), Celda.Vacia, Celda.Numero(r.Total)]);
        return new HojaDePlanilla("Intereses", ["Mes", "Concepto", "Neto", "Día inicial", "Valor de la serie al inicio", "Valor de la serie al cierre", "Tasa %", "Intereses", "Motivo"], filas);
    }

    /// <summary>Aguinaldo por semestre (R017).</summary>
    public static HojaDePlanilla Aguinaldo(ResultadoDelAguinaldo r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var filas = r.Semestres.Select(s => (IReadOnlyList<Celda>)
        [
            Celda.Texto(s.MesYAnio), Celda.Texto(s.Fraccion), Celda.Numero(s.BasePercibida), Celda.Numero(s.BaseReclamada), Celda.Numero(s.Percibido),
            Celda.Numero(s.Reclamado), Celda.Numero(s.Diferencia), Celda.Numero(s.ObraSocial), Celda.SiNo(s.Prescripto), Celda.Numero(s.Neto),
        ]).ToList();
        filas.Add([Celda.Texto("Total del aguinaldo"), .. Enumerable.Repeat(Celda.Vacia, 8), Celda.Numero(r.Total)]);
        return new HojaDePlanilla("Aguinaldo",
            ["Mes de pago", "Semestre", "Base percibida", "Base reclamada", "Aguinaldo percibido", "Aguinaldo reclamado", "Diferencia", "Obra social", "Prescripto", "Neto"],
            filas);
    }

    /// <summary>Pagos a cuenta (R019).</summary>
    public static HojaDePlanilla PagosACuenta(ResultadoDePagosACuenta r)
    {
        ArgumentNullException.ThrowIfNull(r);
        var filas = r.Pagos.Select(p => (IReadOnlyList<Celda>)[Celda.Texto(p.MesYAnio), Celda.Texto(p.Concepto), Celda.Numero(p.Importe)]).ToList();
        filas.Add([Celda.Texto("Total de pagos a cuenta"), Celda.Texto(TextoDeLaImputacion(r.Imputacion)), Celda.Numero(r.Total)]);
        return new HojaDePlanilla("Pagos a cuenta", ["Mes del pago", "Concepto", "Importe"], filas);
    }

    /// <summary>Texto de cada línea del retroactivo, para la pantalla y la planilla.</summary>
    public static string TextoDelConcepto(ConceptoDelRetroactivo concepto) => concepto switch
    {
        ConceptoDelRetroactivo.HaberDelMes => "Haber del mes",
        ConceptoDelRetroactivo.Aguinaldo => "Aguinaldo",
        ConceptoDelRetroactivo.PagoACuentaAlMes => "Pago a cuenta",
        ConceptoDelRetroactivo.PagoACuentaAlCierre => "Pago a cuenta (al cierre)",
        _ => throw new System.Diagnostics.UnreachableException($"Concepto sin texto: {concepto}."),
    };

    public static string TextoDeLaImputacion(ImputacionDelPago imputacion) => imputacion switch
    {
        ImputacionDelPago.ConInteresesDesdeElMesDelPago => "restados desde el mes del pago, con intereses",
        ImputacionDelPago.AlCierreSinIntereses => "restados al cierre, sin intereses",
        _ => throw new System.Diagnostics.UnreachableException($"Imputación sin texto: {imputacion}."),
    };

    // Los coeficientes y la quita salen de divisiones con 28 decimales: en la planilla bastan 10 (el cálculo usa todos).
    private static decimal? DiezDecimales(decimal? valor) => valor is { } v ? Math.Round(v, 10, MidpointRounding.AwayFromZero) : null;
}
