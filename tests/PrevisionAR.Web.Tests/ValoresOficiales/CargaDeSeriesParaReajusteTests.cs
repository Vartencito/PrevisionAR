using System.Text;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>Series del reajuste (ficha R014) que viajan dentro del programa.</summary>
public class CargaDeSeriesParaReajusteTests
{
    private static readonly SeriesParaReajusteCargadas DelPrograma =
        CargaDeSeriesParaReajuste.DelPrograma(CargaDeValoresOficiales.DelPrograma().Tabla);

    [Fact]
    public void DelPrograma_TraeLasCuatroSeriesSinProblemas()
    {
        Assert.Empty(DelPrograma.Problemas);
        Assert.Equal(
            [CargaDeSeriesParaReajuste.Ripte, CargaDeSeriesParaReajuste.IsbicCalificado, CargaDeSeriesParaReajuste.IsbicNoCalificado, CargaDeSeriesParaReajuste.Movilidad],
            DelPrograma.Series.Select(s => s.Nombre));
        var ripte = DelPrograma.Buscar(CargaDeSeriesParaReajuste.Ripte)!;
        Assert.Equal("07/1994", ripte.Desde);
        Assert.Equal(1_646_344.54m, ripte.Serie.Valores[(2026, 1)]);
        Assert.Equal("01/1988", DelPrograma.Buscar(CargaDeSeriesParaReajuste.IsbicCalificado)!.Desde);
        Assert.Contains("09/2015 a 09/2016", DelPrograma.Buscar(CargaDeSeriesParaReajuste.IsbicNoCalificado)!.Aviso, StringComparison.Ordinal);
    }

    [Fact]
    public void DelPrograma_MovilidadSuma2009a2024YLaTablaMensualEnFraccion()
    {
        var movilidad = DelPrograma.Buscar(CargaDeSeriesParaReajuste.Movilidad)!;

        Assert.True(movilidad.Serie.SonPorcentajes);
        Assert.Equal("03/2009", movilidad.Desde);
        Assert.Equal(0.1169m, movilidad.Serie.Valores[(2009, 3)]);
        Assert.Equal(0.0418m, movilidad.Serie.Valores[(2024, 7)]); // Res. ANSES 320/2024: 4,18 %
        Assert.False(movilidad.Serie.Valores.ContainsKey((2020, 3)));
        Assert.Contains("03/2020", movilidad.Aviso, StringComparison.Ordinal);
    }

    [Fact]
    public void DelPrograma_Cd001ConLasSeriesDelPrograma_DaElCoeficienteDelCaso12()
    {
        // Ficha R014, caso 12: ISBIC hasta 02/2009, movilidad hasta 12/2019 y RIPTE hasta 01/2026.
        static SerieParaReajuste Serie(string nombre) => DelPrograma.Buscar(nombre)!.Serie;
        var meses = ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(
            2026, 1, CorteDeDecimales.SinCortar,
            [new(Serie(CargaDeSeriesParaReajuste.IsbicCalificado), 2009, 2), new(Serie(CargaDeSeriesParaReajuste.Movilidad), 2019, 12), new(Serie(CargaDeSeriesParaReajuste.Ripte), 2026, 1)],
            [new RemuneracionAReajustar(2015, 12, 1m), new RemuneracionAReajustar(2005, 5, 1m), new RemuneracionAReajustar(2020, 6, 1m)])).Meses;

        Assert.Equal(108.672655m, Math.Round(meses[0].Coeficiente!.Value, 6, MidpointRounding.AwayFromZero));
        Assert.NotNull(meses[1].Coeficiente); // tramo ISBIC: sale del índice de 02/2009 y empalma con la movilidad
        Assert.Equal("RIPTE 06/2020 a 01/2026", meses[2].Tramos);
    }

    [Fact]
    public void Leer_SinUnArchivo_LoDiceYDejaUsarLasDemas()
    {
        var ripte = Encoding.UTF8.GetBytes("mes;ripte\n2030-01;100.5\n2030-02;101\n");

        var cargadas = CargaDeSeriesParaReajuste.Leer(ripte, null, null, null);

        Assert.Equal([CargaDeSeriesParaReajuste.Ripte], cargadas.Series.Select(s => s.Nombre));
        Assert.Contains("El programa no trae la serie ISBIC.", cargadas.Problemas);
        Assert.Contains("El programa no trae la serie movilidad.", cargadas.Problemas);
    }

    [Theory]
    [InlineData("mes;ripte\n2030-1;100\n", "aaaa-mm")]
    [InlineData("mes;ripte\n2030-01;1.000,5\n", "punto decimal")]
    [InlineData("mes;ripte\n2030-01;100\n2030-01;101\n", "repetido")]
    [InlineData("mes;otra\n2030-01;100\n", "falta la columna \"ripte\"")]
    public void Leer_FilaMal_NoUsaLaSerieYDiceDonde(string contenido, string problema)
    {
        var cargadas = CargaDeSeriesParaReajuste.Leer(Encoding.UTF8.GetBytes(contenido), null, null, null);

        Assert.Null(cargadas.Buscar(CargaDeSeriesParaReajuste.Ripte));
        Assert.Contains(cargadas.Problemas, p => p.Contains(problema, StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_MovilidadConMesRepetido_NoLaUsa()
    {
        var movilidad = Encoding.UTF8.GetBytes("mes;porcentaje\n2030-01;0.1\n2030-01;0.2\n");

        var cargadas = CargaDeSeriesParaReajuste.Leer(null, null, movilidad, null);

        Assert.Null(cargadas.Buscar(CargaDeSeriesParaReajuste.Movilidad));
        Assert.Contains(cargadas.Problemas, p => p.Contains("repetido", StringComparison.Ordinal));
    }
}
