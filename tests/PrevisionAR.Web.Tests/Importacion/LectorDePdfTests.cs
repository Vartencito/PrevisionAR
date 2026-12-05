using PrevisionAR.Web.Importacion;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>
/// Lectura del PDF de la historia laboral (ADR 0014, fase 1, sin IA). Los PDF se arman en cada test con PdfPig y datos
/// ficticios: ningún PDF real entra al repositorio (CLAUDE.md, regla 6).
/// </summary>
public sealed class LectorDePdfTests
{
    // La misma tabla que usa ImportadorDeHistoriaLaboralTests (datos ficticios), separada en columnas. Sin acentos: la
    // fuente estándar con la que PdfPig escribe PDF no los tiene (los PDF reales traen sus propias fuentes).
    private static readonly string[][] Tabla =
    [
        ["Periodo", "CUIT", "Empleador", "Remuneracion"],
        ["01/2010", "30-22222222-9", "FABRICA DE PRUEBA", "$ 10.000,00"],
        ["02/2010", "30-22222222-9", "FABRICA DE PRUEBA", "$ 10.000,00"],
        ["03/2010", "30-22222222-9", "FABRICA DE PRUEBA", "$ 10.500,00"],
        ["06/2010", "30-22222222-9", "FABRICA DE PRUEBA", "$ 11.000,00"],
    ];

    private static readonly double[] Columnas = [50, 120, 220, 400];

    // Dibuja la tabla columna por columna (no renglón por renglón), como hacen muchos generadores de PDF: el lector
    // tiene que rearmar los renglones por su posición, no por el orden interno del archivo.
    private static byte[] PdfConTabla(params Action<PdfDocumentBuilder, PdfDocumentBuilder.AddedFont>[] paginasExtra)
    {
        var pdf = new PdfDocumentBuilder();
        var fuente = pdf.AddStandard14Font(Standard14Font.Helvetica);
        var pagina = pdf.AddPage(PageSize.A4);
        pagina.AddText("HISTORIA LABORAL (ficticia)", 12, new PdfPoint(50, 780), fuente);
        for (var columna = Columnas.Length - 1; columna >= 0; columna--)
        {
            for (var fila = 0; fila < Tabla.Length; fila++)
            {
                pagina.AddText(Tabla[fila][columna], 9, new PdfPoint(Columnas[columna], 740 - (fila * 14)), fuente);
            }
        }

        foreach (var extra in paginasExtra)
        {
            extra(pdf, fuente);
        }

        return pdf.Build();
    }

    private static string TextoDeLaTabla() =>
        "HISTORIA LABORAL (ficticia)\n" + string.Join("\n", Tabla.Select(fila => string.Join("    ", fila)));

    private static string[] Resumen(ResultadoDeImportacion resultado) =>
        resultado.Periodos.Select(p => $"{p.Desde:yyyy-MM-dd}|{p.Hasta:yyyy-MM-dd}|{p.Empleador}|{p.Observacion}").ToArray();

    [Fact]
    public void Leer_TablaDibujadaPorColumnas_RearmaLosRenglones()
    {
        var lectura = LectorDePdf.Leer(PdfConTabla());

        Assert.Null(lectura.Error);
        var pagina = Assert.Single(lectura.Paginas);
        Assert.Equal("HISTORIA LABORAL (ficticia)", pagina.Lineas[0]);
        Assert.Equal("01/2010    30-22222222-9    FABRICA DE PRUEBA    $ 10.000,00", pagina.Lineas[2]);
        Assert.Equal(6, pagina.Lineas.Count);
    }

    [Fact]
    public void Leer_HistoriaLaboralFicticia_ElImportadorProponeLoMismoQueConElTextoPegado()
    {
        var desdePdf = ImportadorDeHistoriaLaboral.Leer(LectorDePdf.Leer(PdfConTabla()).Texto);
        var desdeTexto = ImportadorDeHistoriaLaboral.Leer(TextoDeLaTabla());

        Assert.Equal(2, desdePdf.Periodos.Count);
        Assert.Equal(Resumen(desdeTexto), Resumen(desdePdf));
        Assert.Equal(desdeTexto.NoLeidas, desdePdf.NoLeidas);
    }

    [Fact]
    public void Leer_PaginaSinTexto_SeInformaComoPosiblementeEscaneada()
    {
        var bytes = PdfConTabla((pdf, _) => pdf.AddPage(PageSize.A4));

        var lectura = LectorDePdf.Leer(bytes);

        Assert.Null(lectura.Error);
        Assert.Equal([2], lectura.PaginasSinTexto);
        Assert.Equal(2, lectura.Paginas.Count);
    }

    [Theory]
    [InlineData(new int[0], null)]
    [InlineData(new[] { 2 }, "La página 2 del PDF no tiene texto (parece escaneada) y no se leyó: revísela a mano.")]
    [InlineData(new[] { 2, 3 }, "Las páginas 2, 3 del PDF no tienen texto (parecen escaneadas) y no se leyeron: revíselas a mano.")]
    [InlineData(new[] { 1, 2, 3 }, "El PDF no tiene texto: parece escaneado (una imagen) y todavía no se puede leer. Cargue los períodos a mano.")]
    public void AvisoDePaginasSinTexto_SegunLasPaginasVacias_DiceCualesRevisar(int[] vacias, string? esperado)
    {
        var paginas = Enumerable.Range(1, 3).Select(n => new PaginaDePdf(n, vacias.Contains(n) ? [] : ["texto"])).ToList();

        Assert.Equal(esperado, new LecturaDePdf(paginas, null).AvisoDePaginasSinTexto);
    }

    [Theory]
    [InlineData("vacio")]
    [InlineData("texto")]
    [InlineData("cortado")]
    public void Leer_ArchivoQueNoEsUnPdfValido_DevuelveMensajeSinLanzar(string tipo)
    {
        var bytes = tipo switch
        {
            "vacio" => [],
            "texto" => "Esto no es un PDF."u8.ToArray(),
            _ => PdfConTabla()[..200],
        };

        var lectura = LectorDePdf.Leer(bytes);

        Assert.Equal(LectorDePdf.MensajeNoEsPdf, lectura.Error);
        Assert.Empty(lectura.Paginas);
        Assert.Equal(string.Empty, lectura.Texto);
    }

    [Fact]
    public void Leer_ArchivoMasGrandeQueElMaximo_DevuelveMensaje()
    {
        var lectura = LectorDePdf.Leer(new byte[LectorDePdf.TamanioMaximoEnBytes + 1]);

        Assert.Contains("demasiado grande", lectura.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_MasPaginasQueElMaximo_DevuelveMensaje()
    {
        var pdf = new PdfDocumentBuilder();
        for (var i = 0; i <= LectorDePdf.MaximoDePaginas; i++)
        {
            pdf.AddPage(PageSize.A4);
        }

        var lectura = LectorDePdf.Leer(pdf.Build());

        Assert.Contains($"{LectorDePdf.MaximoDePaginas + 1} páginas", lectura.Error, StringComparison.Ordinal);
    }
}
