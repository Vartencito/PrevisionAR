using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Tests de la ficha R007 (docs/normativa/R007-control-detalle-del-beneficio.md).
/// Los casos se numeran igual que en la ficha. Los casos 1 a 4 son de detalles reales de ANSES, anonimizados
/// (casos dorados CD-002 y CD-004); los demás son construidos.
/// </summary>
public class ControlDelDetalleTests
{
    private static readonly DateOnly Solicitud2025 = new(2025, 7, 1);
    private static readonly DateOnly Solicitud2009 = new(2009, 10, 1);

    private static TiempoDelDetalle Dependencia(int anios, int meses) =>
        TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(anios, meses) };

    // Caso 1 — Criterios 5 y 7.
    [Fact]
    public void Controlar_PcSoloAutonomos_CoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio with { Autonomos = new AniosYMeses(1, 1) },
            DesdeJulio1994: TiempoDelDetalle.Vacio,
            PromedioDependencia: null,
            PromedioAutonomos: 135_415.69m);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(1, resultado.Pc!.AniosComputables);
        Assert.Equal(2_031.23m, resultado.Pc.Calculada);
    }

    // Caso 2 — Criterios 2 y 5.
    [Fact]
    public void Controlar_PapSoloDependencia_CoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Dependencia(28, 0),
            PromedioDependencia: 2_733_128.11m,
            PromedioAutonomos: null);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(28, resultado.Pap!.AniosComputables);
        Assert.Equal(1_147_913.80m, resultado.Pap.Calculada);
    }

    // Caso 3 — Criterios 1 y 7.
    [Fact]
    public void Controlar_PcConFraccionMayorDeSeisMeses_SumaUnAnioYCoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2009,
            HastaJunio1994: Dependencia(16, 10),
            DesdeJulio1994: TiempoDelDetalle.Vacio,
            PromedioDependencia: 676.68m,
            PromedioAutonomos: null);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(17, resultado.Pc!.AniosComputables);
        Assert.Equal(172.55m, resultado.Pc.Calculada);
    }

    // Caso 4 — Criterios 6 y 7.
    [Fact]
    public void Controlar_PapConSimultaneos_PonderaLosPromediosYCoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2009,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(9, 3), Simultaneos = new AniosYMeses(0, 2) },
            PromedioDependencia: 676.68m,
            PromedioAutonomos: 324.23m);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(113, resultado.Pap!.Meses);
        Assert.Equal(9, resultado.Pap.AniosComputables);
        Assert.Equal(682.4186m, Math.Round(resultado.Pap.Promedio, 4));
        Assert.Equal(92.12m, resultado.Pap.Calculada);
    }

    // Caso 5 — Criterio 1.
    [Fact]
    public void Controlar_PcDe31AniosY7Meses_Computa32Anios()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(31, 7), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.Equal(32, resultado.Pc!.AniosComputables);
        Assert.Equal(480_000.00m, resultado.Pc.Calculada);
    }

    // Caso 6 — Criterio 2 (6 meses exactos: A VALIDAR, pregunta P-42).
    [Fact]
    public void Controlar_PcConSeisMesesExactos_NoSumaUnAnio()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(20, 6), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.Equal(20, resultado.Pc!.AniosComputables);
        Assert.Equal(300_000.00m, resultado.Pc.Calculada);
    }

    // Caso 7 — Criterio 3.
    [Fact]
    public void Controlar_PcConMasDe35Anios_AplicaElTopeDe35()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(38, 2), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.Equal(35, resultado.Pc!.AniosComputables);
        Assert.Equal(525_000.00m, resultado.Pc.Calculada);
    }

    // Criterio 4 (PAP sin tope de años: A VALIDAR, pregunta P-36).
    [Fact]
    public void Controlar_PapConMasDe35Anios_NoAplicaTopeDeAnios()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, TiempoDelDetalle.Vacio, Dependencia(38, 2), 1_000_000m, null));

        Assert.Equal(38, resultado.Pap!.AniosComputables);
        Assert.Equal(570_000.00m, resultado.Pap.Calculada);
    }

    // Caso 8 — Criterio 6.
    [Fact]
    public void Controlar_PcConServiciosSucesivosDeDosClases_PonderaPorMeses()
    {
        var hasta1994 = new TiempoDelDetalle(new AniosYMeses(20, 0), new AniosYMeses(10, 0), AniosYMeses.Cero);

        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, hasta1994, TiempoDelDetalle.Vacio, 1_000_000m, 600_000m));

        Assert.Equal(30, resultado.Pc!.AniosComputables);
        Assert.Equal(866_666.67m, Math.Round(resultado.Pc.Promedio, 2));
        Assert.Equal(390_000.00m, resultado.Pc.Calculada);
    }

    // Caso 9 — Criterio 9.
    [Fact]
    public void Controlar_ConPcLiquidada_InformaLaDiferencia()
    {
        var detalle = new DetalleDelBeneficio(Solicitud2009, Dependencia(16, 10), TiempoDelDetalle.Vacio, 676.68m, null)
        {
            PcLiquidada = 170.00m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(172.55m, resultado.Pc!.Calculada);
        Assert.Equal(2.55m, resultado.Pc.Diferencia);
    }

    // Criterio 9: si coinciden, la diferencia es cero; sin liquidado, no hay diferencia.
    [Fact]
    public void Controlar_LiquidadoIgualOAusente_DiferenciaCeroONula()
    {
        var detalle = new DetalleDelBeneficio(Solicitud2025, Dependencia(31, 7), Dependencia(10, 0), 1_000_000m, null)
        {
            PcLiquidada = 480_000.00m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(0m, resultado.Pc!.Diferencia);
        Assert.Null(resultado.Pap!.Diferencia);
    }

    // Caso 10 — Criterio 8.
    [Fact]
    public void Controlar_PcSobreElTopeDeHaberesMinimos_AplicaElTopeYLoInforma()
    {
        var detalle = new DetalleDelBeneficio(Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 10_000_000m, null)
        {
            HaberMinimo = 444_158.46m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.True(resultado.Pc!.TopeAplicado);
        Assert.Equal(1_847_699.19m, resultado.Pc.Calculada);
    }

    // Criterio 8: sin haber mínimo no se controla el tope; por debajo del tope, no se aplica.
    [Fact]
    public void Controlar_SinHaberMinimoOPorDebajoDelTope_NoAplicaElTope()
    {
        var sinMinimo = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 10_000_000m, null));
        var bajoTope = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 1_000_000m, null) { HaberMinimo = 444_158.46m });

        Assert.False(sinMinimo.Pc!.TopeAplicado);
        Assert.Equal(3_000_000.00m, sinMinimo.Pc.Calculada);
        Assert.False(bajoTope.Pc!.TopeAplicado);
        Assert.Equal(300_000.00m, bajoTope.Pc.Calculada);
    }

    // Criterio 8 (vigencia): el tope en haberes mínimos rige desde el 01/03/2009 (Res. SSS 6/2009).
    [Fact]
    public void Controlar_SolicitudAnteriorAMarzo2009_NoControlaElTope()
    {
        var detalle = new DetalleDelBeneficio(new DateOnly(2009, 2, 28), Dependencia(20, 0), TiempoDelDetalle.Vacio, 10_000_000m, null)
        {
            HaberMinimo = 444_158.46m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.False(resultado.Pc!.TopeAplicado);
        Assert.Equal(3_000_000.00m, resultado.Pc.Calculada);
    }

    // Caso 11 — Criterio 10.
    [Fact]
    public void Controlar_SolicitudAnteriorAJulio2007_QuedaFueraDeAlcance()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            new DateOnly(2006, 3, 15), Dependencia(20, 0), Dependencia(10, 0), 1_000_000m, null));

        Assert.True(resultado.FueraDeAlcance);
        Assert.Null(resultado.Pc);
        Assert.Null(resultado.Pap);
        Assert.Contains("0,85", resultado.MotivoFueraDeAlcance, StringComparison.Ordinal);
    }

    // Criterio 10 (borde): el 01/07/2007 ya está dentro del alcance (Decreto 313/2007).
    [Fact]
    public void Controlar_SolicitudEl1DeJulio2007_Calcula()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            new DateOnly(2007, 7, 1), Dependencia(20, 0), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.False(resultado.FueraDeAlcance);
        Assert.Equal(300_000.00m, resultado.Pc!.Calculada);
    }

    // Caso 12 — Criterio 11.
    [Fact]
    public void Controlar_TramoCon13Meses_LanzaError()
    {
        var detalle = new DetalleDelBeneficio(Solicitud2025, Dependencia(10, 13), TiempoDelDetalle.Vacio, 1_000_000m, null);

        var error = Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(detalle));
        Assert.Contains("13 meses", error.Message, StringComparison.Ordinal);
    }

    // Criterio 11: meses negativos y meses de una clase sin su promedio.
    [Fact]
    public void Controlar_MesesNegativosOFaltaPromedio_LanzaError()
    {
        var negativos = new DetalleDelBeneficio(Solicitud2025, Dependencia(-1, 0), TiempoDelDetalle.Vacio, 1_000_000m, null);
        var sinPromedioAutonomos = new DetalleDelBeneficio(
            Solicitud2025, TiempoDelDetalle.Vacio with { Autonomos = new AniosYMeses(5, 0) }, TiempoDelDetalle.Vacio, 1_000_000m, null);
        var simultaneosSinAutonomos = new DetalleDelBeneficio(
            Solicitud2025, TiempoDelDetalle.Vacio, TiempoDelDetalle.Vacio with { Simultaneos = new AniosYMeses(1, 0) }, 1_000_000m, null);

        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(negativos));
        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(sinPromedioAutonomos));
        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(simultaneosSinAutonomos));
    }

    // Criterio 12.
    [Fact]
    public void Controlar_CualquierDetalle_IndicaLaReglaYExplicaCadaPasoConSuNorma()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(31, 7), Dependencia(10, 0), 1_000_000m, null) { HaberMinimo = 444_158.46m });

        Assert.Equal("R007", resultado.Regla);
        Assert.Contains(resultado.Explicacion, l => l.Contains("art. 24", StringComparison.Ordinal));
        Assert.Contains(resultado.Explicacion, l => l.Contains("art. 30", StringComparison.Ordinal));
        Assert.Contains(resultado.Explicacion, l => l.Contains("Res. SSS 6/2009", StringComparison.Ordinal));
    }

    // Un tramo sin meses da una prestación de cero, sin pedir promedios.
    [Fact]
    public void Controlar_TramoVacio_PrestacionCero()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, TiempoDelDetalle.Vacio, Dependencia(28, 0), 2_733_128.11m, null));

        Assert.Equal(0, resultado.Pc!.Meses);
        Assert.Equal(0m, resultado.Pc.Calculada);
    }
}
