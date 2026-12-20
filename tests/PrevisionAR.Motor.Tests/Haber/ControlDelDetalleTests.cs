using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Tests de la ficha R007 (docs/normativa/R007-control-detalle-del-beneficio.md).
/// Los casos se numeran igual que en la ficha. Todos son ficticios: los 1 a 4 copian la estructura de detalles reales
/// de ANSES (casos dorados CD-002 y CD-004), que se comparan en CasosDoradosTests con sus datos fuera del repositorio.
/// </summary>
public class ControlDelDetalleTests
{
    private static readonly DateOnly Solicitud2025 = new(2025, 8, 15);
    private static readonly DateOnly Solicitud2009 = new(2009, 12, 1);

    private static TiempoDelDetalle Dependencia(int anios, int meses) =>
        TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(anios, meses) };

    // Caso 1 — Criterios 5 y 7.
    [Fact]
    public void Controlar_PcSoloAutonomos_CoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio with { Autonomos = new AniosYMeses(1, 2) },
            DesdeJulio1994: TiempoDelDetalle.Vacio,
            PromedioDependencia: null,
            PromedioAutonomos: 140_000.00m);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(1, resultado.Pc!.AniosComputables);
        Assert.Equal(2_100.00m, resultado.Pc.Calculada); // 1,5 % × 1 × 140.000
    }

    [Theory]
    [InlineData("100.00", "90.00", "$ 10,00 a favor del beneficiario")]
    [InlineData("90.00", "100.00", "$ 10,00 en contra del beneficiario")]
    [InlineData("90.00", "90.00", "sin diferencia")]
    public void DiferenciaEnTexto_SegunElSigno_DiceElSentidoSinSigno(string calculada, string liquidada, string esperado)
    {
        var prestacion = new PrestacionRecalculada(
            "PAP", Meses: 12, AniosDelTramo: 1, AniosComputables: 1, Promedio: 1m, SinTope: 0m, Tope: null,
            Calculada: decimal.Parse(calculada, System.Globalization.CultureInfo.InvariantCulture),
            Liquidada: decimal.Parse(liquidada, System.Globalization.CultureInfo.InvariantCulture),
            TopeAplicado: false);

        Assert.Equal(esperado, prestacion.DiferenciaEnTexto);
    }

    [Fact]
    public void DiferenciaEnTexto_SinLiquidada_EsNula()
    {
        var prestacion = new PrestacionRecalculada("PC", 12, 1, 1, 1m, 0m, null, 1m, Liquidada: null, TopeAplicado: false);

        Assert.Null(prestacion.DiferenciaEnTexto);
    }

    [Fact]
    public void Controlar_UnSoloAnio_LoExplicaEnSingular()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio with { Autonomos = new AniosYMeses(1, 2) },
            DesdeJulio1994: TiempoDelDetalle.Vacio,
            PromedioDependencia: null,
            PromedioAutonomos: 140_000.00m);

        var explicacion = string.Join(" ", ControlDelDetalle.Controlar(detalle with { HaberMinimo = 300_000m }).Explicacion);

        Assert.Contains("14 meses = 1 año computable;", explicacion, StringComparison.Ordinal);
        Assert.Contains("× 1 año =", explicacion, StringComparison.Ordinal);
        Assert.DoesNotContain("1 años", explicacion, StringComparison.Ordinal);
    }

    // Caso 2 — Criterios 2 y 5.
    [Fact]
    public void Controlar_PapSoloDependencia_CoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Dependencia(27, 0),
            PromedioDependencia: 2_800_000.00m,
            PromedioAutonomos: null);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(27, resultado.Pap!.AniosComputables);
        Assert.Equal(1_134_000.00m, resultado.Pap.Calculada); // 1,5 % × 27 × 2.800.000
    }

    // Caso 3 — Criterios 1 y 7.
    [Fact]
    public void Controlar_PcConFraccionMayorDeSeisMeses_SumaUnAnioYCoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2009,
            HastaJunio1994: Dependencia(15, 10),
            DesdeJulio1994: TiempoDelDetalle.Vacio,
            PromedioDependencia: 700.00m,
            PromedioAutonomos: null);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(16, resultado.Pc!.AniosComputables);
        Assert.Equal(168.00m, resultado.Pc.Calculada); // 1,5 % × 16 × 700
    }

    // Caso 4 — Criterios 6 y 7.
    [Fact]
    public void Controlar_PapConSimultaneos_PonderaLosPromediosYCoincideConAnses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2009,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(8, 3), Simultaneos = new AniosYMeses(0, 2) },
            PromedioDependencia: 700.00m,
            PromedioAutonomos: 300.00m);

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(101, resultado.Pap!.Meses);
        Assert.Equal(8, resultado.Pap.AniosComputables);
        Assert.Equal(705.9406m, Math.Round(resultado.Pap.Promedio, 4)); // (101 × 700 + 2 × 300) ÷ 101
        Assert.Equal(84.71m, resultado.Pap.Calculada);                  // 1,5 % × 8 × 705,9405… = 84,7128, truncado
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
        var detalle = new DetalleDelBeneficio(Solicitud2009, Dependencia(15, 10), TiempoDelDetalle.Vacio, 700.00m, null)
        {
            PcLiquidada = 160.00m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(168.00m, resultado.Pc!.Calculada);
        Assert.Equal(8.00m, resultado.Pc.Diferencia);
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
        Assert.Contains("deberían ser 11a 1m", error.Message, StringComparison.Ordinal);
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

    // Criterios 8 y 12: con tope, la explicación muestra la cuenta sin tope y la cuenta del tope (no una cuenta falsa).
    [Fact]
    public void Controlar_ConTopeAplicado_ExplicaLaCuentaSinTopeYLaDelTope()
    {
        var detalle = new DetalleDelBeneficio(Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 10_000_000m, null)
        {
            HaberMinimo = 444_158.46m,
            PcLiquidada = 1_900_000m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(3_000_000.00m, resultado.Pc!.SinTope);
        Assert.Contains(resultado.Explicacion, l => l.Contains("1,5 % × 20 × promedio = $ 3.000.000,00", StringComparison.Ordinal));
        Assert.Contains(resultado.Explicacion, l => l.Contains("0,208 × $ 444.158,46 × 20 años = $ 1.847.699,19", StringComparison.Ordinal)
                                                    && l.Contains("supera el tope", StringComparison.Ordinal));
        Assert.Equal(-52_300.81m, resultado.Pc.Diferencia);
        Assert.Contains(resultado.Explicacion, l => l.Contains("Diferencia: $ 52.300,81 en contra del beneficiario.", StringComparison.Ordinal));
        Assert.Equal("$ 52.300,81 en contra del beneficiario", resultado.Pc.DiferenciaEnTexto);
    }

    // Criterio 3: con el tope de 35 años, la explicación lo dice.
    [Fact]
    public void Controlar_ConTopeDe35Anios_LoExplica()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(38, 2), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.True(resultado.Pc!.TopeDeAniosAplicado);
        Assert.Contains(resultado.Explicacion, l => l.Contains("38 años, con el tope de 35", StringComparison.Ordinal));
    }

    // Criterios 1 y 3 (bordes): 35 años exactos y 34 años y 7 meses dan 35, sin tope aplicado.
    [Theory]
    [InlineData(35, 0)]
    [InlineData(34, 7)]
    public void Controlar_PcQueLlegaA35Anios_NoAplicaElTope(int anios, int meses)
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, Dependencia(anios, meses), TiempoDelDetalle.Vacio, 1_000_000m, null));

        Assert.Equal(35, resultado.Pc!.AniosComputables);
        Assert.False(resultado.Pc.TopeDeAniosAplicado);
        Assert.Equal(525_000.00m, resultado.Pc.Calculada);
    }

    // Criterio 6: dependencia, autónomos y simultáneos en el mismo tramo.
    [Fact]
    public void Controlar_PcConTresClases_PonderaCadaUna()
    {
        var tramo = new TiempoDelDetalle(new AniosYMeses(10, 0), new AniosYMeses(5, 0), new AniosYMeses(5, 0));

        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(Solicitud2025, tramo, TiempoDelDetalle.Vacio, 1_000_000m, 600_000m));

        // (120 × 1.000.000 + 60 × 600.000 + 60 × 1.600.000) ÷ 240 = 1.050.000; 1,5 % × 20 × 1.050.000 = 315.000.
        Assert.Equal(1_050_000m, resultado.Pc!.Promedio);
        Assert.Equal(315_000.00m, resultado.Pc.Calculada);
    }

    // Criterio 8 (borde): el tope rige desde el 01/03/2009 inclusive.
    [Fact]
    public void Controlar_SolicitudEl1DeMarzo2009_ControlaElTope()
    {
        var detalle = new DetalleDelBeneficio(new DateOnly(2009, 3, 1), Dependencia(20, 0), TiempoDelDetalle.Vacio, 10_000_000m, null)
        {
            HaberMinimo = 444_158.46m,
        };

        Assert.True(ControlDelDetalle.Controlar(detalle).Pc!.TopeAplicado);
    }

    // Criterio 10 (borde): el 30/06/2007 todavía queda fuera, aunque los datos tengan errores.
    [Fact]
    public void Controlar_SolicitudEl30DeJunio2007ConDatosInvalidos_QuedaFueraDeAlcance()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            new DateOnly(2007, 6, 30), Dependencia(10, 13), TiempoDelDetalle.Vacio, null, null));

        Assert.True(resultado.FueraDeAlcance);
    }

    // Criterio 11: importes en cero o negativos que un detalle de ANSES no puede tener.
    [Fact]
    public void Controlar_PromedioNegativoOLiquidadoNegativo_LanzaError()
    {
        var promedioNegativo = new DetalleDelBeneficio(Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, -1m, null);
        var liquidadoNegativo = new DetalleDelBeneficio(Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 1m, null) { PcLiquidada = -5m };
        var minimoCero = new DetalleDelBeneficio(Solicitud2025, Dependencia(20, 0), TiempoDelDetalle.Vacio, 1m, null) { HaberMinimo = 0m };

        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(promedioNegativo));
        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(liquidadoNegativo));
        Assert.Throws<DetalleDelBeneficioInvalidoException>(() => ControlDelDetalle.Controlar(minimoCero));
    }

    // Un tramo sin meses da una prestación de cero, sin pedir promedios.
    [Fact]
    public void Controlar_TramoVacio_PrestacionCero()
    {
        var resultado = ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            Solicitud2025, TiempoDelDetalle.Vacio, Dependencia(27, 0), 2_800_000.00m, null));

        Assert.Equal(0, resultado.Pc!.Meses);
        Assert.Equal(0m, resultado.Pc.Calculada);
    }

    private static TiempoDelDetalle Autonomos(int anios, int meses) => TiempoDelDetalle.Vacio with { Autonomos = new AniosYMeses(anios, meses) };

    // Caso 13 — Criterio 13.
    [Fact]
    public void Controlar_ConSumatoriaDeAutonomosQueCorresponde_UsaElCocienteRedondeado()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(28, 0),
            PromedioDependencia: null,
            PromedioAutonomos: 4_000_000.02m)
        { SumatoriaAutonomos = 1_344_000_008.40m };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(4_000_000.03m, resultado.Pap!.Promedio);
        Assert.Equal(1_680_000.01m, resultado.Pap.Calculada);
        Assert.Contains(resultado.Explicacion, l => l.Contains("1.344.000.008,40") && l.Contains("336 meses de autónomo")
            && l.Contains("imprime $ 4.000.000,02", StringComparison.Ordinal));
    }

    // Criterio 13 (explicación cuando el cociente es el impreso).
    [Fact]
    public void Controlar_SumatoriaDeAutonomosQueDaElPromedioImpreso_DiceQueEsIgual()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(2, 6),
            PromedioDependencia: null,
            PromedioAutonomos: 400_000.01m)
        { SumatoriaAutonomos = 12_000_000.30m }; // ÷ 30 = 400.000,01

        var resultado = ControlDelDetalle.Controlar(detalle);

        var linea = Assert.Single(resultado.Explicacion, l => l.Contains("12.000.000,30", StringComparison.Ordinal));
        Assert.Contains("igual al que imprime el detalle", linea, StringComparison.Ordinal);
    }

    // Caso 14 — Criterio 13.
    [Fact]
    public void Controlar_ConSumatoriaDeAutonomosQueNoCorresponde_UsaElPromedioImpresoYAvisa()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(28, 0),
            PromedioDependencia: null,
            PromedioAutonomos: 4_000_000.02m)
        { SumatoriaAutonomos = 1_400_000_000m };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(1_680_000.00m, resultado.Pap!.Calculada);
        Assert.Contains(resultado.Explicacion, l => l.Contains("no corresponde"));
    }

    // Caso 15 — Criterio 13: el promedio de dependencia es siempre el impreso, aunque haya sumatoria.
    [Fact]
    public void Controlar_ConSumatoriaDeDependencia_UsaElPromedioImpreso()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Dependencia(28, 0),
            PromedioDependencia: 4_000_000.02m,
            PromedioAutonomos: null)
        { SumatoriaDependencia = 480_000_003.48m };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(4_000_000.02m, resultado.Pap!.Promedio);
        Assert.Equal(1_680_000.00m, resultado.Pap.Calculada);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Promedio de dependencia: el que imprime el detalle, $ 4.000.000,02", StringComparison.Ordinal));
    }

    // Caso 16 — Criterio 13: el impreso es un centavo menos que el cociente (sumatoria impresa redondeada hacia arriba).
    [Fact]
    public void Controlar_MixtoConAutonomosUnCentavoMenos_UsaElCociente()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(10, 0), Autonomos = new AniosYMeses(2, 6) },
            PromedioDependencia: 4_000_000.02m,
            PromedioAutonomos: 300_000.01m)
        { SumatoriaDependencia = 480_000_003.48m, SumatoriaAutonomos = 9_000_000.60m };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(((120m * 4_000_000.02m) + (30m * 300_000.02m)) / 150m, resultado.Pap!.Promedio);
        Assert.Equal(3_260_000.02m, Math.Round(resultado.Pap.Promedio, 2));
    }

    // Criterio 13: los meses de autónomo son los de los dos tramos, autónomos más simultáneos.
    [Fact]
    public void Controlar_AutonomosEnLosDosTramos_DivideLaSumatoriaPorTodosLosMeses()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(3, 0), Autonomos = new AniosYMeses(0, 2), Simultaneos = new AniosYMeses(0, 8) },
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(15, 0), Autonomos = new AniosYMeses(1, 6), Simultaneos = new AniosYMeses(9, 0) },
            PromedioDependencia: 1_000m,
            PromedioAutonomos: 99.99m)
        { SumatoriaAutonomos = 13_600.00m }; // 136 meses: 2 + 8 + 18 + 108; ÷ 136 = 100,00, el impreso es un centavo menos

        var (promedio, meses, noCorresponde) = ControlDelDetalle.PromedioDeAutonomos(detalle);

        Assert.Equal(100.00m, promedio);
        Assert.Equal(136, meses);
        Assert.False(noCorresponde);
    }

    // Criterio 13: un promedio mal tipeado no rompe el cálculo; la sumatoria se trata como "no corresponde".
    [Theory]
    [InlineData("0.10")]
    [InlineData("0.01")]
    public void Controlar_PromedioMalTipeadoConSumatoria_NoLanzaYUsaElImpreso(string promedio)
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(28, 0),
            PromedioDependencia: null,
            PromedioAutonomos: decimal.Parse(promedio, System.Globalization.CultureInfo.InvariantCulture))
        { SumatoriaAutonomos = 480_000_003.48m };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Contains(resultado.Explicacion, l => l.Contains("no corresponde"));
    }

    // Criterio 13: el punto medio exacto del centavo se redondea hacia arriba.
    [Fact]
    public void Controlar_SumatoriaConMedioCentavo_RedondeaHaciaArriba()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(10, 0),
            PromedioDependencia: null,
            PromedioAutonomos: 1_000.00m)
        { SumatoriaAutonomos = 120_000.60m }; // ÷ 120 = 1.000,005

        Assert.Equal(1_000.01m, ControlDelDetalle.Controlar(detalle).Pap!.Promedio);
    }

    // Criterio 13: dos centavos menos que el cociente ya no es el truncado ni "un centavo menos": no corresponde.
    [Fact]
    public void Controlar_ImpresoDosCentavosMenos_LaSumatoriaNoCorresponde()
    {
        var detalle = new DetalleDelBeneficio(
            Solicitud2025,
            HastaJunio1994: TiempoDelDetalle.Vacio,
            DesdeJulio1994: Autonomos(11, 4),
            PromedioDependencia: null,
            PromedioAutonomos: 99.98m)
        { SumatoriaAutonomos = 13_600.00m }; // ÷ 136 = 100,00

        var (promedio, meses, noCorresponde) = ControlDelDetalle.PromedioDeAutonomos(detalle);

        Assert.Equal(99.98m, promedio);
        Assert.Null(meses);
        Assert.True(noCorresponde);
    }
}
