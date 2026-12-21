using System.IO.Compression;
using System.Xml.Linq;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Tests.Planillas;

/// <summary>
/// ADR 0022, decisión 2 (opción B): el .xlsx escrito sin paquetes. Se abre como zip y se lee su XML con lo que trae .NET.
/// Datos ficticios.
/// </summary>
public class EscritorDeXlsxTests
{
    private static readonly XNamespace Principal = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static Planilla PlanillaDeEjemplo() => new(
    [
        new HojaDePlanilla("Casos", ["N.º", "Referencia", "Nacimiento", "¿Cumple?"],
        [
            [Celda.Entero(1), Celda.Texto("Pérez & Cía <ficticia> \"S.A.\""), Celda.Fecha(new DateOnly(1960, 1, 1)), Celda.SiNo(true)],
            [Celda.Entero(2), Celda.Texto("=HYPERLINK(\"x\")"), Celda.Fecha(null), Celda.SiNo(false)],
        ]),
        new HojaDePlanilla("Períodos", ["Empleador"], [[Celda.Texto("Ñandú SRL (ficticia)")]]),
    ]);

    [Fact]
    public void Escribir_PlanillaConDosHojas_TieneLasPartesQueExigeElFormato()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        string[] esperadas =
        [
            "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/styles.xml",
            "xl/worksheets/sheet1.xml", "xl/worksheets/sheet2.xml",
        ];
        Assert.Equal(esperadas.Order(StringComparer.Ordinal), zip.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal));
        var libro = Xml(zip, "xl/workbook.xml");
        Assert.Equal(["Casos", "Períodos"], libro.Descendants(Principal + "sheet").Select(s => (string)s.Attribute("name")!));
    }

    [Fact]
    public void Escribir_TextosConCaracteresEspeciales_QuedanIgualesAlLeer()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        var hoja1 = Xml(zip, "xl/worksheets/sheet1.xml");
        Assert.Equal("Pérez & Cía <ficticia> \"S.A.\"", CeldaXml(hoja1, "B2").Value);
        Assert.Equal("Ñandú SRL (ficticia)", CeldaXml(Xml(zip, "xl/worksheets/sheet2.xml"), "A2").Value);
    }

    [Fact]
    public void Escribir_TextoQuePareceFormula_QuedaComoTextoYSinFormulas()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        var hoja1 = Xml(zip, "xl/worksheets/sheet1.xml");
        var celda = CeldaXml(hoja1, "B3");
        Assert.Equal("inlineStr", (string?)celda.Attribute("t"));
        Assert.Equal("=HYPERLINK(\"x\")", celda.Value);
        Assert.Empty(hoja1.Descendants(Principal + "f"));
    }

    [Fact]
    public void Escribir_Fecha_EsNumeroDeExcelConFormatoDeFecha()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        var celda = CeldaXml(Xml(zip, "xl/worksheets/sheet1.xml"), "C2");
        Assert.Equal("21916", celda.Element(Principal + "v")!.Value); // 01/01/1960 en Excel
        Assert.Equal("2", (string?)celda.Attribute("s"));
        var formatos = Xml(zip, "xl/styles.xml").Descendants(Principal + "numFmt").Select(f => (string?)f.Attribute("formatCode"));
        Assert.Contains("dd/mm/yyyy", formatos);
    }

    [Fact]
    public void Escribir_Importe_ConSeparadorDeMilesYDosDecimales()
    {
        var planilla = new Planilla([new HojaDePlanilla("Haber", ["Importe"], [[Celda.Numero(3_290_635.18m)]])]);

        using var zip = Abrir(EscritorDeXlsx.Escribir(planilla));

        var celda = CeldaXml(Xml(zip, "xl/worksheets/sheet1.xml"), "A2");
        Assert.Equal("3290635.18", celda.Element(Principal + "v")!.Value); // el valor no cambia
        var estilos = Xml(zip, "xl/styles.xml");
        var xf = estilos.Descendants(Principal + "cellXfs").Single().Elements(Principal + "xf").ElementAt(int.Parse((string)celda.Attribute("s")!, System.Globalization.CultureInfo.InvariantCulture));
        var formato = estilos.Descendants(Principal + "numFmt").Single(f => (string?)f.Attribute("numFmtId") == (string?)xf.Attribute("numFmtId"));
        Assert.Equal("#,##0.00##########", (string?)formato.Attribute("formatCode"));
    }

    [Fact]
    public void Escribir_FechaAnteriorAMarzoDe1900_ComoTexto()
    {
        var planilla = new Planilla([new HojaDePlanilla("Casos", ["Desde"], [[Celda.Fecha(new DateOnly(1899, 5, 1))]])]);

        using var zip = Abrir(EscritorDeXlsx.Escribir(planilla));

        var celda = CeldaXml(Xml(zip, "xl/worksheets/sheet1.xml"), "A2");
        Assert.Equal("inlineStr", (string?)celda.Attribute("t"));
        Assert.Equal("01/05/1899", celda.Value);
    }

    [Fact]
    public void Escribir_FechaVacia_NoEscribeCelda()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        Assert.DoesNotContain(Xml(zip, "xl/worksheets/sheet1.xml").Descendants(Principal + "c"), c => (string?)c.Attribute("r") == "C3");
    }

    [Fact]
    public void Escribir_SiNoYEntero_ConPalabrasYNumero()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        var hoja1 = Xml(zip, "xl/worksheets/sheet1.xml");
        Assert.Equal("Sí", CeldaXml(hoja1, "D2").Value);
        Assert.Equal("No", CeldaXml(hoja1, "D3").Value);
        Assert.Equal("2", CeldaXml(hoja1, "A3").Element(Principal + "v")!.Value);
        Assert.Null(CeldaXml(hoja1, "A3").Attribute("t"));
    }

    [Fact]
    public void Escribir_Decimal_ConTodosLosDecimalesYPuntoDecimal()
    {
        var planilla = new Planilla([new HojaDePlanilla("Importes", ["Importe", "Vacío"], [[Celda.Numero(3_712_996.7712345m), Celda.Numero(null)]])]);
        using var zip = Abrir(EscritorDeXlsx.Escribir(planilla));

        var hoja = Xml(zip, "xl/worksheets/sheet1.xml");
        Assert.Equal("3712996.7712345", CeldaXml(hoja, "A2").Element(Principal + "v")!.Value);
        Assert.Null(CeldaXml(hoja, "A2").Attribute("t"));
        Assert.DoesNotContain(hoja.Descendants(Principal + "c"), c => (string?)c.Attribute("r") == "B2");
    }

    [Fact]
    public void Escribir_Titulos_EnNegritaYFilaFija()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        var hoja1 = Xml(zip, "xl/worksheets/sheet1.xml");
        Assert.Equal("1", (string?)CeldaXml(hoja1, "A1").Attribute("s"));
        Assert.Equal("N.º", CeldaXml(hoja1, "A1").Value);
        Assert.Equal("frozen", (string?)hoja1.Descendants(Principal + "pane").Single().Attribute("state"));
    }

    [Fact]
    public void Escribir_MismaPlanillaDosVeces_MismosBytes()
    {
        Assert.Equal(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()), EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Casos/2026")]
    [InlineData("Una hoja con un nombre de más de 31 letras")]
    public void Escribir_NombreDeHojaInvalido_Lanza(string nombre)
    {
        var planilla = new Planilla([new HojaDePlanilla(nombre, ["A"], [])]);

        Assert.Throws<ArgumentException>(() => EscritorDeXlsx.Escribir(planilla));
    }

    [Fact]
    public void Escribir_HojasRepetidasOSinHojas_Lanza()
    {
        Assert.Throws<ArgumentException>(() => EscritorDeXlsx.Escribir(new Planilla([])));
        Assert.Throws<ArgumentException>(() => EscritorDeXlsx.Escribir(new Planilla([new HojaDePlanilla("A", [], []), new HojaDePlanilla("a", [], [])])));
    }

    [Theory]
    [InlineData(0, "A")]
    [InlineData(25, "Z")]
    [InlineData(26, "AA")]
    [InlineData(30, "AE")]
    [InlineData(701, "ZZ")]
    [InlineData(702, "AAA")]
    public void LetraDeColumna_Indice_LetraDeExcel(int indice, string letra)
    {
        Assert.Equal(letra, EscritorDeXlsx.LetraDeColumna(indice));
    }

    [Fact]
    public void TextoSeguro_CaracteresDeControl_LosQuitaYDejaTildesYEmojis()
    {
        Assert.Equal("Empresa ficticia 😀 ñ\tA\nB", EscritorDeXlsx.TextoSeguro("Empresa\u0001 ficticia\u000B 😀 ñ\tA\nB￿"));
    }

    [Fact]
    public void TextoSeguro_TextoMasLargoQueElLimiteDeExcel_LoCortaConAviso()
    {
        var largo = new string('a', EscritorDeXlsx.MaximoDeCaracteresPorCelda + 10);

        var seguro = EscritorDeXlsx.TextoSeguro(largo);

        Assert.Equal(EscritorDeXlsx.MaximoDeCaracteresPorCelda, seguro.Length);
        Assert.EndsWith(EscritorDeXlsx.MarcaDeTextoCortado, seguro, StringComparison.Ordinal);
    }

    [Fact]
    public void Escribir_TextoConCaracterDeControl_ElXmlSeLeeSinError()
    {
        var planilla = new Planilla([new HojaDePlanilla("Casos", ["Empleador"], [[Celda.Texto("Pegado de PDF\u0002 (ficticio)")]])]);

        using var zip = Abrir(EscritorDeXlsx.Escribir(planilla));

        Assert.Equal("Pegado de PDF (ficticio)", CeldaXml(Xml(zip, "xl/worksheets/sheet1.xml"), "A2").Value);
    }

    [Fact]
    public void Escribir_ConFilasDeArribaYColumnaInicial_LosTitulosYLosDatosQuedanCorridos()
    {
        var hoja = new HojaDePlanilla("Hoja1", ["Período"], [[Celda.Texto("01/2030")]])
        {
            FilasDeArriba = [[], [Celda.Vacia, Celda.Texto("Título ficticio")]],
            ColumnaInicial = 1,
        };

        using var zip = Abrir(EscritorDeXlsx.Escribir(new Planilla([hoja])));
        var xml = Xml(zip, "xl/worksheets/sheet1.xml");

        Assert.Equal("Título ficticio", CeldaXml(xml, "B2").Value);
        Assert.Equal("Período", CeldaXml(xml, "B3").Value);
        Assert.Equal("01/2030", CeldaXml(xml, "B4").Value);
        Assert.DoesNotContain(xml.Descendants(Principal + "c"), c => ((string)c.Attribute("r")!).StartsWith('A'));
        Assert.Empty(xml.Descendants(Principal + "pane")); // con renglones arriba no se fija nada
        Assert.Equal("8", (string)xml.Descendants(Principal + "col").First().Attribute("width")!); // la columna A corrida, angosta
    }

    [Fact]
    public void Escribir_SinFilasDeArriba_FijaLaFilaDeTitulos()
    {
        using var zip = Abrir(EscritorDeXlsx.Escribir(PlanillaDeEjemplo()));

        Assert.Equal("A2", (string)Xml(zip, "xl/worksheets/sheet1.xml").Descendants(Principal + "pane").Single().Attribute("topLeftCell")!);
    }

    private static ZipArchive Abrir(byte[] bytes) => new(new MemoryStream(bytes), ZipArchiveMode.Read);

    private static XDocument Xml(ZipArchive zip, string parte)
    {
        using var flujo = zip.GetEntry(parte)!.Open();
        return XDocument.Load(flujo);
    }

    private static XElement CeldaXml(XDocument hoja, string referencia) =>
        hoja.Descendants(Principal + "c").Single(c => (string?)c.Attribute("r") == referencia);
}
