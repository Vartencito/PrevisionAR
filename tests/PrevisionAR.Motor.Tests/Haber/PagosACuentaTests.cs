using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Pagos a cuenta del retroactivo (ficha R019), armados con ArmadoDelRetroactivo y con intereses de R016. Datos ficticios.</summary>
public class PagosACuentaTests
{
    private static readonly SerieDeTasaAcumulada Serie = new("Tasa ficticia", new Dictionary<DateOnly, decimal>
    {
        [new DateOnly(2030, 3, 31)] = 10m,
        [new DateOnly(2030, 6, 30)] = 21m,
    });

    private static readonly ResultadoDeDiferencias SinDiferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(
        [new MesAComparar(2030, 3, 1_000_000m, 1_000_000m, 1_000_000m)], CriterioDelHaberMaximo.Aplicar));

    private static ResultadoDeIntereses Intereses(ImputacionDelPago imputacion)
    {
        var pagos = PagosACuenta.Calcular(new DatosDePagosACuenta([new PagoACuenta(2030, 3, 50_000m, "Reajuste administrativo")], imputacion));
        var retroactivo = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(SinDiferencias, null, pagos));
        return InteresesDelRetroactivo.Calcular(new DatosDeIntereses(retroactivo.Lineas, new DateOnly(2030, 6, 30), Serie));
    }

    [Fact]
    public void Armar_ConInteresesDesdeElMes_LineaNegativaConInteresesNegativos()
    {
        // Caso 1 (Criterios 1 y 5)
        var r = Intereses(ImputacionDelPago.ConInteresesDesdeElMesDelPago);

        var pago = Assert.Single(r.Meses, m => m.Concepto == ConceptoDelRetroactivo.PagoACuentaAlMes);
        Assert.Equal(-50_000m, pago.Neto);
        Assert.Equal(-5_000m, pago.Intereses);
        Assert.Equal(-55_000m, r.Total);
    }

    [Fact]
    public void Armar_AlCierre_SeRestaSinIntereses()
    {
        // Caso 2 (Criterio 2)
        var r = Intereses(ImputacionDelPago.AlCierreSinIntereses);

        var pago = Assert.Single(r.Meses, m => m.Concepto == ConceptoDelRetroactivo.PagoACuentaAlCierre);
        Assert.Equal(0m, pago.Intereses);
        Assert.NotNull(pago.Motivo);
        Assert.Equal(-50_000m, r.Total);
    }

    [Fact]
    public void Calcular_VariosPagos_SumaLosImportes()
    {
        // Caso 3 (Criterio 3)
        var r = PagosACuenta.Calcular(new DatosDePagosACuenta(
            [new PagoACuenta(2030, 4, 25_000.50m, "Segundo pago"), new PagoACuenta(2030, 3, 10_000m, "Primer pago")], ImputacionDelPago.AlCierreSinIntereses));

        Assert.Equal(35_000.50m, r.Total);
        Assert.Equal(35_000.50m, r.AlCierre);
        Assert.Equal("Primer pago", r.Pagos[0].Concepto);
        Assert.Equal("R019", r.Regla);
        Assert.Contains(r.AValidar, a => a.Contains("REA-23", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(2030, 3, 0, "Pago")]
    [InlineData(2030, 3, -1, "Pago")]
    [InlineData(2030, 3, 10, " ")]
    [InlineData(0, 3, 10, "Pago")]
    public void Calcular_DatosInvalidos_SeRechaza(int anio, int mes, int importe, string concepto)
    {
        // Caso 4 (Criterio 4)
        Assert.Throws<DatosDePagosACuentaInvalidosException>(() =>
            PagosACuenta.Calcular(new DatosDePagosACuenta([new PagoACuenta(anio, mes, importe, concepto)], ImputacionDelPago.AlCierreSinIntereses)));
    }

    [Fact]
    public void Calcular_SinPagos_NoCambiaNada()
    {
        // Caso 5
        var pagos = PagosACuenta.Calcular(new DatosDePagosACuenta([], ImputacionDelPago.ConInteresesDesdeElMesDelPago));
        var retroactivo = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(SinDiferencias, null, pagos));

        Assert.Equal(0m, pagos.Total);
        Assert.Single(retroactivo.Lineas);
        Assert.Equal(["R015"], retroactivo.ReglasAplicadas);
    }
}
