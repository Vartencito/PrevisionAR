using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Diferencias de haberes (ficha R015). Casos ficticios; CD-001 (datos fuera del repo) está en CasosDoradosTests.</summary>
public class DiferenciasDeHaberesTests
{
    private static ResultadoDeDiferencias Calcular(CriterioDelHaberMaximo criterio, params MesAComparar[] meses) =>
        DiferenciasDeHaberes.Calcular(new DatosDeDiferencias(meses, criterio));

    private static MesAComparar Mes(int mes, decimal percibido, decimal sinTope, decimal? conTope = null, int anio = 2030) =>
        new(anio, mes, percibido, sinTope, conTope ?? sinTope);

    [Fact]
    public void Calcular_UnMesSinTope_LaDiferenciaEsReclamadoMenosPercibido()
    {
        // Caso 1 (Criterios 1 y 8)
        var r = Calcular(CriterioDelHaberMaximo.Aplicar, Mes(3, 1_000_000m, 1_200_000m));

        var mes = Assert.Single(r.Meses);
        Assert.Equal(0m, mes.QuitaDelTope);
        Assert.Equal(1_200_000m, mes.Reclamado);
        Assert.Equal(200_000m, mes.Diferencia);
        Assert.Equal(200_000m, r.Capital);
        Assert.Equal("03/2030", mes.MesYAnio);
        Assert.Equal("R015", r.Regla);
        Assert.Equal(CriterioDelHaberMaximo.Aplicar, r.Criterio);
    }

    [Theory]
    [InlineData(CriterioDelHaberMaximo.Aplicar, 0, true)]
    [InlineData(CriterioDelHaberMaximo.NoAplicar, 800_000, false)]
    public void Calcular_AplicarONoElHaberMaximo_EligeElReclamado(CriterioDelHaberMaximo criterio, int diferencia, bool topeAplicado)
    {
        // Caso 2 (Criterio 2)
        var mes = Assert.Single(Calcular(criterio, Mes(1, 2_000_000m, 2_800_000m, 2_000_000m)).Meses);

        Assert.Equal(800_000m / 2_800_000m * 100m, mes.QuitaDelTope);
        Assert.Equal(diferencia, mes.Diferencia);
        Assert.Equal(topeAplicado, mes.TopeAplicado);
    }

    [Theory]
    [InlineData(2_200_000, true, 0)]
    [InlineData(2_500_000, false, 500_000)]
    public void Calcular_CriterioDel15_AplicaElTopeSoloSiLaQuitaNoSupera(int sinTope, bool topeAplicado, int diferencia)
    {
        // Caso 3 (Criterio 3)
        var mes = Assert.Single(Calcular(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15, Mes(1, 2_000_000m, sinTope, 2_000_000m)).Meses);

        Assert.Equal(topeAplicado, mes.TopeAplicado);
        Assert.Equal(diferencia, mes.Diferencia);
    }

    [Fact]
    public void Calcular_QuitaDel15Exacto_NoSupera_AplicaElTope()
    {
        // Caso 4 (Criterio 3)
        var mes = Assert.Single(Calcular(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15, Mes(1, 1_700_000m, 2_000_000m, 1_700_000m)).Meses);

        Assert.Equal(15m, mes.QuitaDelTope);
        Assert.True(mes.TopeAplicado);
        Assert.Equal(0m, mes.Diferencia);
    }

    [Theory]
    [InlineData(2030, 1, 5, 26, 260_000, 560_000)]
    [InlineData(2030, 1, 1, 30, 300_000, 600_000)]
    [InlineData(2030, 1, 31, 0, 0, 300_000)]
    [InlineData(2029, 12, 5, null, 300_000, 600_000)]
    public void Calcular_ProporcionalDelPrimerMes_SoloSiEsElMesDeLaSolicitud(
        int anio, int mes, int dia, int? dias, int primerMes, int capital)
    {
        // Caso 5 (Criterio 4)
        var datos = new DatosDeDiferencias([Mes(1, 1_000_000m, 1_300_000m), Mes(2, 1_000_000m, 1_300_000m)], CriterioDelHaberMaximo.Aplicar)
        {
            SolicitudParaElProporcional = new DateOnly(anio, mes, dia),
        };

        var r = DiferenciasDeHaberes.Calcular(datos);

        Assert.Equal(dias, r.Meses[0].DiasDelProporcional);
        Assert.Equal(primerMes, r.Meses[0].DiferenciaAPagar);
        Assert.Null(r.Meses[1].DiasDelProporcional);
        Assert.Equal(300_000m, r.Meses[1].DiferenciaAPagar);
        Assert.Equal(capital, r.Capital);
    }

