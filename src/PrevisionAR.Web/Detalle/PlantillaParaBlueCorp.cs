using System.Globalization;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// La planilla con la que BlueCorp importa remuneraciones (issue #194), vacía o con las del PRPA, para que el abogado no
/// las tipee de nuevo en ese programa. Copia la posición de las celdas de la plantilla de BlueCorp, porque su importador
/// las lee en lugares fijos: hoja "Hoja1", títulos "Período" en B12 y "Remuneración" en C12, y desde la fila 13 un renglón
/// por remuneración, los dos como texto ("03/2001" y "2345,67": coma decimal y sin separador de miles). Las instrucciones
/// son propias y no lleva el logo de BlueCorp. Puro: solo arma la planilla.
/// </summary>
public static class PlantillaParaBlueCorp
{
    public const string NombreDeLaHoja = "Hoja1";

    public const string NombreVacia = "plantilla-remuneraciones-bluecorp.xlsx";

    public const string NombreConDatos = "remuneraciones-del-prpa-para-bluecorp.xlsx";

    /// <summary>El importador de BlueCorp espera la tabla desde la fila 12; arriba van el título y las instrucciones.</summary>
    private const int FilasAntesDeLosTitulos = 11;

    /// <summary>La plantilla sin renglones, para completar a mano.</summary>
    public static Planilla Vacia() => Armar([]);

    /// <summary>
    /// La plantilla con las remuneraciones: período e importe original (no el actualizado), un renglón por remuneración
    /// (con pluriempleo, el mes se repite), ordenadas por mes. Si hay más de 120 meses, solo los 120 más recientes, como
    /// el promedio (ficha R009, criterio 5).
    /// </summary>
    public static Planilla ConRemuneraciones(IReadOnlyList<RemuneracionMensual> remuneraciones)
    {
        ArgumentNullException.ThrowIfNull(remuneraciones);
        var usados = remuneraciones.Select(r => (r.Anio, r.Mes)).Distinct()
            .OrderByDescending(m => m.Anio).ThenByDescending(m => m.Mes)
            .Take(PromedioDeRemuneraciones.MesesDelPromedio)
            .ToHashSet();
        var renglones = remuneraciones
            .Where(r => usados.Contains((r.Anio, r.Mes)))
            .Select((r, orden) => (Remuneracion: r, Orden: orden))
            .OrderBy(x => x.Remuneracion.Anio).ThenBy(x => x.Remuneracion.Mes).ThenBy(x => x.Orden)
            .Select(x => x.Remuneracion)
            .ToList();
        return Armar(renglones);
    }

    /// <summary>
    /// "2345,67": coma decimal, sin separador de miles, con los decimales del PRPA (al menos dos y hasta seis, los que
    /// trae el importe original del PRPA).
    /// </summary>
    public static string Importe(decimal importe) =>
        importe.ToString("0.00####", CultureInfo.InvariantCulture).Replace('.', ',');

    /// <summary>
    /// Lo que hace el botón de la pantalla: con el texto del cuadro, la planilla y el aviso, o solo el aviso si no se
    /// puede exportar (renglones que no se entienden, o ninguno).
    /// </summary>
    public static (Planilla? Planilla, string Aviso) Exportar(string? remuneraciones)
    {
        var leidas = RemuneracionesPegadas.Leer(remuneraciones);
        var malas = leidas.NoLeidas.Count;
        if (malas > 0)
        {
            return (null, malas == 1
                ? "No se exportó: hay 1 renglón que no se entiende. Corríjalo en el cuadro y vuelva a exportar."
                : $"No se exportó: hay {malas} renglones que no se entienden. Corríjalos en el cuadro y vuelva a exportar.");
        }

        if (leidas.Meses.Count == 0)
        {
            return (null, "No hay remuneraciones para exportar: abra el PRPA o péguelas en el cuadro.");
        }

        var planilla = ConRemuneraciones(leidas.Meses);
        var meses = leidas.Meses.Select(m => (m.Anio, m.Mes)).Distinct().Count();
        var limite = PromedioDeRemuneraciones.MesesDelPromedio;
        return (planilla, $"Se exportaron {planilla.Hojas[0].Filas.Count} renglones con el importe original de cada remuneración"
            + (meses > limite ? $" (los {limite} meses más recientes, como el promedio)." : "."));
    }

    private static Planilla Armar(IReadOnlyList<RemuneracionMensual> renglones)
    {
        var arriba = Enumerable.Range(0, FilasAntesDeLosTitulos).Select(_ => (IReadOnlyList<Celda>)[]).ToList();
        arriba[1] = [Celda.Vacia, Celda.Vacia, Celda.Vacia, Celda.Texto("Remuneraciones para importar en BlueCorp (armada con Previsión AR)")];
        arriba[3] = [Celda.Texto("Período: mes y año de la remuneración, como mm/aaaa (por ejemplo, 03/2001).")];
        arriba[5] = [Celda.Texto("Remuneración: importe original, con coma para los centavos y sin puntos de miles (por ejemplo, 2345,67).")];
        arriba[7] = [Celda.Texto("Un renglón por remuneración: si un mes tiene varios empleadores, el mes se repite. La moneda la pone BlueCorp.")];

        var filas = renglones
            .Select(r => (IReadOnlyList<Celda>)[Celda.Texto($"{r.Mes:00}/{r.Anio}"), Celda.Texto(Importe(r.Remuneracion))])
            .ToList();
        return new Planilla([new HojaDePlanilla(NombreDeLaHoja, ["Período", "Remuneración"], filas) { FilasDeArriba = arriba, ColumnaInicial = 1 }]);
    }
}
