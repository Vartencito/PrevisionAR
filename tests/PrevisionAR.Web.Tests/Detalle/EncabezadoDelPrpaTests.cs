using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>
/// Lo que el PRPA trae además de los 120 meses, para completar la pantalla "a la primera" (ADR 0019, ajuste del
/// 12/12/2026). Texto ficticio, con la forma en que el lector de Windows lee un PRPA escaneado (renglones partidos,
/// rótulos perdidos, un importe cortado).
/// </summary>
public class EncabezadoDelPrpaTests
{
    private static readonly string[] Prpa =
    [
        "DETALLE DEL BENEFICIO    01/02/2026",
        "Cierre    Fechas Asociadas",
        "10.03.2025    Adquisicion    Inicial de Pago    Solicitud",
        "Haber Rel. Dep :",
        "Sumatoria de    1000000,00    Haber Autonomos :    250.000,00",
        "Tiempo informado por el Operador:",
        "Relacion Dependencia    20 aa.    7    3 dd.    Antes del 7/94",
        "Aportes    12 aa.    8 mm.    dd.    Despues del 7/94",
        "Tiempo Total    aa.    mm.    dd.    Despues del 7/94",
        "Tiempo Tomado para el Calculo :",
        "Relacion Dependencia    20 aa.    7    Antes del 7/94",
        "12    8    Despues del 7/94",
        "Aportes Autonomos    aa.    mm.    Antes del 7/94",
        "3    2    Despues del 7/94",
        "Aportes Simultaneos    aa.    Antes del 7/94",
        "Aportes Simultaneos    1 aa.    6    Despues del 7/94",
        "Tiempo Total    36 aa.    5 mm.",
        "DETALLE DE LIQUIDACION DESDE    10.03.2025    AL    31.05.2025",
        "940    RETROACTIVO P. B. U.    111,111,11",
        "TOTAL :    999.999,99",
        "DETALLE DE LIQUIDACION DESDE    MENSUAL",
        "CONCEPTO    LIQUIDADO    IMPORTE",
        "932    P.A. P    200.000,00",
        "931    300.",
        "930    100.000,00",
        "329    INST. PROV. SEG. SALUD    30.000,00",
        "021    BONIF. ZONA AUSTRAL    50.000,00",
        "TOTAL :    620.000,00",
        "DETALLE DE REMUNERACIONES",
        "24.241,24.476 y 27.705, desde    10.03.2025    con",
    ];

    [Fact]
    public void Extraer_PrpaFicticio_FechaInicialDePagoDeLaNotificacion()
    {
        Assert.Equal(new DateOnly(2025, 3, 10), EncabezadoDelPrpa.Extraer(Prpa).FechaInicialDePago);
    }

    [Fact]
    public void Extraer_SinNotificacion_TomaElInicioDelRetroactivo()
    {
        var sinNotificacion = Prpa.Where(l => !l.Contains("desde    10.03.2025    con", StringComparison.Ordinal)).ToList();

        Assert.Equal(new DateOnly(2025, 3, 10), EncabezadoDelPrpa.Extraer(sinNotificacion).FechaInicialDePago);
    }

    [Fact]
    public void Extraer_TiempoTomado_SoloElTomadoNoElInformado()
    {
        var e = EncabezadoDelPrpa.Extraer(Prpa);

        Assert.Equal(new TiempoLeido(20, 7, null, null, null, null), e.HastaJunio1994);
        Assert.Equal(new TiempoLeido(12, 8, 3, 2, 1, 6), e.DesdeJulio1994);
    }

    [Fact]
    public void Extraer_HaberAutonomos_ConSuRotulo()
    {
        Assert.Equal(250_000m, EncabezadoDelPrpa.Extraer(Prpa).HaberAutonomos);
    }

    [Fact]
    public void Extraer_LiquidacionConUnImporteCortado_LoCompletaConElTotalYAvisa()
    {
        var liquidacion = EncabezadoDelPrpa.Extraer(Prpa).Liquidacion!;

        // 620.000 = PAP 200.000 + PC + PBU 100.000 − obra social 30.000 + zona austral 50.000 → PC 300.000.
        Assert.Equal(300_000m, liquidacion.Pc);
        Assert.Equal("PC", liquidacion.Completado);
        Assert.False(liquidacion.CierraConElTotal);
        Assert.Equal(100_000m, liquidacion.Pbu);
        Assert.Equal(200_000m, liquidacion.Pap);
        Assert.True(liquidacion.TieneZonaAustral);
        Assert.Equal(620_000m, liquidacion.Total);
    }

    [Fact]
    public void Extraer_LiquidacionCompleta_CierraConElTotalSinCompletar()
    {
        var completo = Prpa.Select(l => l == "931    300." ? "931    P.C.    300.000,00" : l).ToList();

        var liquidacion = EncabezadoDelPrpa.Extraer(completo).Liquidacion!;

        Assert.True(liquidacion.CierraConElTotal);
        Assert.Null(liquidacion.Completado);
    }

    [Fact]
    public void Extraer_LiquidacionQueNoSuma_NoCierraYNoCompleta()
    {
        var mal = Prpa.Select(l => l == "931    300." ? "931    P.C.    300.000,01" : l).ToList();

        var liquidacion = EncabezadoDelPrpa.Extraer(mal).Liquidacion!;

        Assert.False(liquidacion.CierraConElTotal);
        Assert.Null(liquidacion.Completado);
    }

