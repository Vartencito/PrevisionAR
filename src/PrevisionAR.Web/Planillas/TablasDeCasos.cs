using System.Globalization;
using PrevisionAR.Motor.Computo;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Requisitos;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Components; // Solo Formato: textos fijos sin Blazor (controlado por FormatoUsadoPorElChat_SinDiscoRedNiBlazor).
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Planillas;

/// <summary>La planilla armada y cuántos casos salieron sin resultados (para el mensaje y el registro de actividad).</summary>
public sealed record CasosEnPlanilla(Planilla Planilla, int Casos, int SinCalcular);

/// <summary>
/// Arma la planilla "Exportar todos los casos" (ADR 0022, decisión 3): hoja "Casos" (una fila por caso, con los resultados
/// recalculados), hoja "Períodos" (una fila por período, las mismas columnas que la plantilla de importación) y hoja
/// "Acerca de". Los resultados se calculan acá con el motor y no se guardan en ningún lado (ADR 0007). Ningún caso se
/// pierde en silencio: el que no se puede abrir o calcular sale igual, con su Observación. Código puro.
/// </summary>
public static class TablasDeCasos
{
    public const string HojaCasos = "Casos";
    public const string HojaPeriodos = "Períodos";
    public const string HojaAcercaDe = "Acerca de";

    /// <summary>Columnas de la hoja "Períodos". Son también las de la plantilla de importación (ADR 0022, decisión 4).</summary>
    public static readonly IReadOnlyList<string> ColumnasDePeriodos =
    [
        "N.º de caso", "Referencia", "Fecha de nacimiento", "Sexo", "Fecha de cálculo", "Régimen diferencial",
        "Empleador", "Desde", "Hasta", "Tipo", "Con aportes",
    ];

    public static readonly IReadOnlyList<string> ColumnasDeCasos =
    [
        "N.º de caso", "Referencia", "Fecha de nacimiento", "Sexo", "Fecha de cálculo", "Régimen diferencial",
        "Servicios: años", "Servicios: meses", "Servicios: días",
        "Hasta 06/1994: años", "Hasta 06/1994: meses", "Hasta 06/1994: días",
        "Desde 07/1994: años", "Desde 07/1994: meses", "Desde 07/1994: días",
        "Superposiciones", "Períodos no computados",
        "Servicios acreditados (meses)", "Servicios requeridos (meses)",
        "Edad cumplida (meses)", "Edad requerida (meses)",
        "¿Cumple la edad?", "¿Cumple los servicios?", "Meses compensados con edad (2 a 1)", "Meses de servicio faltantes",
        "¿Cumple los requisitos de la PBU?", "Aviso de régimen diferencial", "Reglas aplicadas", "Observación",
        "Creado el", "Modificado el",
    ];

    public const string PrefijoNoSePudoAbrir = "No se pudo abrir: ";

    public const string MensajeFueraDeRango =
        "No se pudo calcular: hay una fecha fuera de rango (por ejemplo, un año 9999). Abra el caso y revise las fechas.";

    // Columnas de los datos del caso (N.º a Régimen diferencial) y las tres finales (Observación, Creado el, Modificado el).
    private const int ColumnasDeDatos = 6;
    private const int ColumnasFinales = 3;

    /// <summary>Arma las tres hojas. Los casos van numerados desde 1 en el orden recibido.</summary>
    /// <param name="casos">Casos activos tal como están guardados (los lee Guardado/ con ContenidosActivos).</param>
    /// <param name="versionDeLaApp">Versión con la que se calcularon los resultados.</param>
    /// <param name="fechaDeExportacion">Día de la exportación (la da la pantalla; acá no se lee el reloj).</param>
    public static CasosEnPlanilla Armar(IReadOnlyList<CasoParaExportar> casos, string versionDeLaApp, DateOnly fechaDeExportacion)
    {
        ArgumentNullException.ThrowIfNull(casos);
        var filasDeCasos = new List<IReadOnlyList<Celda>>();
        var filasDePeriodos = new List<IReadOnlyList<Celda>>();
        var sinCalcular = 0;

        for (var i = 0; i < casos.Count; i++)
        {
            var numero = i + 1;
            var guardado = casos[i];
            var apertura = ArchivoDeCasos.Abrir(guardado.Contenido);
            if (apertura.Caso is not { } caso)
            {
                filasDeCasos.Add(FilaDeCasoQueNoAbre(numero, guardado, apertura.Error!));
                sinCalcular++;
                continue;
            }

            var (fila, calculado) = FilaDeCaso(numero, guardado, caso);
            filasDeCasos.Add(fila);
            sinCalcular += calculado ? 0 : 1;
            filasDePeriodos.AddRange(FilasDePeriodos(numero, caso));
        }

        var planilla = new Planilla(
        [
            new HojaDePlanilla(HojaCasos, ColumnasDeCasos, filasDeCasos),
            new HojaDePlanilla(HojaPeriodos, ColumnasDePeriodos, filasDePeriodos),
            AcercaDe(versionDeLaApp, fechaDeExportacion, casos.Count),
        ]);
        return new CasosEnPlanilla(planilla, casos.Count, sinCalcular);
    }

