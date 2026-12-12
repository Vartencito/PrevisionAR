using System.Text;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>Carga de la tasa pasiva del BCRA embebida (R016), con su doble control en docs/conocimiento/series-para-reajuste.</summary>
public class CargaDeTasasDeInteresTests
{
    [Fact]
    public void DelPrograma_TasaPasiva_CargaTodosLosDiasSinProblemas()
    {
        var cargadas = CargaDeTasasDeInteres.DelPrograma();

        Assert.Empty(cargadas.Problemas);
        var tasa = Assert.Single(cargadas.Tasas);
        Assert.Equal(new DateOnly(1991, 4, 1), tasa.Desde);
        Assert.True(tasa.Hasta >= new DateOnly(2026, 12, 14));
        Assert.Equal(tasa.Hasta.DayNumber - tasa.Desde.DayNumber + 1, tasa.Serie.Valores.Count);
        // Ejemplo de las notas metodológicas del BCRA (tasmet.pdf) y valores del caso 5 de R016.
        Assert.Equal(3_405.3887m, tasa.Serie.Valores[new DateOnly(2021, 8, 31)]);
        Assert.Equal(4_641.7722m, tasa.Serie.Valores[new DateOnly(2022, 9, 1)]);
        Assert.Equal(24_057.1468m, tasa.Serie.Valores[new DateOnly(2026, 1, 31)]);
        Assert.Equal(27_671.4021m, tasa.Serie.Valores[new DateOnly(2026, 10, 31)]);
    }

    [Theory]
    [InlineData("fecha;valor\n2026-01-01;abc\n", "no se entiende")]
    [InlineData("fecha;valor\n2026-01-01;1.5\n2026-01-01;1.6\n", "está repetido")]
    [InlineData("dia,valor\n2026-01-01;1.5\n", "columnas fecha;valor")]
    [InlineData("fecha;valor\n", "vacía")]
    public void Leer_SerieRota_NoLaOfreceYAvisa(string contenido, string problema)
    {
        var cargadas = CargaDeTasasDeInteres.Leer(Encoding.UTF8.GetBytes(contenido));

        Assert.Empty(cargadas.Tasas);
        Assert.Contains(cargadas.Problemas, p => p.Contains(problema, StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_SinArchivo_AvisaQueNoSePuedenCalcular()
    {
        Assert.Contains("no se pueden calcular", Assert.Single(CargaDeTasasDeInteres.Leer(null).Problemas), StringComparison.Ordinal);
    }
}
