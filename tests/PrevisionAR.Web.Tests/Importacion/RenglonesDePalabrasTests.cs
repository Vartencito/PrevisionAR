using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>Rearmado de renglones con palabras ubicadas a mano (ADR 0019). Datos ficticios.</summary>
public class RenglonesDePalabrasTests
{
    private static PalabraUbicada P(string texto, double x, double y) => new(texto, x, y, texto.Length * 10, 20);

    [Fact]
    public void Armar_PalabrasDesordenadasEnDosRenglones_LasOrdenaPorAlturaYPorIzquierda()
    {
        // Palabras muy separadas: cada una es una columna (cuatro espacios entre columnas).
        var palabras = new[]
        {
            P("1250000,5000", 600, 101), P("2016", 10, 100), P("PESOS", 300, 98),
            P("2016", 10, 150), P("1262500,7500", 600, 152),
        };

        var renglones = RenglonesDePalabras.Armar(palabras, anguloDelTexto: 0);

        Assert.Equal(["2016    PESOS    1250000,5000", "2016    1262500,7500"], renglones);
    }

    [Fact]
    public void Armar_HojaGirada_EnderezaAntesDeAgrupar()
    {
        // La hoja baja 3 grados hacia la derecha: sin enderezar, el final de un renglón queda a la altura del siguiente.
        var inclinacion = Math.Tan(3 * Math.PI / 180);
        PalabraUbicada Girada(string texto, double x, double y) => P(texto, x, y + (x * inclinacion));
        var palabras = new[]
        {
            Girada("2016", 10, 100), Girada("01.01.2016", 200, 100), Girada("1250000,5000", 900, 100),
            Girada("2016", 10, 140), Girada("01.02.2016", 200, 140), Girada("1262500,7500", 900, 140),
        };

        var renglones = RenglonesDePalabras.Armar(palabras, anguloDelTexto: 3);

        Assert.Equal(["2016    01.01.2016    1250000,5000", "2016    01.02.2016    1262500,7500"], renglones);
    }

    [Fact]
    public void Armar_HuecoGrandeEntrePalabras_LoMarcaComoOtraColumna()
    {
        var palabras = new[] { P("EMPRESA", 10, 100), P("FICTICIA", 90, 100), P("SA", 175, 100), P("01/03/2010", 400, 100) };

        var renglones = RenglonesDePalabras.Armar(palabras, anguloDelTexto: 0);

        Assert.Equal(["EMPRESA FICTICIA SA    01/03/2010"], renglones);
    }

    [Fact]
    public void Armar_SinPalabras_SinRenglones()
    {
        Assert.Empty(RenglonesDePalabras.Armar([P(" ", 0, 0)], 0));
    }

    [Theory]
    [InlineData("46561, 110000", "[dato privado]")]
    [InlineData("01.03 .2016", "01.03.2016")]
    [InlineData("01.03 . 2016", "01.03.2016")]
    [InlineData("2016 1 PESOS", "2016 1 PESOS")]
    [InlineData("31.01.2016 1 PESOS", "31.01.2016 1 PESOS")]
    public void UnirNumerosPartidos_SignoEntreCifras_LoUneSinCambiarCifras(string renglon, string esperado)
    {
        Assert.Equal(esperado, RenglonesDePalabras.UnirNumerosPartidos(renglon));
    }
}