    /// <summary>Nombre del archivo: sin datos del cliente (ADR 0022, decisión 5).</summary>
    public static string NombreSugerido(DateOnly hoy) => $"casos-{hoy:yyyy-MM-dd}.xlsx";

    /// <summary>Nombre del .zip con los CSV (casos.csv y periodos.csv): sin datos del cliente.</summary>
    public static string NombreSugeridoCsv(DateOnly hoy) => $"casos-{hoy:yyyy-MM-dd}-csv.zip";

    /// <summary>Las hojas "Casos" y "Períodos" como CSV dentro de un .zip (ADR 0022, S1 en CSV).</summary>
    public static byte[] ComoCsv(Planilla planilla)
    {
        ArgumentNullException.ThrowIfNull(planilla);
        return EscritorDeCsv.Comprimir(
        [
            ("casos.csv", planilla.Hojas.Single(h => h.Nombre == HojaCasos)),
            ("periodos.csv", planilla.Hojas.Single(h => h.Nombre == HojaPeriodos)),
        ]);
    }

    private static (List<Celda> Fila, bool Calculado) FilaDeCaso(int numero, CasoParaExportar guardado, CasoEnEdicion caso)
    {
        var fila = DatosDelCaso(numero, caso);
        var calculado = false;
        try
        {
            var resultado = EvaluacionDeDerecho.Evaluar(caso.ADatosDelCaso());
            fila.AddRange(Resultados(resultado));
            fila.Add(Celda.Vacia);
            calculado = true;
        }
        catch (HistoriaLaboralInvalidaException ex)
        {
            fila.AddRange(SinResultados());
            fila.Add(Celda.Texto(ex.Message));
        }
        catch (DatosPersonalesInvalidosException ex)
        {
            fila.AddRange(SinResultados());
            fila.Add(Celda.Texto(ex.Message));
        }
        catch (ArgumentOutOfRangeException)
        {
            // Una fecha extrema (año 9999) hace que el cómputo se pase del calendario. Un caso así no puede tirar abajo la
            // exportación de todos los demás.
            fila.AddRange(SinResultados());
            fila.Add(Celda.Texto(MensajeFueraDeRango));
        }

        fila.AddRange(Fechas(guardado));
        return (fila, calculado);
    }

    private static List<Celda> FilaDeCasoQueNoAbre(int numero, CasoParaExportar guardado, string error)
    {
        var fila = new List<Celda> { Celda.Entero(numero), Celda.Texto(guardado.Referencia) };
        fila.AddRange(Enumerable.Repeat(Celda.Vacia, ColumnasDeDatos - 2));
        fila.AddRange(SinResultados());
        fila.Add(Celda.Texto(PrefijoNoSePudoAbrir + error));
        fila.AddRange(Fechas(guardado));
        return fila;
    }

    private static List<Celda> DatosDelCaso(int numero, CasoEnEdicion caso) =>
    [
        Celda.Entero(numero),
        Celda.Texto(caso.Referencia),
        Celda.Fecha(caso.FechaDeNacimiento),
        Celda.Texto(Formato.Sexo(caso.Sexo)),
        Celda.Fecha(caso.FechaDeCalculo),
        Celda.SiNo(caso.TrabajoEnRegimenDiferencial),
    ];