    [Fact]
    public void Extraer_SinZonaAustral_LoDice()
    {
        var sinZona = Prpa.Where(l => !l.StartsWith("021", StringComparison.Ordinal)).ToList();

        Assert.False(EncabezadoDelPrpa.Extraer(sinZona).Liquidacion!.TieneZonaAustral);
    }

    [Fact]
    public void Extraer_TextoQueNoEsPrpa_TodoVacio()
    {
        var e = EncabezadoDelPrpa.Extraer(["Otro documento", "con 12,50 pesos"]);

        Assert.Null(e.FechaInicialDePago);
        Assert.True(e.HastaJunio1994.EstaVacio);
        Assert.True(e.DesdeJulio1994.EstaVacio);
        Assert.Null(e.HaberAutonomos);
        Assert.Null(e.Liquidacion);
    }

    [Fact]
    public void Extraer_ImporteQueParece24463_NoLoTomaPorElDescuento()
    {
        var conImporte = Prpa.Select(l => l == "931    300." ? "931    P.C.    324.463,10" : l).ToList();

        var liquidacion = EncabezadoDelPrpa.Extraer(conImporte).Liquidacion!;

        Assert.Equal(324_463.10m, liquidacion.Pc);
        Assert.Null(liquidacion.DescuentoLey24463);
    }

    [Fact]
    public void Extraer_FaltaUnConceptoDesconocido_NoLoCompleta()
    {
        var desconocido = Prpa.Select(l => l == "329    INST. PROV. SEG. SALUD    30.000,00" ? "777    OTRO CONCEPTO" : l)
            .Select(l => l == "931    300." ? "931    P.C.    300.000,00" : l).ToList();

        var liquidacion = EncabezadoDelPrpa.Extraer(desconocido).Liquidacion!;

        Assert.Null(liquidacion.Completado);
        Assert.False(liquidacion.CierraConElTotal);
    }

    [Fact]
    public void Extraer_TiempoConMarcas_UsaAniosYMesesSegunLaMarca()
    {
        string[] texto =
        [
            "Tiempo Tomado para el Calculo :",
            "Relacion Dependencia    aa.    6 mm.    Antes del 7/94",
            "Tiempo Total    0 aa.    6 mm.",
        ];

        Assert.Equal(new TiempoLeido(0, 6, null, null, null, null), EncabezadoDelPrpa.Extraer(texto).HastaJunio1994);
    }

    [Fact]
    public void Extraer_TramoRepetidoPorUnRotuloPerdido_NoLoPisaYAvisa()
    {
        string[] texto =
        [
            "Tiempo Tomado para el Calculo :",
            "Relacion Dependencia    20 aa.    7    Antes del 7/94",
            "3    2    Antes del 7/94",
            "Tiempo Total    20 aa.    7 mm.",
        ];

        var e = EncabezadoDelPrpa.Extraer(texto);

        Assert.Equal(new TiempoLeido(20, 7, null, null, null, null), e.HastaJunio1994);
        Assert.Single(e.Avisos);
    }

    [Fact]
    public void Extraer_HaberYSumatoriaDeAutonomosSinPuntosDeMiles_LosLee()
    {
        string[] prpa =
        [
            "Haber Rel. Dep:    4000000,02          Haber Autonomos:    300000,01",
            "Sumatoria de Remuneraciones:",
            " - Relacion Dep. :    480000003,4800    Periodo Dde: 02-2016  Hasta: 01-2026",
            " - Autonomos     :      9000000,48      Periodo Dde: 08-1992  Hasta: 01-1997",
            "Aportes Autonomos    :    2 aa.    6 mm.    dd.  Despues del 7/94",
        ];

        var e = EncabezadoDelPrpa.Extraer(prpa);

        Assert.Equal(300_000.01m, e.HaberAutonomos);
        Assert.Equal(9_000_000.48m, e.SumatoriaAutonomos);
    }

    [Fact]
    public void Extraer_SumatoriaDeAutonomosConCuatroDecimales_LaLee()
    {
        string[] prpa = [" - Autonomos     :      9000000,4800      Periodo Dde: 08-1992  Hasta: 01-1997"];

        Assert.Equal(9_000_000.48m, EncabezadoDelPrpa.Extraer(prpa).SumatoriaAutonomos);
    }

    [Fact]
    public void Extraer_LiquidacionSinPuntosDeMiles_LeeLosConceptosYElTotal()
    {
        string[] prpa =
        [
            "-DETALLE DE LIQUIDACION DESDE                   - MENSUAL",
            "CONCEPTO    LIQUIDADO                         IMPORTE",
            " 930   P.B.U.                                  169075,53",
            " 931   P.C.                                    168083,33",
            " 932   P.A.P                                  [dato privado]",
            "       TOTAL:                                 1971481,01",
        ];

        var liquidacion = EncabezadoDelPrpa.Extraer(prpa).Liquidacion!;

        Assert.Equal(169_075.53m, liquidacion.Pbu);
        Assert.Equal(168_083.33m, liquidacion.Pc);
        Assert.Equal([dato privado]m, liquidacion.Pap);
        Assert.Equal(1_971_481.01m, liquidacion.Total);
    }
}
