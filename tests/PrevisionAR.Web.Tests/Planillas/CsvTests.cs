using System.IO.Compression;
using System.Text;
using PrevisionAR.Web.Planillas;

namespace PrevisionAR.Web.Tests.Planillas;

/// <summary>ADR 0022: escritor y lector de CSV para Excel en español de Argentina. Datos ficticios.</summary>
public class CsvTests
{
    private static readonly HojaDePlanilla Hoja = new("Períodos", ["N.º", "Empleador", "Desde", "Con aportes"],
    [
        [Celda.Entero(1), Celda.Texto("Pérez; Gómez \"ficticia\""), Celda.Fecha(new DateOnly(1990, 1, 5)), Celda.SiNo(true)],
        [Celda.Entero(2), Celda.Texto("=HYPERLINK(\"x\")"), Celda.Fecha(null)],
    ]);

    [Fact]
    public void Escribir_Hoja_PuntoYComaFechasYComillas()
    {
        var csv = EscritorDeCsv.Escribir(Hoja);

        Assert.Equal(
            "N.º;Empleador;Desde;Con aportes\r\n"
            + "1;\"Pérez; Gómez \"\"ficticia\"\"\";05/01/1990;Sí\r\n"
            + "2;\"'=HYPERLINK(\"\"x\"\")\";;\r\n",
            csv);
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+54 11", "'+54 11")]
    [InlineData("-dato", "'-dato")]
    [InlineData("@SUMA", "'@SUMA")]
    [InlineData("Empresa ficticia", "Empresa ficticia")]
    [InlineData("Línea 1\nLínea 2", "\"Línea 1\nLínea 2\"")]
    public void Texto_ValorQueExcelTomariaComoFormula_LoNeutraliza(string valor, string esperado)
    {
        Assert.Equal(esperado, EscritorDeCsv.Texto(valor));
    }

    [Fact]
    public void ABytes_EmpiezaConBomUtf8()
    {
        var bytes = EscritorDeCsv.ABytes("ñ");

        Assert.Equal([0xEF, 0xBB, 0xBF, 0xC3, 0xB1], bytes);
    }

    [Fact]
    public void Comprimir_DosHojas_UnCsvPorHoja()
    {
        using var zip = new ZipArchive(new MemoryStream(EscritorDeCsv.Comprimir([("a.csv", Hoja), ("b.csv", Hoja)])), ZipArchiveMode.Read);

        Assert.Equal(["a.csv", "b.csv"], zip.Entries.Select(e => e.FullName));
    }

    [Fact]
    public void Escribir_Decimal_ConComaYSinMiles()
    {
        var csv = EscritorDeCsv.Escribir(new HojaDePlanilla("Importes", ["Importe"], [[Celda.Numero([dato privado]m)], [Celda.Numero(-0.5m)]]));

        Assert.Equal("Importe\r\n[dato privado]\r\n-0,5\r\n", csv);
    }

    [Fact]
    public void Leer_LoQueEscribeElEscritor_MismosValoresYNumeroDeLinea()
    {
        var lectura = LectorDeCsv.Leer(EscritorDeCsv.ABytes(EscritorDeCsv.Escribir(Hoja)));

        Assert.Null(lectura.Error);
        Assert.Equal(["N.º", "Empleador", "Desde", "Con aportes"], lectura.Titulos);
        Assert.Equal(["1", "Pérez; Gómez \"ficticia\"", "05/01/1990", "Sí"], lectura.Filas[0].Valores);
        Assert.Equal(2, lectura.Filas[0].Numero);
        Assert.Equal(3, lectura.Filas[1].Numero);
    }

    [Fact]
    public void Leer_SeparadorComaYSinBom_LoDetecta()
    {
        var lectura = LectorDeCsv.Leer(Encoding.UTF8.GetBytes("a,b,c\n1,\"x,y\",3\n"));

        Assert.Equal(["a", "b", "c"], lectura.Titulos);
        Assert.Equal(["1", "x,y", "3"], lectura.Filas[0].Valores);
    }

    [Fact]
    public void Leer_ArchivoSinUtf8ComoLoGuardaExcel_RecuperaLasTildes()
    {
        var lectura = LectorDeCsv.Leer(Encoding.Latin1.GetBytes("Empleador;Año\nÑandú ficticia;1990\n"));

        Assert.Equal(["Empleador", "Año"], lectura.Titulos);
        Assert.Equal("Ñandú ficticia", lectura.Filas[0].Valores[0]);
    }

    [Fact]
    public void Leer_ComillaEnMedioDeUnaCelda_EsParteDelTextoYNoUneFilas()
    {
        var lectura = LectorDeCsv.Leer(Encoding.UTF8.GetBytes("a;b\r\nLocal 5\";1\r\nEmpresa \"X\" SA;2\r\nTaller 2\";3\r\n"));

        Assert.Equal(3, lectura.Filas.Count);
        Assert.Equal("Local 5\"", lectura.Filas[0].Valores[0]);
        Assert.Equal("Empresa \"X\" SA", lectura.Filas[1].Valores[0]);
    }

    [Fact]
    public void Leer_ArchivoEnWindows1252ConComillasTipograficas_LasRecupera()
    {
        byte[] bytes = [.. Encoding.ASCII.GetBytes("Empleador\n"), 0x93, .. Encoding.ASCII.GetBytes("La Ficticia"), 0x94, 0x20, 0x96, 0x20, 0xD1];

        var lectura = LectorDeCsv.Leer(bytes);

        Assert.Equal("\u201CLa Ficticia\u201D \u2013 \u00D1", lectura.Filas[0].Valores[0]);
    }

    [Fact]
    public void Leer_SaltoDeLineaDentroDeComillas_UnaSolaCelda()
    {
        var lectura = LectorDeCsv.Leer(Encoding.UTF8.GetBytes("a;b\r\n\"uno\r\ndos\";2\r\n3;4"));

        Assert.Equal("uno\r\ndos", lectura.Filas[0].Valores[0]);
        Assert.Equal(["3", "4"], lectura.Filas[1].Valores);
        Assert.Equal(4, lectura.Filas[1].Numero);
    }

    [Fact]
    public void Leer_FilasVaciasQueDejaExcel_LasIgnora()
    {
        var lectura = LectorDeCsv.Leer(Encoding.UTF8.GetBytes("a;b\r\n1;2\r\n;\r\n;;\r\n"));

        Assert.Single(lectura.Filas);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \r\n ;; \r\n")]
    public void Leer_Vacio_Error(string texto)
    {
        Assert.Equal(LectorDeCsv.MensajeVacio, LectorDeCsv.Leer(Encoding.UTF8.GetBytes(texto)).Error);
    }

    [Fact]
    public void Leer_ComillasSinCerrar_Error()
    {
        Assert.Equal(LectorDeCsv.MensajeComillas, LectorDeCsv.Leer(Encoding.UTF8.GetBytes("a;b\n\"sin cerrar;2\n")).Error);
    }

    [Fact]
    public void Leer_ArchivoDeMasDe5Megas_Error()
    {
        Assert.Equal(LectorDeCsv.MensajeGrande, LectorDeCsv.Leer(new byte[LectorDeCsv.TamanioMaximoEnBytes + 1]).Error);
    }

    [Fact]
    public void EscribirSeguidas_DosHojas_NombreColumnasYUnRenglonEnBlancoEntreEllas()
    {
        var hojas = new[]
        {
            new HojaDePlanilla("Primera", ["A", "B"], [[Celda.Texto("x"), Celda.Numero(1.5m)]]),
            new HojaDePlanilla("Segunda", ["C"], [[Celda.Entero(2)]]),
        };

        var csv = EscritorDeCsv.EscribirSeguidas(hojas);

        Assert.Equal("Primera\r\nA;B\r\nx;1,5\r\n\r\nSegunda\r\nC\r\n2\r\n", csv);
    }
}
