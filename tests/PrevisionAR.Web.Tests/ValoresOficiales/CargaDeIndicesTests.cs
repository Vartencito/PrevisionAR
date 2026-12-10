using System.Text;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>Lectura de los archivos de la serie de índices (ficha R011, ADR 0024), con datos ficticios de 2030.</summary>
public class CargaDeIndicesTests
{
    private const string Disposiciones =
        "norma;anexo;boletin_oficial;ceses_desde;solicitudes_desde;ultimo_mes;fuente\n" +
        "Disp. ficticia 1/2030;IF-ficticio-1;2030-06-10;2030-06-30;2030-07-01;2030-03;https://www.argentina.gob.ar/normativa/ficticia";

    private static IndicesCargados Cargar(string indices, string disposiciones = Disposiciones) =>
        CargaDeIndices.Leer(Encoding.UTF8.GetBytes(indices), Encoding.UTF8.GetBytes(disposiciones));

    [Fact]
    public void Leer_ArchivosBienArmados_ArmaLaSerie()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100.5\n2030-03;191456.015558325");

        Assert.Empty(cargados.Problemas);
        Assert.NotNull(cargados.Serie);
        Assert.Equal(191456.015558325m, cargados.Serie.UltimoMes.Indice);
        Assert.Equal("hasta 03/2030 (Disp. ficticia 1/2030)", cargados.Serie.Version);
        Assert.Equal(new DateOnly(2030, 7, 1), cargados.Serie.UltimaDisposicion.SolicitudesDesde);
    }

    [Fact]
    public void Leer_IndiceConComaDecimal_DiceLaLinea()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100,5\n2030-03;101");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.StartsWith("Archivo de índices, línea 3:", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_MesMalEscrito_DiceLaLinea()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n02/2030;100\n2030-03;101");

        Assert.Contains(cargados.Problemas, p => p.Contains("aaaa-mm", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_FaltaUnaColumna_LoDice()
    {
        var cargados = Cargar("mes;valor\n2030-01;100");

        Assert.Contains("Archivo de índices: falta la columna \"indice\".", cargados.Problemas);
    }

    [Fact]
    public void Leer_FuenteNoOficial_LaRechaza()
    {
        var disposiciones = Disposiciones.Replace("https://www.argentina.gob.ar/normativa/ficticia", "https://jorgevega.com.ar/x", StringComparison.Ordinal);

        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100\n2030-03;101", disposiciones);

        Assert.Contains(cargados.Problemas, p => p.Contains("la fuente tiene que ser", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_FechaMalEscrita_LaRechaza()
    {
        var disposiciones = Disposiciones.Replace("2030-06-30", "30/06/2030", StringComparison.Ordinal);

        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100\n2030-03;101", disposiciones);

        Assert.Contains(cargados.Problemas, p => p.Contains("\"ceses_desde\" tiene que ser una fecha", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_SerieConHueco_DevuelveElProblemaDelMotor()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-03;101");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.Contains("Falta el mes 02/2030", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_UltimaDisposicionNoCoincideConElUltimoMes_LoDice()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.Contains("tienen que coincidir", StringComparison.Ordinal));
    }
}
