using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Actualización mes a mes de la ficha R011, con la serie ficticia de la ficha: 01 a 03/2030 = 100; 04 a 06/2030 = 110;
/// 07 a 09/2030 = 125. La serie en sí (criterios 9 y 10) está en SerieDeIndicesTests; CD-001 (caso 13) en Web.Tests.
/// </summary>
public class ActualizacionDeRemuneracionesTests
{
    private static readonly SerieDeIndices Serie = new(
        [
            new(2030, 1, 100m), new(2030, 2, 100m), new(2030, 3, 100m),
            new(2030, 4, 110m), new(2030, 5, 110m), new(2030, 6, 110m),
            new(2030, 7, 125m), new(2030, 8, 125m), new(2030, 9, 125m),
        ],
        [
            new("Disp. ficticia 0/2030", "IF-ficticio-0", "https://www.argentina.gob.ar/ficticia-0", new DateOnly(2030, 3, 31), new DateOnly(2030, 4, 1), 2030, 6),
            new("Disp. ficticia 1/2030", "IF-ficticio-1", "https://www.argentina.gob.ar/ficticia-1", new DateOnly(2030, 6, 30), new DateOnly(2030, 7, 1), 2030, 9),
        ]);

    private static ResultadoDeActualizacion Calcular(
        RemuneracionAActualizar renglon, int mesDelIndice = 7, CorteDeDecimales corte = CorteDeDecimales.SinCortar, IndiceCargado? cargado = null) =>
        ActualizacionDeRemuneraciones.Calcular(new DatosDeActualizacion(2030, mesDelIndice, corte, [renglon], cargado), Serie);

    [Fact]
    public void Calcular_MesEnLaSerie_RemuneracionPorCoeficiente()
    {
        // Caso 1 (Criterios 1 y 7)
        var m = Calcular(new(2030, 1, 1_000m)).Meses.Single();

        Assert.Equal(1.25m, m.Coeficiente);
        Assert.Equal(1_250m, m.Actualizada);
        Assert.Equal(OrigenDeLaActualizada.SerieOficial, m.Origen);
        Assert.Equal("serie oficial (Disp. ficticia 1/2030)", m.Fuente);
    }

