using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Tests.ValoresOficiales;

/// <summary>
/// Tests de la ficha R010 (valores mensuales de movilidad) con una tabla ficticia de 01/2030 a 03/2030.
/// Los casos con datos reales y el control de la movilidad están en
/// PrevisionAR.Web.Tests/ValoresOficiales, porque los datos viven en la Web.
/// </summary>
public class TablaDeValoresMensualesTests
{
    private static ValoresDelMes Fila(int anio, int mes, decimal haberMinimo = 100m, string norma = "") =>
        new(anio, mes, 1m, haberMinimo, haberMinimo * 7, haberMinimo / 2, haberMinimo / 3, haberMinimo * 11,
            norma == "" ? $"Res. ficticia {mes}/{anio}" : norma, "https://www.boletinoficial.gob.ar/ficticio");

    private static TablaDeValoresMensuales TablaFicticia() =>
        new([Fila(2030, 1, 100m), Fila(2030, 2, 110m), Fila(2030, 3, 120m)]);

    [Fact]
    public void Buscar_MesEnLaTabla_DevuelveSusValoresConNormaYRegla()
    {
        // Criterio 1
        var busqueda = TablaFicticia().Buscar(2030, 2);

        Assert.NotNull(busqueda.Valores);
        Assert.Null(busqueda.Motivo);
        Assert.Equal(110m, busqueda.Valores.HaberMinimo);
        Assert.Equal("Res. ficticia 2/2030", busqueda.Valores.Norma);
        Assert.Equal("https://www.boletinoficial.gob.ar/ficticio", busqueda.Valores.Fuente);
        Assert.Equal("R010", busqueda.Regla);
    }

    [Theory]
    [InlineData(1, 100)]
    [InlineData(3, 120)]
    public void Buscar_PrimerYUltimoMes_DevuelveSusValores(int mes, int haberMinimo)
    {
        // Criterio 1
        Assert.Equal(haberMinimo, TablaFicticia().Buscar(2030, mes).Valores!.HaberMinimo);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(28)]
    public void BuscarPorFecha_CualquierDiaDelMes_UsaElMes(int dia)
    {
        // Criterio 2
        var busqueda = TablaFicticia().Buscar(new DateOnly(2030, 2, dia));

        Assert.Equal(110m, busqueda.Valores!.HaberMinimo);
    }

    [Fact]
    public void Buscar_MesPosteriorAlUltimo_SinValoresYDiceHastaCuandoLlega()
    {
        // Caso 5 (Criterio 3)
        var busqueda = TablaFicticia().Buscar(2030, 4);

        Assert.Null(busqueda.Valores);
        Assert.Equal(
            "Los valores de 04/2030 todavía no están en esta versión del programa (tiene hasta 03/2030, Res. ficticia 3/2030). " +
            "Busque si hay una actualización o cargue el valor de la resolución de ANSES.",
            busqueda.Motivo);
        Assert.Equal("R010", busqueda.Regla);
    }

    [Fact]
    public void Buscar_MesAnteriorAlPrimero_SinValoresYDiceDesdeCuandoEmpieza()
    {
        // Caso 6 (Criterio 4)
        var busqueda = TablaFicticia().Buscar(2029, 12);

        Assert.Null(busqueda.Valores);
        Assert.Equal(
            "Esta versión del programa tiene valores desde 01/2030. Para 12/2029, cargue el valor de la resolución de ANSES de ese mes.",
            busqueda.Motivo);
    }

    [Fact]
    public void Constructor_ConHueco_RechazaYDiceElMesQueFalta()
    {
        // Caso 7 (Criterio 5)
        var error = Assert.Throws<TablaDeValoresInvalidaException>(() =>
            new TablaDeValoresMensuales([Fila(2030, 1), Fila(2030, 3)]));

        Assert.Equal("Falta el mes 02/2030: la tabla no puede tener huecos.", error.Message);
    }

    [Fact]
    public void Constructor_HuecoEnCambioDeAnio_DiceElMesQueFalta()
    {
        // Criterio 5
        var error = Assert.Throws<TablaDeValoresInvalidaException>(() =>
            new TablaDeValoresMensuales([Fila(2029, 12), Fila(2030, 2)]));

        Assert.Contains("01/2030", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_MesRepetido_Rechaza()
    {
        // Criterio 5
        var error = Assert.Throws<TablaDeValoresInvalidaException>(() =>
            new TablaDeValoresMensuales([Fila(2030, 1), Fila(2030, 1)]));

        Assert.Equal("El mes 01/2030 está repetido.", error.Message);
    }

    [Fact]
    public void Constructor_MesesDesordenados_Rechaza()
    {
        // Criterio 5
        var error = Assert.Throws<TablaDeValoresInvalidaException>(() =>
            new TablaDeValoresMensuales([Fila(2030, 2), Fila(2030, 1)]));

        Assert.Contains("en orden", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_NormaVacia_Rechaza()
    {
        // Criterio 5
        var fila = Fila(2030, 1) with { Norma = " " };

        var error = Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([fila]));

        Assert.Equal("El mes 01/2030 no tiene norma.", error.Message);
    }

    [Fact]
    public void Constructor_FuenteVacia_Rechaza()
    {
        // Criterio 5
        var fila = Fila(2030, 1) with { Fuente = "" };

        var error = Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([fila]));

        Assert.Equal("El mes 01/2030 no tiene fuente.", error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ImporteCeroONegativo_Rechaza(int pbu)
    {
        // Criterio 5
        var fila = Fila(2030, 1) with { Pbu = pbu };

        var error = Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([fila]));

        Assert.Equal("El mes 01/2030 tiene un importe cero o negativo.", error.Message);
    }

    [Fact]
    public void Constructor_HaberMinimoMayorQueMaximo_Rechaza()
    {
        // Criterio 5
        var fila = Fila(2030, 1) with { HaberMaximo = 50m };

        var error = Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([fila]));

        Assert.Contains("haber mínimo es mayor que el máximo", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_BaseMinimaMayorQueMaxima_Rechaza()
    {
        // Criterio 5
        var fila = Fila(2030, 1) with { BaseImponibleMaxima = 1m };

        var error = Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([fila]));

        Assert.Contains("base imponible mínima es mayor que la máxima", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2030, 0)]
    [InlineData(2030, 13)]
    [InlineData(1899, 12)]
    [InlineData(2101, 1)]
    public void Constructor_MesInvalido_Rechaza(int anio, int mes)
    {
        // Criterio 5
        Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([Fila(anio, mes)]));
    }

    [Fact]
    public void Constructor_SinFilas_Rechaza()
    {
        // Criterio 5
        Assert.Throws<TablaDeValoresInvalidaException>(() => new TablaDeValoresMensuales([]));
    }

    [Fact]
    public void Version_DiceElUltimoMesYSuNorma()
    {
        // Caso 8 (Criterio 6)
        Assert.Equal("hasta 03/2030 (Res. ficticia 3/2030)", TablaFicticia().Version);
    }

    [Theory]
    [InlineData(2030, 13)]
    [InlineData(2101, 1)]
    [InlineData(int.MaxValue, 1)]
    public void Buscar_MesOAnioFueraDeRango_LanzaArgumentOutOfRange(int anio, int mes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TablaFicticia().Buscar(anio, mes));
    }

    [Fact]
    public void Constructor_CambiarLaListaDespues_NoCambiaLaTabla()
    {
        var filas = new List<ValoresDelMes> { Fila(2030, 1) };
        var tabla = new TablaDeValoresMensuales(filas);

        filas.Add(Fila(2030, 2));

        Assert.Single(tabla.Filas);
    }
}
