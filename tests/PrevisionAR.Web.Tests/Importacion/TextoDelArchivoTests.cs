using System.Text;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>Codificación del archivo abierto para importar (revisión del issue #55). Datos inventados.</summary>
public class TextoDelArchivoTests
{
    private const string Texto = "AUTÓNOMO FICTICIO 01/01/2005 31/12/2006";

    [Fact]
    public void Decodificar_Utf8SinMarca_LeeLosAcentos()
    {
        Assert.Equal(Texto, TextoDelArchivo.Decodificar(Encoding.UTF8.GetBytes(Texto)));
    }

    [Fact]
    public void Decodificar_Utf8ConMarca_QuitaLaMarca()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(Texto)];

        Assert.Equal(Texto, TextoDelArchivo.Decodificar(bytes));
    }

    [Fact]
    public void Decodificar_Latin1SinDeclarar_LeeLosAcentos()
    {
        Assert.Equal(Texto, TextoDelArchivo.Decodificar(Encoding.Latin1.GetBytes(Texto)));
    }

    [Fact]
    public void Decodificar_HtmlQueDeclaraLatin1_LeeLosAcentos()
    {
        var html = $"<html><head><meta charset=\"windows-1252\"></head><body>{Texto}</body></html>";

        Assert.Equal(html, TextoDelArchivo.Decodificar(Encoding.Latin1.GetBytes(html)));
    }

    [Fact]
    public void Decodificar_Utf16ConMarca_LeeElTexto()
    {
        byte[] bytes = [0xFF, 0xFE, .. Encoding.Unicode.GetBytes(Texto)];

        Assert.Equal(Texto, TextoDelArchivo.Decodificar(bytes));
    }
}
