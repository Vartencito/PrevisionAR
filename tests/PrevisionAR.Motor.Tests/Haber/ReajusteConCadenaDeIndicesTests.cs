using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Reajuste con una cadena de índices (ficha R014), con las series ficticias de la ficha y el caso 12 de CD-001 con datos
/// oficiales (docs/conocimiento/series-para-reajuste/).
/// </summary>
public class ReajusteConCadenaDeIndicesTests
{
    private static SerieParaReajuste Serie(string nombre, bool porcentajes, params decimal[] valores) =>
        new(nombre, valores.Select((v, i) => (Clave: (2030, i + 1), Valor: v)).ToDictionary(x => x.Clave, x => x.Valor), porcentajes);

    private static readonly SerieParaReajuste A = Serie("A", false, 100m, 110m, 121m, 133.1m);
    private static readonly SerieParaReajuste B = Serie("B", false, 200m, 220m, 242m, 266.2m);
    private static readonly SerieParaReajuste C = Serie("C", true, 0m, 0.10m, 0.10m, 0.10m);
    private static readonly SerieParaReajuste D = Serie("D", true, 0.05m, 0.10m);

    private static TramoDeLaCadena Hasta(SerieParaReajuste serie, int mes, int anio = 2030) => new(serie, anio, mes);

    private static ResultadoDeReajuste Calcular(
        TramoDeLaCadena[] cadena, (int Anio, int Mes, decimal Importe)[] meses, int mesDeAdquisicion = 4,
        CorteDeDecimales corte = CorteDeDecimales.SinCortar) =>
        ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(
            2030, mesDeAdquisicion, corte, cadena, meses.Select(m => new RemuneracionAReajustar(m.Anio, m.Mes, m.Importe)).ToList()));

    private static readonly TramoDeLaCadena[] CadenaAyB = [Hasta(A, 2), Hasta(B, 4)];

    [Fact]
    public void Calcular_MesEnElUltimoTramo_DivideElFinalPorElMes()
    {
        // Caso 1 (Criterio 1)
        var mes = Assert.Single(Calcular([Hasta(A, 4)], [(2030, 2, 1_000m)]).Meses);

        Assert.Equal(1.21m, mes.Coeficiente);
        Assert.Equal(1_210m, mes.Actualizada);
        Assert.Null(mes.Motivo);
    }

    [Fact]
    public void Calcular_MesEnUnTramoAnterior_EncadenaLosTramos()
    {
        // Caso 2 (Criterio 2)
        var mes = Assert.Single(Calcular(CadenaAyB, [(2030, 1, 1_000m)]).Meses);

        Assert.Equal(1.331m, mes.Coeficiente);
        Assert.Equal(1_331m, mes.Actualizada);
    }

    [Fact]
    public void Calcular_BordeDelEmpalme_ElUltimoMesEsDelTramoQueTermina()
    {
        // Caso 3 (Criterio 2)
        var meses = Calcular(CadenaAyB, [(2030, 2, 1_000m), (2030, 3, 1_000m)]).Meses;

        Assert.Equal(1.21m, meses[0].Coeficiente);
        Assert.Equal("A 02/2030 a 02/2030; B 02/2030 a 04/2030", meses[0].Tramos);
        Assert.Equal(1.1m, meses[1].Coeficiente);
        Assert.Equal("B 03/2030 a 04/2030", meses[1].Tramos);
    }

    [Fact]
    public void Calcular_SerieDePorcentajesQueEmpiezaEnCero_LaAcumula()
    {
        // Caso 4 (Criterio 3)
        var mes = Assert.Single(Calcular([Hasta(C, 4)], [(2030, 1, 1_000m)]).Meses);

        Assert.Equal(1.331m, mes.Coeficiente);
        Assert.Equal(1_331m, mes.Actualizada);
    }

    [Fact]
    public void Calcular_SerieDePorcentajes_Vale100ElMesAnteriorAlPrimerAumento()
    {
        // Caso 5 (Criterio 3)
        var meses = Calcular([Hasta(D, 2)], [(2029, 12, 1_000m), (2030, 1, 1_000m)], mesDeAdquisicion: 2).Meses;

        Assert.Equal(1.155m, meses[0].Coeficiente);
        Assert.Equal(1_155m, meses[0].Actualizada);
        Assert.Equal(1.1m, meses[1].Coeficiente);
        Assert.Equal(1_100m, meses[1].Actualizada);
    }

    [Theory]
    [InlineData(CorteDeDecimales.TruncarA4, "443.6888")]
    [InlineData(CorteDeDecimales.RedondearA4, "443.6889")]
    public void Calcular_CorteElegido_LoAplicaComoR011(CorteDeDecimales corte, string esperado)
    {
        // Caso 6 (Criterio 4): 333,35 × 1,331 = 443,68885, un empate exacto que redondea hacia arriba.
        var mes = Assert.Single(Calcular(CadenaAyB, [(2030, 1, 333.35m)], corte: corte).Meses);

        Assert.Equal(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), mes.Actualizada);
    }

    [Fact]
    public void Calcular_SerieSinElFinalDelTramo_SinCoeficienteYDiceQueFalta()
    {
        // Caso 7 (Criterio 5)
        var mes = Assert.Single(Calcular([Hasta(A, 5)], [(2030, 2, 1_000m)], mesDeAdquisicion: 5).Meses);

        Assert.Null(mes.Coeficiente);
        Assert.Null(mes.Actualizada);
        Assert.Equal("La serie A no tiene 05/2030.", mes.Motivo);
    }

    [Fact]
    public void Calcular_MesAnteriorALaSerie_SinCoeficienteYDiceQueFalta()
    {
        // Caso 8 (Criterio 5)
        var mes = Assert.Single(Calcular([Hasta(A, 4)], [(2029, 12, 1_000m)]).Meses);

        Assert.Null(mes.Coeficiente);
        Assert.Equal("La serie A no tiene 12/2029.", mes.Motivo);
    }

    [Fact]
    public void Calcular_SerieDePorcentajesConUnHueco_DesdeElHuecoNoHayIndice()
    {
        // Criterio 5: un mes ausente es un faltante, no un 0 %.
        var conHueco = new SerieParaReajuste("M", new Dictionary<(int, int), decimal> { [(2030, 1)] = 0.1m, [(2030, 3)] = 0.1m }, SonPorcentajes: true);

        var mes = Assert.Single(Calcular([Hasta(conHueco, 3)], [(2030, 1, 1_000m)], mesDeAdquisicion: 3).Meses);

        Assert.Equal("La serie M no tiene 02/2030, y sin ese mes no hay índice desde ahí.", mes.Motivo);
    }

    [Theory]
    [InlineData("vacía", "no tiene tramos")]
    [InlineData("decrece", "tiene que terminar después")]
    [InlineData("repite", "tiene que terminar después")]
    [InlineData("no llega a la adquisición", "mes de adquisición")]
    public void Calcular_CadenaInvalida_LaRechazaConMensajeClaro(string cual, string mensaje)
    {
        // Caso 9 (Criterio 6)
        TramoDeLaCadena[] cadena = cual switch
        {
            "vacía" => [],
            "decrece" => [Hasta(A, 3), Hasta(B, 2)],
            "repite" => [Hasta(A, 2), Hasta(B, 2)],
            _ => [Hasta(A, 3)],
        };

        var error = Assert.Throws<ArgumentException>(() => Calcular(cadena, [(2030, 1, 1_000m)]));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, 10, "¿Cargó 10 en vez de 0,10?")]
    [InlineData(true, -1, "como fracción")]
    [InlineData(false, 0, "mayor que 0")]
    public void Calcular_SerieConValoresImposibles_LaRechaza(bool porcentajes, int valor, string mensaje)
    {
        var serie = Serie("X", porcentajes, valor, valor);

        var error = Assert.Throws<ArgumentException>(() => Calcular([Hasta(serie, 2)], [(2030, 1, 1_000m)], mesDeAdquisicion: 2));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SerieConMesInvalido_LaRechazaNombrandoLaSerie()
    {
        var serie = new SerieParaReajuste("X", new Dictionary<(int, int), decimal> { [(2030, 13)] = 1m, [(2030, 1)] = 1m });

        var error = Assert.Throws<ArgumentException>(() => Calcular([Hasta(serie, 1)], [], mesDeAdquisicion: 1));

        Assert.Contains("La serie X", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_FaltaElFinalDeUnTramoIntermedio_SoloSeCaenEseTramoYLosAnteriores()
    {
        // Criterio 5 (enunciado 6): sin A de 03/2030, el tramo A y el anterior quedan sin coeficiente; B sigue.
        var sinMarzo = new SerieParaReajuste("A", new Dictionary<(int, int), decimal> { [(2030, 1)] = 100m, [(2030, 2)] = 110m });
        TramoDeLaCadena[] cadena = [Hasta(B, 1), Hasta(sinMarzo, 3), Hasta(B, 4)];

        var meses = Calcular(cadena, [(2030, 1, 1_000m), (2030, 2, 1_000m), (2030, 4, 1_000m)]).Meses;

        Assert.Equal("La serie A no tiene 03/2030.", meses[0].Motivo);
        Assert.Equal("La serie A no tiene 03/2030.", meses[1].Motivo);
        Assert.Equal(1m, meses[2].Coeficiente);
    }

    [Fact]
    public void Calcular_PorcentajesQueCruzanElAnio_AcumulaSinCortarEnDiciembre()
    {
        var serie = new SerieParaReajuste("M", new Dictionary<(int, int), decimal> { [(2029, 12)] = 0.1m, [(2030, 1)] = 0.1m }, SonPorcentajes: true);

        var mes = Assert.Single(Calcular([Hasta(serie, 1)], [(2029, 11, 1_000m)], mesDeAdquisicion: 1).Meses);

        Assert.Equal(1.21m, mes.Coeficiente);
    }

    [Fact]
    public void Calcular_MesPosteriorALaAdquisicion_NoLoReajusta()
    {
        // Caso 10 (Criterio 7)
        var mes = Assert.Single(Calcular([Hasta(A, 4)], [(2030, 5, 1_000m)]).Meses);

        Assert.Null(mes.Actualizada);
        Assert.Contains("posterior al mes de adquisición", mes.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_Siempre_LlevaR014YLosTramosUsados()
    {
        // Caso 11 (Criterio 8)
        var resultado = Calcular(CadenaAyB, [(2030, 1, 1_000m)]);

        Assert.Equal("R014", resultado.Regla);
        Assert.Equal("A 01/2030 a 02/2030; B 02/2030 a 04/2030", resultado.Meses[0].Tramos);
    }

    [Fact]
    public void Calcular_RenglonConMesImposible_NoLoReajustaYSigueConLosDemas()
    {
        var meses = Calcular([Hasta(A, 4)], [(2030, 13, 1_000m), (2030, 4, 1_000m)]).Meses;

        Assert.NotNull(meses[0].Motivo);
        Assert.Equal(1m, meses[1].Coeficiente);
    }

    /// <summary>
    /// Movilidad 01/2016 a 12/2019 de movilidad-2009-2024.csv (Res. ANSES 28/2016, 298/2016, 34-E/2017, 176-E/2017 y
    /// Res. SSS 2-E/2018, 6/2018, 10/2018, 2/2018, 4/2019, 8/2019, 12/2019, 27/2019). Para 12/2015 alcanza desde 01/2016:
    /// la base 100 queda en 12/2015 y los meses anteriores no cambian el cociente.
    /// </summary>
    private static readonly SerieParaReajuste Movilidad2016a2019 = new(
        "Movilidad",
        new Dictionary<(int, int), decimal>
        {
            [(2016, 3)] = 0.1535m, [(2016, 9)] = 0.1416m, [(2017, 3)] = 0.1296m, [(2017, 9)] = 0.1332m,
            [(2018, 3)] = 0.0571m, [(2018, 6)] = 0.0569m, [(2018, 9)] = 0.0668m, [(2018, 12)] = 0.0778m,
            [(2019, 3)] = 0.1183m, [(2019, 6)] = 0.1074m, [(2019, 9)] = 0.1222m, [(2019, 12)] = 0.0874m,
        }.Concat(Enumerable.Range(0, 48)
                .Select(i => (2016 + i / 12, i % 12 + 1))
                .Where(m => m is not ((2016, 3) or (2016, 9) or (2017, 3) or (2017, 9) or (2018, 3) or (2018, 6) or (2018, 9)
                    or (2018, 12) or (2019, 3) or (2019, 6) or (2019, 9) or (2019, 12)))
                .Select(m => KeyValuePair.Create(m, 0m)))
            .ToDictionary(),
        SonPorcentajes: true);

    [Theory]
    [InlineData("49574.33", "108.672655")] // RIPTE 12/2019 del PDF oficial de septiembre de 2026
    [InlineData("49574.34", "108.672633")] // el mismo mes con un centavo más: da exacto el informe de referencia
    public void Calcular_CadenaDelCaso12_CoeficienteDe122015ConLasSeriesOficiales(string ripte122019, string esperado)
    {
        // Caso 12 (Criterios 2 y 3): ISBIC hasta 02/2009, movilidad hasta 12/2019 y RIPTE hasta 01/2026 (adquisición).
        // El ISBIC no interviene en 12/2015: va vacío. RIPTE 01/2026 = 1.646.344,54 (ripte.csv).
        var invariante = System.Globalization.CultureInfo.InvariantCulture;
        var isbic = new SerieParaReajuste("ISBIC", new Dictionary<(int, int), decimal>());
        var ripte = new SerieParaReajuste("RIPTE", new Dictionary<(int, int), decimal>
        {
            [(2019, 12)] = decimal.Parse(ripte122019, invariante),
            [(2026, 1)] = 1_646_344.54m,
        });

        var mes = Assert.Single(ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(
            2026, 1, CorteDeDecimales.SinCortar, [new(isbic, 2009, 2), new(Movilidad2016a2019, 2019, 12), new(ripte, 2026, 1)],
            [new RemuneracionAReajustar(2015, 12, 1m)])).Meses);

        Assert.Equal(decimal.Parse(esperado, invariante), Math.Round(mes.Coeficiente!.Value, 6, MidpointRounding.AwayFromZero));
        Assert.Equal("Movilidad 12/2015 a 12/2019; RIPTE 12/2019 a 01/2026", mes.Tramos);
    }

    // Casos 13 y 14: serie E = 100 de 04/2020 a 03/2030 y 200 en 04/2030 (adquisición); 120 meses de 450, coeficiente 2.
    private static ResultadoDeReajuste ReajusteDelCaso13()
    {
        var meses = Enumerable.Range(0, 121).Select(i => (Anio: 2020 + (i + 3) / 12, Mes: (i + 3) % 12 + 1)).ToList();
        var e = new SerieParaReajuste("E", meses.ToDictionary(m => (m.Anio, m.Mes), m => m == (2030, 4) ? 200m : 100m));
        return ReajusteConCadenaDeIndices.Calcular(new DatosDeReajuste(
            2030, 4, CorteDeDecimales.SinCortar, [new(e, 2030, 4)],
            meses.Take(120).Select(m => new RemuneracionAReajustar(m.Anio, m.Mes, 450m)).ToList()));
    }

    private static readonly PeriodoDeAportesAutonomos[] AutonomoDelCaso13 = [new(2029, 4, 2030, 3, "C", 12, 300m)];

    [Fact]
    public void PromedioReajustado_MesesSimultaneosConTope_RecortaLaReajustadaYLaRentaEnProporcion()
    {
        // Caso 13 (Criterio 9)
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(ReajusteDelCaso13(), tope: 1_000m, AutonomoDelCaso13)!;

        Assert.Equal(885.00m, promedio.Promedio);
        Assert.Equal(3_000m, promedio.Autonomos!.Suma);
        Assert.Equal(250.00m, promedio.Autonomos.Promedio);
        Assert.Equal(12, promedio.Autonomos.MesesSimultaneos);
        Assert.Equal(12, promedio.Autonomos.MesesConRecorte);
        var abril2029 = promedio.Detalle.Single(m => (m.Mes.Anio, m.Mes.Mes) == (2029, 4));
        Assert.Equal(900m, abril2029.Actualizada);
        Assert.Equal(750m, abril2029.Computada);
        Assert.Equal(300m, abril2029.Renta); // la renta del PRPA no se reajusta
        Assert.Equal(250m, abril2029.RentaComputada);
    }

    [Fact]
    public void PromedioReajustado_MesesSimultaneosSinTope_NoRecorta()
    {
        // Caso 14 (Criterio 9)
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(ReajusteDelCaso13(), tope: null, AutonomoDelCaso13)!;

        Assert.Equal(900.00m, promedio.Promedio);
        Assert.Equal(300.00m, promedio.Autonomos!.Promedio);
        Assert.Equal(0, promedio.Autonomos.MesesConRecorte);
    }

    [Fact]
    public void PromedioReajustado_SumaIgualAlTope_NoRecorta()
    {
        // Criterio 9: 900 + 300 = 1.200 no pasa un tope de 1.200.
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(ReajusteDelCaso13(), tope: 1_200m, AutonomoDelCaso13)!;

        Assert.Equal(900.00m, promedio.Promedio);
        Assert.Equal(300.00m, promedio.Autonomos!.Promedio);
        Assert.Equal(0, promedio.Autonomos.MesesConRecorte);
    }

    [Fact]
    public void PromedioReajustado_RentaFueraDeLos120Meses_EntraEntera()
    {
        // Criterio 9: 01 a 03/2020 no tienen dependencia en el promedio; sus rentas no se recortan.
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(
            ReajusteDelCaso13(), tope: 1_000m, [new(2020, 1, 2020, 3, "C", 3, 300m), .. AutonomoDelCaso13])!;

        Assert.Equal(885.00m, promedio.Promedio);
        Assert.Equal(15, promedio.Autonomos!.Meses);
        Assert.Equal(12, promedio.Autonomos.MesesSimultaneos);
        Assert.Equal(260.00m, promedio.Autonomos.Promedio); // (3 × 300 + 12 × 250) ÷ 15
    }

    [Fact]
    public void PromedioReajustado_SinAutonomos_EsElPromedioDeLasReajustadas()
    {
        // Caso 16: sin rehacer el recorte, la pantalla no pasa los períodos y cada mes solo lleva el tope (900 < 1.000).
        var promedio = ReajusteConCadenaDeIndices.PromedioReajustado(ReajusteDelCaso13(), tope: 1_000m, [])!;

        Assert.Equal(900.00m, promedio.Promedio);
        Assert.Null(promedio.Autonomos);
    }

    [Fact]
    public void PromedioReajustado_UnMesSinCoeficiente_NoHayPromedio()
    {
        var reajuste = Calcular([Hasta(A, 4)], [(2029, 12, 1_000m)]);

        Assert.Null(ReajusteConCadenaDeIndices.PromedioReajustado(reajuste, tope: null, []));
    }
}
