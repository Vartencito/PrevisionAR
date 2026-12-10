using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Tests.ValoresOficiales;

/// <summary>
/// Tests de la ficha R011 (serie de índices), con la serie ficticia de la ficha: 01 a 03/2030 = 100; 04 a 06/2030 = 110;
/// 07 a 09/2030 = 125. No son datos oficiales.
/// </summary>
public class SerieDeIndicesTests
{
    private static readonly DisposicionDeIndices Disposicion0 = new(
        "Disp. ficticia 0/2030", "IF-ficticio-0", "https://www.argentina.gob.ar/ficticia-0",
        new DateOnly(2030, 3, 31), new DateOnly(2030, 4, 1), 2030, 6);

    private static readonly DisposicionDeIndices Disposicion1 = new(
        "Disp. ficticia 1/2030", "IF-ficticio-1", "https://www.argentina.gob.ar/ficticia-1",
        new DateOnly(2030, 6, 30), new DateOnly(2030, 7, 1), 2030, 9);

    private static List<IndiceDelMes> IndicesFicticios() =>
    [
        new(2030, 1, 100m), new(2030, 2, 100m), new(2030, 3, 100m),
        new(2030, 4, 110m), new(2030, 5, 110m), new(2030, 6, 110m),
        new(2030, 7, 125m), new(2030, 8, 125m), new(2030, 9, 125m),
    ];

    private static SerieDeIndices SerieFicticia() => new(IndicesFicticios(), [Disposicion0, Disposicion1]);

    // Caso 1 (Criterio 1)
    [Fact]
    public void CoeficienteDe_MesesEnLaSerie_DivideLosIndices()
    {
        var busqueda = SerieFicticia().CoeficienteDe(2030, 7, 2030, 1);

        Assert.Equal(1.25m, busqueda.Coeficiente);
        Assert.Equal(125m, busqueda.IndiceDeAdquisicion);
        Assert.Equal(100m, busqueda.IndiceDelMes);
        Assert.Null(busqueda.Motivo);
    }

    // Caso 2 (Criterio 1)
    [Fact]
    public void CoeficienteDe_DivisionInexacta_NoRedondea()
    {
        var busqueda = SerieFicticia().CoeficienteDe(2030, 7, 2030, 4);

        Assert.Equal(125m / 110m, busqueda.Coeficiente);
        Assert.Equal(1135.2272727m, decimal.Round(999m * busqueda.Coeficiente!.Value, 7));
    }

    [Fact]
    public void CoeficienteDe_MismoMes_EsUno()
    {
        Assert.Equal(1m, SerieFicticia().CoeficienteDe(2030, 5, 2030, 5).Coeficiente);
    }

    // Caso 4 (Criterio 3)
    [Fact]
    public void CoeficienteDe_MesDelIndiceDespuesDeLaSerie_NoHayCoeficienteYDiceHastaCuando()
    {
        var busqueda = SerieFicticia().CoeficienteDe(2030, 10, 2030, 1);

        Assert.Null(busqueda.Coeficiente);
        Assert.Equal(
            "El índice de 10/2030 todavía no está en esta versión del programa (tiene hasta 09/2030, Disp. ficticia 1/2030). " +
            "Busque si hay una actualización, cargue el índice de la disposición nueva o use los importes actualizados del PRPA.",
            busqueda.Motivo);
    }