    [Theory]
    [InlineData(CorteDeDecimales.TruncarA4, "1135.2272")]
    [InlineData(CorteDeDecimales.RedondearA4, "1135.2273")]
    public void Calcular_CorteElegido_LoAplica(CorteDeDecimales corte, string esperado)
    {
        // Caso 3 (Criterio 2)
        Assert.Equal(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), Calcular(new(2030, 4, 999m), corte: corte).Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_SinCortar_NoRedondea()
    {
        // Caso 2 (Criterios 1 y 2)
        var m = Calcular(new(2030, 4, 999m)).Meses.Single();

        Assert.Equal(125m / 110m, m.Coeficiente);
        Assert.Equal(1_135.22727272m, Math.Truncate(m.Actualizada!.Value * 100_000_000m) / 100_000_000m);
    }

    [Fact]
    public void Calcular_MesDelIndiceFueraDeLaSerie_SinCoeficientesYDiceHastaCuando()
    {
        // Caso 4 (Criterio 3)
        var r = Calcular(new(2030, 1, 1_000m), mesDelIndice: 10);

        Assert.Contains("tiene hasta 09/2030, Disp. ficticia 1/2030", r.Motivo, StringComparison.Ordinal);
        Assert.Null(r.Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_IndiceCargadoPorElAbogado_LoUsaYLoDice()
    {
        // Caso 5 (Criterios 4 y 7)
        var r = Calcular(new(2030, 1, 1_000m), mesDelIndice: 10, cargado: new IndiceCargado(140m, "Disp. ficticia 2/2030"));
        var m = r.Meses.Single();

        Assert.Null(r.Motivo);
        Assert.Equal(1.4m, m.Coeficiente);
        Assert.Equal(1_400m, m.Actualizada);
        Assert.Equal(OrigenDeLaActualizada.IndiceDelAbogado, m.Origen);
        Assert.Equal("índice cargado por el abogado (Disp. ficticia 2/2030)", m.Fuente);
    }

    [Fact]
    public void Calcular_IndiceCargadoSinNorma_NoLoUsa()
    {
        // Criterio 4: el índice cargado tiene que decir de qué disposición sale.
        var r = Calcular(new(2030, 1, 1_000m), mesDelIndice: 10, cargado: new IndiceCargado(140m, " "));

        Assert.Contains("de qué disposición", r.Motivo, StringComparison.Ordinal);
        Assert.Null(r.Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_MesAnteriorALaSerie_PideCoeficienteOPrpa()
    {
        // Caso 6 (Criterio 5)
        var m = Calcular(new(2029, 12, 1_000m)).Meses.Single();

        Assert.Null(m.Actualizada);
        Assert.Contains("empieza en 01/2030", m.Motivo, StringComparison.Ordinal);
        Assert.Contains("coeficiente", m.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_MesPosteriorAlDelIndice_ErrorDeCarga()
    {
        // Caso 7 (Criterio 6): aunque traiga coeficiente del abogado.
        var m = Calcular(new(2030, 5, 1_000m, CoeficienteDelAbogado: 2m), mesDelIndice: 4).Meses.Single();

        Assert.Null(m.Actualizada);
        Assert.Equal("05/2030 es posterior al mes del índice (04/2030): revise la carga.", m.Motivo);
    }

    [Fact]
    public void Calcular_CoeficienteDelAbogado_PisaElDeLaSerie()
    {
        // Caso 8 (Criterios 5 y 7)
        var m = Calcular(new(2030, 1, 1_000m, CoeficienteDelAbogado: 2m)).Meses.Single();

        Assert.Equal(2_000m, m.Actualizada);
        Assert.Equal(OrigenDeLaActualizada.CoeficienteDelAbogado, m.Origen);
        Assert.Equal("coeficiente cargado por el abogado", m.Fuente);
    }

    [Fact]
    public void Calcular_CoeficienteDelAbogadoCero_NoLoUsa()
    {
        // Criterio 7: un dato tipeado imposible no pasa en silencio.
        var m = Calcular(new(2030, 1, 1_000m, CoeficienteDelAbogado: 0m)).Meses.Single();

        Assert.Null(m.Actualizada);
        Assert.Contains("mayor que cero", m.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ActualizadoDelPrpa_DaLaDiferenciaYPuedeUsarlo()
    {
        // Caso 9 (Criterio 8)
        var comparado = Calcular(new(2030, 1, 1_000m, ActualizadoDelPrpa: 1_249.90m)).Meses.Single();
        var usado = Calcular(new(2030, 1, 1_000m, ActualizadoDelPrpa: 1_249.90m, UsarElDelPrpa: true)).Meses.Single();
        var sinPrpa = Calcular(new(2030, 1, 1_000m, UsarElDelPrpa: true)).Meses.Single();

        Assert.Equal(0.10m, comparado.DiferenciaConPrpa);
        Assert.Equal(1_249.90m, usado.Actualizada);
        Assert.Equal(OrigenDeLaActualizada.Prpa, usado.Origen);
        Assert.Null(sinPrpa.Actualizada);
        Assert.Contains("no lo trae", sinPrpa.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_Siempre_LlevaR011YLaVersionDeLaSerie()
    {
        // Caso 12 (Criterio 11)
        var r = Calcular(new(2030, 1, 1_000m));

        Assert.Equal("R011", r.Regla);
        Assert.Equal("hasta 09/2030 (Disp. ficticia 1/2030)", r.VersionDeLaSerie);
    }

    [Fact]
    public void Calcular_IndiceCargadoParaUnMesQueLaSerieTiene_NoPisaElOficial()
    {
        // Criterio 4: el índice cargado es solo para un mes que la serie no tiene.
        var r = Calcular(new(2030, 1, 1_000m), mesDelIndice: 7, cargado: new IndiceCargado(140m, "Disp. ficticia 2/2030"));

        Assert.Contains("La serie ya tiene el índice de 07/2030", r.Motivo, StringComparison.Ordinal);
        Assert.Null(r.Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_IndiceCargadoCero_NoLoUsa()
    {
        // Criterio 4
        var r = Calcular(new(2030, 1, 1_000m), mesDelIndice: 10, cargado: new IndiceCargado(0m, "Disp. ficticia 2/2030"));

        Assert.Contains("mayor que cero", r.Motivo, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1800, 1)]
    [InlineData(2030, 13)]
    public void Calcular_RenglonConMesImposible_NoLoActualizaYSigueConLosDemas(int anio, int mes)
    {
        // Criterio 6: un renglón imposible no se calcula ni corta el resto, aunque traiga coeficiente.
        var r = ActualizacionDeRemuneraciones.Calcular(
            new DatosDeActualizacion(2030, 7, CorteDeDecimales.SinCortar, [new(anio, mes, 1_000m, CoeficienteDelAbogado: 2m), new(2030, 1, 1_000m)]), Serie);

        Assert.Contains("no es un mes válido", r.Meses[0].Motivo, StringComparison.Ordinal);
        Assert.Equal(1_250m, r.Meses[1].Actualizada);
    }

    [Fact]
    public void Calcular_MesDelIndiceImposible_NadaSeActualiza()
    {
        // Criterio 6
        var r = Calcular(new(2030, 1, 1_000m, CoeficienteDelAbogado: 2m), mesDelIndice: 13);

        Assert.StartsWith("Mes del índice:", r.Motivo, StringComparison.Ordinal);
        Assert.Null(r.Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_MismoMesQueElIndice_CoeficienteUno()
    {
        // Criterio 1
        Assert.Equal(1m, Calcular(new(2030, 7, 1_000m)).Meses.Single().Coeficiente);
    }

    [Fact]
    public void Calcular_DevengadoDiciembreIndiceEnero_NoEsPosterior()
    {
        // Criterio 6: el control cruza el año.
        var r = ActualizacionDeRemuneraciones.Calcular(
            new DatosDeActualizacion(2031, 1, CorteDeDecimales.SinCortar, [new(2030, 12, 1_000m, CoeficienteDelAbogado: 1.5m)]), Serie);

        Assert.Equal(1_500m, r.Meses.Single().Actualizada);
    }

    [Fact]
    public void Calcular_SinRenglones_ResultadoVacio()
    {
        Assert.Empty(ActualizacionDeRemuneraciones.Calcular(new DatosDeActualizacion(2030, 7, CorteDeDecimales.SinCortar, []), Serie).Meses);
    }

    [Fact]
    public void Calcular_UsarElDelPrpaEnCeroOConCoeficiente_ReglasDePrecedencia()
    {
        // Criterio 8: el PRPA en cero no se usa; "usar el del PRPA" gana sobre el coeficiente del mismo mes.
        var cero = Calcular(new(2030, 1, 1_000m, ActualizadoDelPrpa: 0m, UsarElDelPrpa: true)).Meses.Single();
        var gana = Calcular(new(2030, 1, 1_000m, CoeficienteDelAbogado: 2m, ActualizadoDelPrpa: 1_249.90m, UsarElDelPrpa: true)).Meses.Single();
        var conCoeficiente = Calcular(new(2030, 1, 1_000m, CoeficienteDelAbogado: 2m, ActualizadoDelPrpa: 1_249.90m)).Meses.Single();

        Assert.Null(cero.Actualizada);
        Assert.Equal(OrigenDeLaActualizada.Prpa, gana.Origen);
        Assert.Equal(750.10m, conCoeficiente.DiferenciaConPrpa);
    }
}
