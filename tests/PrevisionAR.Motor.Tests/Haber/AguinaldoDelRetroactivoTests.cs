using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Aguinaldo del retroactivo (ficha R017). Datos ficticios de 2030 y CD-001 (anonimizado).</summary>
public class AguinaldoDelRetroactivoTests
{
    private static readonly DateOnly SolicitudAnterior = new(2029, 12, 1);

    private static List<MesDelAguinaldo> Meses(int desde, int hasta, decimal percibido, decimal reclamado) =>
        [.. Enumerable.Range(desde, hasta - desde + 1).Select(m => new MesDelAguinaldo(2030, m, percibido, reclamado))];

    private static ResultadoDelAguinaldo Calcular(
        IReadOnlyList<MesDelAguinaldo> meses, DateOnly solicitud, BaseDelAguinaldo baseDelAguinaldo = BaseDelAguinaldo.HaberDelMesDePago,
        ProporcionalDelAguinaldo proporcional = ProporcionalDelAguinaldo.MesesDe30Dias, decimal? obraSocial = null) =>
        AguinaldoDelRetroactivo.Calcular(new DatosDelAguinaldo(meses, solicitud, baseDelAguinaldo, proporcional, obraSocial));

    [Fact]
    public void Calcular_SemestreCompleto_MitadDeCadaHaberYSuDiferencia()
    {
        // Caso 1 (Criterios 1 y 7)
        var r = Calcular(Meses(1, 6, 1_000_000m, 1_200_000m), SolicitudAnterior);

        var s = Assert.Single(r.Semestres);
        Assert.Equal("06/2030", s.MesYAnio);
        Assert.Equal(500_000m, s.Percibido);
        Assert.Equal(600_000m, s.Reclamado);
        Assert.Equal(100_000m, s.Diferencia);
        Assert.Equal(100_000m, r.Total);
        Assert.Equal("completo", s.Fraccion);
        Assert.Equal("R017", r.Regla);
        Assert.Contains(r.AValidar, a => a.Contains("REA-19", StringComparison.Ordinal));
        Assert.Contains(r.AValidar, a => a.Contains("REA-20", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_SinJunioNiDiciembre_NoHayAguinaldo()
    {
        // Caso 2 (Criterio 1)
        var r = Calcular(Meses(1, 5, 1_000_000m, 1_200_000m), SolicitudAnterior);

        Assert.Empty(r.Semestres);
        Assert.Equal(0m, r.Total);
    }

    [Theory]
    [InlineData(BaseDelAguinaldo.HaberDelMesDePago, 600_000, 100_000)]
    [InlineData(BaseDelAguinaldo.MayorHaberDelSemestre, 650_000, 150_000)]
    public void Calcular_SegunLaBase_UsaElMesDePagoOElMayor(BaseDelAguinaldo baseDelAguinaldo, int reclamado, int diferencia)
    {
        // Caso 3 (Criterio 2)
        var meses = Meses(1, 6, 1_000_000m, 1_200_000m);
        meses[2] = meses[2] with { Reclamado = 1_300_000m };

        var s = Assert.Single(Calcular(meses, SolicitudAnterior, baseDelAguinaldo).Semestres);

        Assert.Equal(reclamado, s.Reclamado);
        Assert.Equal(diferencia, s.Diferencia);
    }

    [Theory]
    [InlineData(ProporcionalDelAguinaldo.MesesDe30Dias, "176/180", "488888.88", "586666.66", "97777.78")]
    [InlineData(ProporcionalDelAguinaldo.DiasCorridos, "177/181", "488950.27", "586740.33", "97790.06")]
    public void Calcular_SemestreDelAlta_Proporcional(ProporcionalDelAguinaldo metodo, string fraccion, string percibido, string reclamado, string diferencia)
    {
        // Caso 4 (Criterio 3)
        var s = Assert.Single(Calcular(Meses(1, 6, 1_000_000m, 1_200_000m), new DateOnly(2030, 1, 5), proporcional: metodo).Semestres);

        Assert.Equal(fraccion, s.Fraccion);
        Assert.Equal(decimal.Parse(percibido, System.Globalization.CultureInfo.InvariantCulture), s.Percibido);
        Assert.Equal(decimal.Parse(reclamado, System.Globalization.CultureInfo.InvariantCulture), s.Reclamado);
        Assert.Equal(decimal.Parse(diferencia, System.Globalization.CultureInfo.InvariantCulture), s.Diferencia);
    }

    [Fact]
    public void Calcular_ConObraSocial_SoloDeLasDiferenciasPositivas()
    {
        // Caso 5 (Criterio 4)
        var meses = Meses(1, 12, 1_000_000m, 1_200_000m);
        meses[11] = meses[11] with { Reclamado = 900_000m };

        var r = Calcular(meses, SolicitudAnterior, obraSocial: 0.06m);

        Assert.Equal(6_000m, r.Semestres[0].ObraSocial);
        Assert.Equal(94_000m, r.Semestres[0].Neto);
        Assert.Equal(-50_000m, r.Semestres[1].Diferencia);
        Assert.Equal(0m, r.Semestres[1].ObraSocial);
        Assert.Equal(-50_000m, r.Semestres[1].Neto);
        Assert.Contains(r.AValidar, a => a.Contains("REA-22", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_ConDecimales_TruncaACentavos()
    {
        // Caso 6 (Criterio 5)
        var s = Assert.Single(Calcular(Meses(1, 6, 1_000_000.01m, 1_000_000.01m), new DateOnly(2030, 1, 5)).Semestres);

        Assert.Equal(488_888.89m, s.Percibido);
    }

    [Fact]
    public void Calcular_Cd001_JunioSinDiferencia_NoCambiaElCapital()
    {
        // Caso 7: en 06/2026 el reclamado elegido es el con tope, igual al percibido (R015, caso 11).
        var meses = Enumerable.Range(1, 10).Select(m => new MesDelAguinaldo(2026, m, 3_290_635.18m, m == 1 ? [dato privado]m : 3_290_635.18m)).ToList();

        var s = Assert.Single(Calcular(meses, new DateOnly(2026, 1, 5)).Semestres);

        Assert.Equal("06/2026", s.MesYAnio);
        Assert.Equal("176/180", s.Fraccion);
        Assert.Equal(0m, s.Diferencia);
        Assert.Equal(0m, s.Neto);
    }

    [Theory]
    [MemberData(nameof(DatosInvalidos))]
    public void Calcular_DatosInvalidos_SeRechaza(IReadOnlyList<MesDelAguinaldo> meses, decimal? obraSocial)
    {
        // Caso 8 (Criterio 6)
        Assert.Throws<DatosDelAguinaldoInvalidosException>(() => Calcular(meses, SolicitudAnterior, obraSocial: obraSocial));
    }

    public static TheoryData<IReadOnlyList<MesDelAguinaldo>, decimal?> DatosInvalidos() => new()
    {
        { Array.Empty<MesDelAguinaldo>(), null },
        { new[] { new MesDelAguinaldo(2030, 2, 1m, 1m), new MesDelAguinaldo(2030, 1, 1m, 1m) }, null },
        { new[] { new MesDelAguinaldo(2030, 1, 1m, 1m), new MesDelAguinaldo(2030, 1, 1m, 1m) }, null },
        { new[] { new MesDelAguinaldo(2030, 1, -1m, 1m) }, null },
        { new[] { new MesDelAguinaldo(2030, 1, 1m, 1m) }, 1.5m },
    };

    [Theory]
    [InlineData(ProporcionalDelAguinaldo.MesesDe30Dias, "106/180")]
    [InlineData(ProporcionalDelAguinaldo.DiasCorridos, "108/184")]
    public void Calcular_AltaEnElSegundoSemestre_Proporcional(ProporcionalDelAguinaldo metodo, string fraccion)
    {
        // Criterio 3, borde: solicitud 15/09 → 16 + 3 × 30 = 106/180, o del 15/09 al 31/12 = 108 de 184 días.
        var s = Assert.Single(Calcular(Meses(9, 12, 1_000_000m, 1_200_000m), new DateOnly(2030, 9, 15), proporcional: metodo).Semestres);

        Assert.Equal(fraccion, s.Fraccion);
    }

    [Fact]
    public void Calcular_AltaElPrimerDiaDelSemestre_Completo()
    {
        // Criterio 3, borde: el 01/07 tiene derecho a todo el semestre.
        var s = Assert.Single(Calcular(Meses(7, 12, 1_000_000m, 1_200_000m), new DateOnly(2030, 7, 1)).Semestres);

        Assert.Equal("completo", s.Fraccion);
        Assert.Equal(100_000m, s.Diferencia);
    }

    [Fact]
    public void Calcular_DosAnios_UnAguinaldoPorJunioYDiciembre()
    {
        var meses = Enumerable.Range(0, 24).Select(i => new MesDelAguinaldo(2030 + (i / 12), (i % 12) + 1, 1_000_000m, 1_200_000m)).ToList();

        var r = Calcular(meses, SolicitudAnterior);

        Assert.Equal(["06/2030", "12/2030", "06/2031", "12/2031"], r.Semestres.Select(s => s.MesYAnio));
        Assert.Equal(400_000m, r.Total);
    }
}