    // Caso 5 (Criterio 4)
    [Fact]
    public void CoeficienteConIndice_IndiceCargadoPorElAbogado_LoUsa()
    {
        var busqueda = SerieFicticia().CoeficienteConIndice(140m, 2030, 10, 2030, 1);

        Assert.Equal(1.4m, busqueda.Coeficiente);
        Assert.Equal(140m, busqueda.IndiceDeAdquisicion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CoeficienteConIndice_IndiceCeroONegativo_DevuelveElMotivo(int indice)
    {
        var busqueda = SerieFicticia().CoeficienteConIndice(indice, 2030, 10, 2030, 1);

        Assert.Null(busqueda.Coeficiente);
        Assert.Equal("El índice tiene que ser mayor que cero.", busqueda.Motivo);
    }

    // Criterio 6
    [Fact]
    public void CoeficienteConIndice_MesDevengadoDespuesDelMesDelIndice_EsErrorDeCarga()
    {
        var busqueda = SerieFicticia().CoeficienteConIndice(140m, 2030, 10, 2030, 11);

        Assert.Equal("11/2030 es posterior al mes del índice (10/2030): revise la carga.", busqueda.Motivo);
        Assert.Equal("R011", busqueda.Regla);
    }

    // Caso 6 (Criterio 5)
    [Fact]
    public void CoeficienteDe_MesDevengadoAntesDeLaSerie_PideElCoeficienteOElDelPrpa()
    {
        var busqueda = SerieFicticia().CoeficienteDe(2030, 7, 2029, 12);

        Assert.Null(busqueda.Coeficiente);
        Assert.Equal(125m, busqueda.IndiceDeAdquisicion);
        Assert.Equal(
            "La serie de índices empieza en 01/2030. Para 12/2029, cargue el coeficiente o use el importe actualizado del PRPA.",
            busqueda.Motivo);
    }

    // Caso 7 (Criterio 6)
    [Fact]
    public void CoeficienteDe_MesDevengadoDespuesDelMesDelIndice_EsErrorDeCarga()
    {
        var busqueda = SerieFicticia().CoeficienteDe(2030, 4, 2030, 5);

        Assert.Null(busqueda.Coeficiente);
        Assert.Equal("05/2030 es posterior al mes del índice (04/2030): revise la carga.", busqueda.Motivo);
    }

    // Caso 10 (Criterio 9)
    [Fact]
    public void Constructor_MesFaltante_Lanza()
    {
        var indices = IndicesFicticios();
        indices.RemoveAt(4);

        var error = Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(indices, [Disposicion0, Disposicion1]));
        Assert.Contains("Falta el mes 05/2030", error.Message, StringComparison.Ordinal);
    }

    // Caso 10 (Criterio 9)
    [Fact]
    public void Constructor_MesRepetido_Lanza()
    {
        var indices = IndicesFicticios();
        indices.Insert(2, new IndiceDelMes(2030, 2, 100m));

        var error = Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(indices, [Disposicion0, Disposicion1]));
        Assert.Contains("02/2030 está repetido", error.Message, StringComparison.Ordinal);
    }

