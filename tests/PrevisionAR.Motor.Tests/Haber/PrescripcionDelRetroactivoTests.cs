using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Prescripción de las diferencias (ficha R018). Se aplica dentro de R015 y R017 (ADR 0026). Datos ficticios.</summary>
public class PrescripcionDelRetroactivoTests
{
    private static ResultadoDePrescripcion Prescripcion(DateOnly reclamo, MesDeCorteDeLaPrescripcion corte = MesDeCorteDeLaPrescripcion.Completo) =>
        PrescripcionDelRetroactivo.Calcular(new DatosDePrescripcion(reclamo, corte));

    private static ResultadoDeDiferencias Diferencias(ResultadoDePrescripcion prescripcion, params (int Anio, int Mes, decimal Diferencia)[] meses) =>
        DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(
            [.. meses.Select(m => new MesAComparar(m.Anio, m.Mes, 1_000_000m, 1_000_000m + m.Diferencia, 1_000_000m + m.Diferencia))],
            CriterioDelHaberMaximo.Aplicar)
        {
            Prescripcion = prescripcion,
        });

    [Fact]
    public void Calcular_MesesAnterioresAlLimite_QuedanEnCero()
    {
        // Caso 1 (Criterios 1 y 6)
        var p = Prescripcion(new DateOnly(2030, 3, 15));
        var r = Diferencias(p, (2028, 1, 100_000m), (2028, 2, 100_000m), (2028, 4, 100_000m));

        Assert.Equal(new DateOnly(2028, 3, 15), p.Limite);
        Assert.Equal("R018", p.Regla);
        Assert.Equal([0m, 0m, 100_000m], r.Meses.Select(m => m.Neto));
        Assert.True(r.Meses[0].Prescripto);
        Assert.False(r.Meses[2].Prescripto);
        Assert.Equal(200_000m, r.Prescripto);
        Assert.Same(p, r.Prescripcion);
        Assert.Contains(p.AValidar, a => a.Contains("REA-25", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(MesDeCorteDeLaPrescripcion.Completo, 300_000, 0)]
    [InlineData(MesDeCorteDeLaPrescripcion.Proporcional, 160_000, 140_000)]
    public void Calcular_MesDeCorte_CompletoOProporcional(MesDeCorteDeLaPrescripcion corte, int esperado, int prescripto)
    {
        // Caso 2 (Criterio 2)
        var r = Diferencias(Prescripcion(new DateOnly(2030, 3, 15), corte), (2028, 3, 300_000m));

        Assert.Equal(esperado, r.Meses[0].Neto);
        Assert.False(r.Meses[0].Prescripto);
        Assert.Equal(prescripto, r.Prescripto);
    }

    [Fact]
    public void AguinaldoPrescripto_SegunSuDiaDeDevengamiento()
    {
        // Caso 3 (Criterio 3)
        var p = Prescripcion(new DateOnly(2030, 8, 15));
        var meses = Enumerable.Range(1, 12).Select(m => new MesDelAguinaldo(2028, m, 1_000_000m, 1_200_000m)).ToList();

        var a = AguinaldoDelRetroactivo.Calcular(new DatosDelAguinaldo(meses, new DateOnly(2027, 1, 1), BaseDelAguinaldo.HaberDelMesDePago,
            ProporcionalDelAguinaldo.MesesDe30Dias, null) { Prescripcion = p });

        Assert.True(a.Semestres[0].Prescripto);
        Assert.Equal(0m, a.Semestres[0].Neto);
        Assert.False(a.Semestres[1].Prescripto);
        Assert.Equal(100_000m, a.Semestres[1].Neto);
    }

    [Fact]
    public void Calcular_MesQueEmpiezaElDiaDelLimite_VaEntero()
    {
        // Caso 4 (Criterio 1)
        var r = Diferencias(Prescripcion(new DateOnly(2028, 2, 1), MesDeCorteDeLaPrescripcion.Proporcional), (2026, 1, 100_000m), (2026, 2, 100_000m));

        Assert.Equal([0m, 100_000m], r.Meses.Select(m => m.Neto));
        Assert.Null(r.Meses[1].DiasDelProporcional);
    }

    [Fact]
    public void Calcular_ReclamoDel29DeFebrero_LimiteEl28()
    {
        // Caso 5
        Assert.Equal(new DateOnly(2026, 2, 28), Prescripcion(new DateOnly(2028, 2, 29)).Limite);
    }

    [Fact]
    public void Calcular_LimiteAnteriorAlCuadro_NoCambiaNada()
    {
        // Caso 6 (Criterio 4)
        var r = Diferencias(Prescripcion(new DateOnly(2026, 10, 10)), (2026, 1, 100_000m));

        Assert.Equal(100_000m, r.Capital);
        Assert.DoesNotContain(r.Meses, m => m.Prescripto);
    }

    [Fact]
    public void Calcular_ReclamoFueraDeRango_SeRechaza()
    {
        // Caso 6 (Criterio 5)
        Assert.Throws<DatosDePrescripcionInvalidosException>(() => Prescripcion(new DateOnly(1901, 1, 1)));
    }

    [Fact]
    public void Calcular_LimiteElDia31Proporcional_MesDeCorteEnCeroPeroNoPrescripto()
    {
        // Criterio 2, borde: 31 − 31 = 0 días, como el primer mes de R015. El mes no se marca "prescripto" (A VALIDAR, REA-25).
        var r = Diferencias(Prescripcion(new DateOnly(2030, 3, 31), MesDeCorteDeLaPrescripcion.Proporcional), (2028, 3, 300_000m));

        Assert.Equal(0m, r.Meses[0].Neto);
        Assert.Equal(0, r.Meses[0].DiasDelProporcional);
        Assert.False(r.Meses[0].Prescripto);
        Assert.Equal(300_000m, r.Prescripto);
    }

    [Fact]
    public void AguinaldoPrescripto_ConObraSocial_NoMuestraElDescuento()
    {
        // Criterio 3 y 6: el semestre prescripto queda en 0 entero y lo que se perdió va a "prescripto".
        var p = Prescripcion(new DateOnly(2030, 8, 15));
        var meses = Enumerable.Range(1, 6).Select(m => new MesDelAguinaldo(2028, m, 1_000_000m, 1_200_000m)).ToList();

        var a = AguinaldoDelRetroactivo.Calcular(new DatosDelAguinaldo(meses, new DateOnly(2027, 1, 1), BaseDelAguinaldo.HaberDelMesDePago,
            ProporcionalDelAguinaldo.MesesDe30Dias, 0.06m) { Prescripcion = p });

        var junio = Assert.Single(a.Semestres);
        Assert.Equal(0m, junio.ObraSocial);
        Assert.Equal(0m, junio.Neto);
        Assert.Equal(94_000m, a.Prescripto);
        Assert.Contains(a.AValidar, x => x.Contains("REA-25", StringComparison.Ordinal));
    }
}