    [Fact]
    public void Calcular_Enero2026ConProporcionalYObraSocial_TruncaCadaPaso()
    {
        // Caso 6 (Criterios 4 y 5): solicitud el 20/01/2026, 11 de 30 días, obra social del 6 %.
        var datos = new DatosDeDiferencias(
            [new MesAComparar(2026, 1, 3_000_000.00m, 3_400_000.00m, 3_000_000.00m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 20),
            PorcentajeDeObraSocial = 0.06m,
        };

        var r = DiferenciasDeHaberes.Calcular(datos);

        var mes = Assert.Single(r.Meses);
        Assert.Equal(400_000.00m, mes.Diferencia);
        Assert.Equal(146_666.66m, mes.DiferenciaAPagar); // 400.000 × 11/30 = 146.666,666…
        Assert.Equal(8_799.99m, mes.ObraSocial);         // 6 % = 8.799,9996
        Assert.Equal(137_866.67m, r.Capital);
    }

    [Fact]
    public void Calcular_MesNegativo_SinObraSocialEntraEnElCapitalYSeAvisa()
    {
        // Caso 7 (Criterios 5 y 6)
        var datos = new DatosDeDiferencias([Mes(1, 1_000_000m, 900_000m), Mes(2, 1_000_000m, 1_100_000m)], CriterioDelHaberMaximo.Aplicar)
        {
            PorcentajeDeObraSocial = 0.06m,
        };

        var r = DiferenciasDeHaberes.Calcular(datos);

        Assert.Equal(-100_000m, r.Meses[0].Neto);
        Assert.Equal(0m, r.Meses[0].ObraSocial);
        Assert.Equal(6_000m, r.Meses[1].ObraSocial);
        Assert.Equal(94_000m, r.Meses[1].Neto);
        Assert.Equal(-6_000m, r.Capital);
        Assert.True(r.HayMesesNegativos);
        Assert.Contains(r.AValidar, a => a.Contains("REA-18", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_ProporcionalYObraSocial_TruncaACentavos()
    {
        // Caso 8 (Criterios 4 y 5)
        var datos = new DatosDeDiferencias([Mes(1, 0m, 100_000.01m)], CriterioDelHaberMaximo.Aplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2030, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };

        var mes = Assert.Single(DiferenciasDeHaberes.Calcular(datos).Meses);

        Assert.Equal(86_666.67m, mes.DiferenciaAPagar);
        Assert.Equal(5_200.00m, mes.ObraSocial);
        Assert.Equal(81_466.67m, mes.Neto);
    }

    public static TheoryData<DatosDeDiferencias, string> DatosImposibles() => new()
    {
        { new([Mes(1, -1m, 0m)], CriterioDelHaberMaximo.Aplicar), "no pueden ser negativos" },
        { new([Mes(1, 0m, 100m, 200m)], CriterioDelHaberMaximo.Aplicar), "con tope es mayor" },
        { new([Mes(1, 0m, 0m)], CriterioDelHaberMaximo.Aplicar) { PorcentajeDeObraSocial = 1.5m }, "entre 0 y 100 %" },
        { new([Mes(1, 0m, 0m)], CriterioDelHaberMaximo.Aplicar) { PorcentajeDeObraSocial = -0.01m }, "entre 0 y 100 %" },
        { new([Mes(2, 0m, 0m), Mes(1, 0m, 0m)], CriterioDelHaberMaximo.Aplicar), "en orden y sin repetirse (01/2030)" },
        { new([Mes(1, 0m, 0m), Mes(1, 0m, 0m)], CriterioDelHaberMaximo.Aplicar), "en orden y sin repetirse" },
        { new([Mes(13, 0m, 0m)], CriterioDelHaberMaximo.Aplicar), "de 1 a 12" },
        { new([Mes(1, 0m, 0m, anio: 0)], CriterioDelHaberMaximo.Aplicar), "El año va de" },
        { new([], CriterioDelHaberMaximo.Aplicar), "No hay meses" },
    };

    [Theory]
    [MemberData(nameof(DatosImposibles))]
    public void Calcular_DatosImposibles_LosRechaza(DatosDeDiferencias datos, string mensaje)
    {
        // Caso 9 (Criterio 7)
        var error = Assert.Throws<DatosDeDiferenciasInvalidosException>(() => DiferenciasDeHaberes.Calcular(datos));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ConCadaCriterioPedido_ListaLosPuntosAValidar()
    {
        // Criterio 9
        var datos = new DatosDeDiferencias([Mes(1, 0m, 0m)], CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15)
        {
            SolicitudParaElProporcional = new DateOnly(2030, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };

        var r = DiferenciasDeHaberes.Calcular(datos);

        foreach (var pregunta in new[] { "P-35", "REA-4", "REA-17", "REA-10" })
        {
            Assert.Contains(r.AValidar, a => a.Contains(pregunta, StringComparison.Ordinal));
        }

        Assert.Equal(0m, r.Meses[0].QuitaDelTope);
    }

    [Fact]
    public void Calcular_BordesDelProporcionalYLaObraSocial()
    {
        // Caso 10 (Criterios 4 y 5)
        var negativo = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias([Mes(1, 1_300_000m, 1_000_000m)], CriterioDelHaberMaximo.Aplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2030, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        }).Meses[0];
        var sinObraSocial = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias([Mes(1, 0m, 100_000m)], CriterioDelHaberMaximo.Aplicar)
        {
            PorcentajeDeObraSocial = 0m,
        }).Meses[0];
        var febrero = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias([Mes(2, 1_000_000m, 1_300_000m, anio: 2028)], CriterioDelHaberMaximo.Aplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2028, 2, 29),
        }).Meses[0];

        Assert.Equal(-260_000m, negativo.DiferenciaAPagar);
        Assert.Equal(0m, negativo.ObraSocial);
        Assert.Equal(0m, sinObraSocial.ObraSocial);
        Assert.Equal(100_000m, sinObraSocial.Neto);
        Assert.Equal(2, febrero.DiasDelProporcional);
        Assert.Equal(20_000m, febrero.DiferenciaAPagar);
    }

    [Fact]
    public void Calcular_ObraSocialDel100_SeAcepta()
    {
        // Criterio 7: el borde 100 % está dentro del rango.
        var mes = DiferenciasDeHaberes.Calcular(new DatosDeDiferencias([Mes(1, 0m, 100m)], CriterioDelHaberMaximo.Aplicar)
        {
            PorcentajeDeObraSocial = 1m,
        }).Meses[0];

        Assert.Equal(0m, mes.Neto);
    }

    [Fact]
    public void Calcular_NoAplicar_AvisaDeLaZonaAustralSinLimite()
    {
        // Criterio 9
        var r = Calcular(CriterioDelHaberMaximo.NoAplicar, Mes(1, 0m, 0m));

        Assert.Contains(r.AValidar, a => a.Contains("REA-4", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(5, 26)]
    [InlineData(31, 0)]
    public void DiasDelProporcional_SegunElDia_31MenosElDiaEntre0Y30(int dia, int dias)
    {
        // Criterio 4: la misma cuenta que usa la nota de la pantalla.
        Assert.Equal(dias, DiferenciasDeHaberes.DiasDelProporcional(new DateOnly(2030, 1, dia)));
    }

    [Fact]
    public void Calcular_QuinceDesdeElSegundoMes_PrimerMesSinTopeYDespuesElQuince()
    {
        // Caso 11 (Criterio 8)
        var datos = new DatosDeDiferencias(
            [new MesAComparar(2030, 1, 2_000_000m, 2_200_000m, 2_000_000m), new MesAComparar(2030, 2, 2_000_000m, 2_200_000m, 2_000_000m),
             new MesAComparar(2030, 3, 2_000_000m, 2_500_000m, 2_000_000m)],
            CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes);

        var r = DiferenciasDeHaberes.Calcular(datos);

        Assert.Equal([false, true, false], r.Meses.Select(m => m.TopeAplicado));
        Assert.Equal([200_000m, 0m, 500_000m], r.Meses.Select(m => m.Diferencia));
        Assert.Equal(700_000m, r.Capital);
        Assert.Contains(r.AValidar, a => a.Contains("REA-17", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_ConPrescripcionYProporcional_UsaElMenorDeLosDias()
    {
        // Caso 12 (Criterio 10)
        var prescripcion = PrescripcionDelRetroactivo.Calcular(new DatosDePrescripcion(new DateOnly(2032, 1, 15), MesDeCorteDeLaPrescripcion.Proporcional));
        var datos = new DatosDeDiferencias(
            [new MesAComparar(2030, 1, 1_000_000m, 1_300_000m, 1_300_000m), new MesAComparar(2030, 2, 1_000_000m, 1_300_000m, 1_300_000m)],
            CriterioDelHaberMaximo.Aplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2030, 1, 5),
            Prescripcion = prescripcion,
        };

        var r = DiferenciasDeHaberes.Calcular(datos);

        Assert.Equal(16, r.Meses[0].DiasDelProporcional);
        Assert.Equal([160_000m, 300_000m], r.Meses.Select(m => m.Neto));
        Assert.False(r.Meses[0].Prescripto);
    }

    [Fact]
    public void Calcular_QuinceDesdeElSegundoMesConUnSoloMes_VaSinTope()
    {
        // Caso 11 (Criterio 8)
        var datos = new DatosDeDiferencias([new MesAComparar(2030, 1, 2_000_000m, 2_200_000m, 2_000_000m)],
            CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes);

        Assert.Equal(200_000m, DiferenciasDeHaberes.Calcular(datos).Capital);
    }
}