    // Caso 10 (Criterio 9)
    [Fact]
    public void Constructor_IndiceCero_Lanza()
    {
        var indices = IndicesFicticios();
        indices[2] = new IndiceDelMes(2030, 3, 0m);

        var error = Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(indices, [Disposicion0, Disposicion1]));
        Assert.Contains("03/2030", error.Message, StringComparison.Ordinal);
    }

    // Criterio 9
    [Fact]
    public void Constructor_MesesDesordenados_Lanza()
    {
        var indices = IndicesFicticios();
        (indices[3], indices[4]) = (indices[4], indices[3]);

        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(indices, [Disposicion0, Disposicion1]));
    }

    // Criterio 9
    [Fact]
    public void Constructor_DisposicionSinFuente_Lanza()
    {
        var sinFuente = Disposicion1 with { Fuente = " " };

        var error = Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(IndicesFicticios(), [Disposicion0, sinFuente]));
        Assert.Contains("no tiene fuente", error.Message, StringComparison.Ordinal);
    }

    // Criterio 9
    [Fact]
    public void Constructor_UltimaDisposicionNoLlegaAlUltimoMes_Lanza()
    {
        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(IndicesFicticios(), [Disposicion0]));
    }

    // Criterio 9
    [Fact]
    public void Constructor_DisposicionesDesordenadas_Lanza()
    {
        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(IndicesFicticios(), [Disposicion1, Disposicion0 with { UltimoMes = 9 }]));
    }

    // Criterio 9
    [Fact]
    public void Constructor_SinMesesOSinDisposiciones_Lanza()
    {
        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices([], [Disposicion1]));
        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(IndicesFicticios(), []));
    }

    // Caso 11 (Criterio 10)
    [Fact]
    public void DisposicionPara_CeseOSolicitud_DevuelveLaQueLaAlcanza()
    {
        var serie = SerieFicticia();

        Assert.Equal(Disposicion1, serie.DisposicionParaCese(new DateOnly(2030, 6, 30)));
        Assert.Equal(Disposicion0, serie.DisposicionParaSolicitud(new DateOnly(2030, 6, 30)));
        Assert.Equal(Disposicion1, serie.DisposicionParaSolicitud(new DateOnly(2030, 7, 1)));
        Assert.Null(serie.DisposicionParaCese(new DateOnly(2030, 1, 1)));
    }

    // Criterio 10
    [Fact]
    public void DisposicionPara_FechaDelTrimestreSiguienteALaUltima_NoDevuelveNinguna()
    {
        // La siguiente a la "1/2030" regiría para ceses desde el 30/09/2030 y solicitudes desde el 01/10/2030.
        var serie = SerieFicticia();

        Assert.Equal(Disposicion1, serie.DisposicionParaCese(new DateOnly(2030, 9, 29)));
        Assert.Null(serie.DisposicionParaCese(new DateOnly(2030, 9, 30)));
        Assert.Equal(Disposicion1, serie.DisposicionParaSolicitud(new DateOnly(2030, 9, 30)));
        Assert.Null(serie.DisposicionParaSolicitud(new DateOnly(2030, 10, 1)));
    }

    // Criterio 9
    [Fact]
    public void Constructor_DisposicionQueNoAgregaUnTrimestre_Lanza()
    {
        var error = Assert.Throws<SerieDeIndicesInvalidaException>(() =>
            new SerieDeIndices(IndicesFicticios(), [Disposicion0 with { UltimoMes = 5 }, Disposicion1]));
        Assert.Contains("tres meses más", error.Message, StringComparison.Ordinal);
    }

    // Criterio 9
    [Fact]
    public void Constructor_DisposicionSinAnexo_Lanza()
    {
        Assert.Throws<SerieDeIndicesInvalidaException>(() => new SerieDeIndices(IndicesFicticios(), [Disposicion0, Disposicion1 with { Anexo = "" }]));
    }

    // Caso 12 (Criterio 11)
    [Fact]
    public void Busquedas_CualquierResultado_LlevanR011()
    {
        var serie = SerieFicticia();

        Assert.Equal("R011", serie.Buscar(2030, 1).Regla);
        Assert.Equal("R011", serie.Buscar(2031, 1).Regla);
        Assert.Equal("R011", serie.CoeficienteDe(2030, 7, 2030, 1).Regla);
        Assert.Equal("R011", serie.CoeficienteDe(2030, 4, 2030, 5).Regla);
        Assert.Equal("R011", serie.CoeficienteDe(2030, 7, 2029, 12).Regla);
        Assert.Equal("R011", serie.CoeficienteConIndice(140m, 2030, 10, 2030, 1).Regla);
    }

    [Fact]
    public void Version_DiceHastaCuandoYLaDisposicion()
    {
        Assert.Equal("hasta 09/2030 (Disp. ficticia 1/2030)", SerieFicticia().Version);
    }

    [Theory]
    [InlineData(2030, 0)]
    [InlineData(2030, 13)]
    [InlineData(1899, 1)]
    [InlineData(int.MaxValue, 1)]
    public void Buscar_MesOAnioFueraDeRango_Lanza(int anio, int mes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SerieFicticia().Buscar(anio, mes));
    }
}