    private static IEnumerable<IReadOnlyList<Celda>> FilasDePeriodos(int numero, CasoEnEdicion caso)
    {
        // Los datos de la persona se repiten en cada fila: así la hoja es exactamente la plantilla de importación.
        if (caso.Filas.Count == 0)
        {
            yield return DatosDelCaso(numero, caso);
            yield break;
        }

        foreach (var periodo in caso.Filas)
        {
            var fila = DatosDelCaso(numero, caso);
            fila.Add(Celda.Texto(periodo.Empleador));
            fila.Add(Celda.Fecha(periodo.Desde));
            fila.Add(Celda.Fecha(periodo.Hasta));
            fila.Add(Celda.Texto(Formato.Tipo(periodo.Tipo)));
            fila.Add(Celda.SiNo(periodo.Origen == Motor.Modelo.OrigenDelServicio.ConAportes));
            yield return fila;
        }
    }

    private static IEnumerable<Celda> Resultados(ResultadoEvaluacionDeDerecho resultado)
    {
        var pbu = resultado.Pbu;
        var computo = pbu.ComputoDeServicios;
        return
        [
            .. Tiempo(computo.Total),
            .. Tiempo(computo.HastaJunio1994.Total),
            .. Tiempo(computo.DesdeJulio1994.Total),
            Celda.Entero(computo.Superposiciones.Count),
            Celda.Entero(computo.NoComputados.Count),
            Celda.Entero(pbu.ServiciosAcreditadosMeses),
            Celda.Entero(pbu.ServiciosRequeridosMeses),
            Celda.Entero(pbu.EdadCumplidaMeses),
            Celda.Entero(pbu.EdadRequeridaMeses),
            Celda.SiNo(pbu.CumpleEdad),
            Celda.SiNo(pbu.CumpleServicios),
            Celda.Entero(pbu.MesesCompensados),
            Celda.Entero(pbu.MesesDeServicioFaltantesTrasCompensar),
            Celda.SiNo(pbu.TieneDerecho),
            Celda.Texto(resultado.AvisoRegimenDiferencial.Avisa ? resultado.AvisoRegimenDiferencial.Texto : "No"),
            Celda.Texto(string.Join(", ", resultado.ReglasAplicadas)),
        ];
    }

    // Columnas de resultados vacías: desde "Servicios: años" hasta "Reglas aplicadas".
    private static IEnumerable<Celda> SinResultados() =>
        Enumerable.Repeat(Celda.Vacia, ColumnasDeCasos.Count - ColumnasDeDatos - ColumnasFinales);

    private static IEnumerable<Celda> Tiempo(TiempoDeServicio tiempo) =>
        [Celda.Entero(tiempo.Anios), Celda.Entero(tiempo.Meses), Celda.Entero(tiempo.Dias)];

    // En la hora de esta PC, como en "Mis casos" (la base guarda UTC).
    private static IEnumerable<Celda> Fechas(CasoParaExportar guardado) =>
        [Celda.Texto(TextosDeCasos.DiaYHora(guardado.CreadoEl)), Celda.Texto(TextosDeCasos.DiaYHora(guardado.ModificadoEl))];

    private static HojaDePlanilla AcercaDe(string versionDeLaApp, DateOnly fecha, int cantidad) => new(
        HojaAcercaDe,
        ["Previsión AR — Exportación de casos"],
        [
            [Celda.Texto($"Exportado el {Formato.Fecha(fecha)} con Previsión AR versión {versionDeLaApp}: {cantidad.ToString(CultureInfo.InvariantCulture)} casos (sin los de la papelera).")],
            [Celda.Texto("Los resultados de la hoja \"Casos\" se calcularon al exportar. Son orientativos, dependen del estado de cada regla y no reemplazan el análisis del abogado.")],
            [Celda.Texto("La hoja \"Períodos\" tiene una fila por período y las mismas columnas que la plantilla de importación de Previsión AR.")],
            [Celda.Texto("Al importar, las columnas de resultados se ignoran y todo se vuelve a calcular.")],
            [Celda.Texto("Este archivo tiene datos personales de sus clientes y no está cifrado. Guárdelo en un lugar seguro.")],
        ]);
}
