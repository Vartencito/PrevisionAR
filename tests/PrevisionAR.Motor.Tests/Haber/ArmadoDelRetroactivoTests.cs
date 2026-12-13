using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Armado del retroactivo (ADR 0026): junta R015, R017 y R019 en orden, sin recalcular. Datos ficticios.</summary>
public class ArmadoDelRetroactivoTests
{
    private static readonly List<MesAComparar> Meses =
        [.. Enumerable.Range(1, 7).Select(m => new MesAComparar(2030, m, 1_000_000m, 1_200_000m, 1_200_000m))];

    [Fact]
    public void Armar_SoloDiferencias_LasLineasSonLosNetosDeR015()
    {
        var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(Meses, CriterioDelHaberMaximo.Aplicar));

        var r = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(diferencias, null, null));

        Assert.Equal(diferencias.Meses.Select(m => (m.Anio, m.Mes, m.Neto)), r.Lineas.Select(l => (l.Anio, l.Mes, l.Neto)));
        Assert.All(r.Lineas, l => Assert.Equal(ConceptoDelRetroactivo.HaberDelMes, l.Concepto));
        Assert.Equal(diferencias.Capital, r.Capital);
    }

    [Fact]
    public void Armar_ConAguinaldoYPagos_OrdenDeMesYCapitalTotal()
    {
        var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(Meses, CriterioDelHaberMaximo.Aplicar));
        var aguinaldo = AguinaldoDelRetroactivo.Calcular(new DatosDelAguinaldo(
            [.. Meses.Select(m => new MesDelAguinaldo(m.Anio, m.Mes, m.Percibido, m.ReclamadoConTope))], new DateOnly(2029, 12, 1),
            BaseDelAguinaldo.HaberDelMesDePago, ProporcionalDelAguinaldo.MesesDe30Dias, null));
        var pagos = PagosACuenta.Calcular(new DatosDePagosACuenta(
            [new PagoACuenta(2030, 6, 30_000m, "A"), new PagoACuenta(2030, 6, 20_000m, "B")], ImputacionDelPago.ConInteresesDesdeElMesDelPago));

        var r = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(diferencias, aguinaldo, pagos));

        var junio = r.Lineas.Where(l => l.Mes == 6).ToList();
        Assert.Equal([ConceptoDelRetroactivo.HaberDelMes, ConceptoDelRetroactivo.Aguinaldo, ConceptoDelRetroactivo.PagoACuentaAlMes], junio.Select(l => l.Concepto));
        Assert.Equal(-50_000m, junio[2].Neto);
        Assert.Equal((7 * 200_000m) + 100_000m - 50_000m, r.Capital);
        Assert.Equal(["R015", "R017", "R019"], r.ReglasAplicadas);
    }

    [Fact]
    public void Armar_ConPrescripcion_IndicaR018EnLasReglas()
    {
        var prescripcion = PrescripcionDelRetroactivo.Calcular(new DatosDePrescripcion(new DateOnly(2032, 3, 15), MesDeCorteDeLaPrescripcion.Completo));
        var diferencias = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(Meses, CriterioDelHaberMaximo.Aplicar) { Prescripcion = prescripcion });

        var r = ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(diferencias, null, null));

        Assert.Equal(["R015", "R018"], r.ReglasAplicadas);
        Assert.Equal(400_000m, diferencias.Prescripto);
    }
}
