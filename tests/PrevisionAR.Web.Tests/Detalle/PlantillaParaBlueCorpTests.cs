using System.IO.Compression;
using System.Xml.Linq;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Plantilla para importar remuneraciones en BlueCorp (issue #194). Datos ficticios.</summary>
public class PlantillaParaBlueCorpTests
{
    private static readonly XNamespace Principal = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static List<RemuneracionMensual> Meses(int cantidad, DateOnly desde, decimal original = 1_000.5m) =>
        [.. Enumerable.Range(0, cantidad).Select(i => desde.AddMonths(i)).Select(f => RemuneracionMensual.DelPrpa(f.Year, f.Month, original, original * 3m))];

    private static XDocument Hoja(Planilla planilla)
    {
        using var zip = new ZipArchive(new MemoryStream(EscritorDeXlsx.Escribir(planilla)), ZipArchiveMode.Read);
        using var flujo = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        return XDocument.Load(flujo);
    }

    private static string? Celda(XDocument hoja, string referencia) =>
        hoja.Descendants(Principal + "c").SingleOrDefault(c => (string?)c.Attribute("r") == referencia)?.Value;

    // Criterios 1 y 6: la vacía tiene el título, las instrucciones propias y los títulos en B12 y C12, sin renglones.
    [Fact]
    public void Vacia_TieneLosTitulosEnB12YC12YNingunRenglon()
    {
        var planilla = PlantillaParaBlueCorp.Vacia();
        var hoja = Hoja(planilla);

        Assert.Equal(PlantillaParaBlueCorp.NombreDeLaHoja, planilla.Hojas[0].Nombre);
        Assert.Equal("Período", Celda(hoja, "B12"));
        Assert.Equal("Remuneración", Celda(hoja, "C12"));
        Assert.StartsWith("Remuneraciones para importar en BlueCorp", Celda(hoja, "D2"), StringComparison.Ordinal);
        Assert.StartsWith("Período:", Celda(hoja, "A4"), StringComparison.Ordinal);
        Assert.Null(Celda(hoja, "B13"));
    }

    // Criterio 2: período mm/aaaa y el importe ORIGINAL (no el actualizado), como texto con coma decimal.
    [Fact]
    public void ConRemuneraciones_PeriodoEImporteOriginalDesdeLaFila13()
    {
        var hoja = Hoja(PlantillaParaBlueCorp.ConRemuneraciones(Meses(120, new DateOnly(2016, 1, 1))));

        Assert.Equal("01/2016", Celda(hoja, "B13"));
        Assert.Equal("1000,50", Celda(hoja, "C13"));
        Assert.Equal("12/2025", Celda(hoja, "B132"));
        Assert.Null(Celda(hoja, "B133"));
        Assert.Equal("inlineStr", (string?)hoja.Descendants(Principal + "c").Single(c => (string?)c.Attribute("r") == "C13").Attribute("t"));
    }

    // Criterio 2: el importe lleva los decimales del PRPA, sin puntos de miles.
    [Theory]
    [InlineData("2345.67", "2345,67")]
    [InlineData("1234567.8", "1234567,80")]
    [InlineData("1234.567891", "1234,567891")]
    [InlineData("100", "100,00")]
    public void Importe_ComaDecimalSinMilesYLosDecimalesDelPrpa(string importe, string esperado)
    {
        Assert.Equal(esperado, PlantillaParaBlueCorp.Importe(decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture)));
    }

    // Criterios 2 y 3: ordenados por mes; con pluriempleo el mes se repite, en el orden del PRPA.
    [Fact]
    public void ConRemuneraciones_Pluriempleo_UnRenglonPorRemuneracionOrdenadoPorMes()
    {
        List<RemuneracionMensual> meses =
        [
            RemuneracionMensual.DelPrpa(2020, 2, 200m, 1m),
            RemuneracionMensual.DelPrpa(2020, 1, 100m, 1m),
            RemuneracionMensual.DelPrpa(2020, 2, 300m, 1m),
        ];

        var filas = PlantillaParaBlueCorp.ConRemuneraciones(meses).Hojas[0].Filas;

        Assert.Equal(
            [("01/2020", "100,00"), ("02/2020", "200,00"), ("02/2020", "300,00")],
            filas.Select(f => (((CeldaDeTexto)f[0]).Valor, ((CeldaDeTexto)f[1]).Valor)));
    }

    // Criterio 4: con más de 120 meses, los 120 más recientes, como el promedio.
    [Fact]
    public void ConRemuneraciones_121Meses_DejaAfueraElMasViejo()
    {
        var filas = PlantillaParaBlueCorp.ConRemuneraciones(Meses(121, new DateOnly(2010, 3, 1))).Hojas[0].Filas;

        Assert.Equal(120, filas.Count);
        Assert.Equal("04/2010", ((CeldaDeTexto)filas[0][0]).Valor);
    }

    // Criterio 5: con un renglón que no se entiende no se exporta, y se dice por qué.
    [Fact]
    public void Exportar_RenglonQueNoSeEntiende_NoExportaYLoDice()
    {
        var (planilla, aviso) = PlantillaParaBlueCorp.Exportar("01/2020 1000,50 1\nesto no es un renglón");

        Assert.Null(planilla);
        Assert.Equal("No se exportó: hay 1 renglón que no se entiende. Corríjalo en el cuadro y vuelva a exportar.", aviso);
    }

    [Fact]
    public void Exportar_CuadroVacio_PideElPrpa()
    {
        var (planilla, aviso) = PlantillaParaBlueCorp.Exportar("  ");

        Assert.Null(planilla);
        Assert.Equal("No hay remuneraciones para exportar: abra el PRPA o péguelas en el cuadro.", aviso);
    }

    [Fact]
    public void Exportar_121Meses_LoDiceEnElAviso()
    {
        var texto = string.Join('\n', Enumerable.Range(0, 121).Select(i => new DateOnly(2010, 3, 1).AddMonths(i)).Select(f => $"{f.Month:00}/{f.Year} 1000,50 1"));

        var (planilla, aviso) = PlantillaParaBlueCorp.Exportar(texto);

        Assert.Equal(120, planilla!.Hojas[0].Filas.Count);
        Assert.Equal("Se exportaron 120 renglones con el importe original de cada remuneración (los 120 meses más recientes, como el promedio).", aviso);
    }
}
