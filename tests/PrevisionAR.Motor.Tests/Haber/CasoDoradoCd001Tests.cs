using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Caso dorado CD-001 (docs/conocimiento/casos-dorados.md), ampliado el 2026-12-06 con las 120 remuneraciones del PRPA
/// (anonimizado, aprobado por el responsable): fichas R009 y R007. Compara contra lo que calculó ANSES; si algo no coincide,
/// no se ajusta el código: se abre una pregunta.
/// </summary>
public class CasoDoradoCd001Tests
{
    /// <summary>"Haber Rel. Dep." del detalle del beneficio.</summary>
    private const decimal HaberRelDepAnses = 3_712_996.77m;

    /// <summary>"Sumatoria de Remuneraciones - Relación Dep." del detalle (impresa 445559612,6400).</summary>
    private const decimal SumatoriaAnses = 445_559_612.64m;

    /// <summary>Tope con el que cierra la cuenta de ANSES (pregunta R009-6: la base máxima publicada es $ 3.823.372,95).</summary>
    private const decimal TopeQueCierra = 3_823_372.80m;

    /// <summary>Base imponible máxima publicada para el devengado enero 2026 (Res. ANSES 381/2025).</summary>
    private const decimal BaseMaximaEnero2026 = 3_823_372.95m;

    private static readonly (int Anio, int Mes, decimal Original, decimal Actualizado)[] Prpa = PrevisionAR.Tests.Compartido.PrpaCd001.Meses;

    private static DatosDelPromedio Datos(decimal? tope) =>
        new(Prpa.Select(p => RemuneracionMensual.DelPrpa(p.Anio, p.Mes, p.Original, p.Actualizado)).ToList())
        {
            Tope = tope,
            PromedioAnses = HaberRelDepAnses,
            SumatoriaAnses = SumatoriaAnses,
        };

    [Fact]
    public void Promedio_ConElTopeQueCierra_CoincideAlCentavoConAnses()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Datos(TopeQueCierra));

        Assert.Empty(resultado.Problemas);
        Assert.True(resultado.CoincideConAnses);
        Assert.Equal(0m, resultado.DiferenciaDeSuma);
        Assert.Equal(74, resultado.Detalle.Count(m => m.TopeAplicado));
    }

    [Fact]
    public void Promedio_SinTope_NoCoincide_ElTopeSeAplicaMesPorMes()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Datos(tope: null));

        Assert.False(resultado.CoincideConAnses);
        Assert.True(resultado.DiferenciaDeSuma > 31_000_000m);
    }

    // Pregunta R009-6: con la base máxima publicada el programa da 9 centavos más que ANSES. Se documenta, no se ajusta.
    [Fact]
    public void Promedio_ConLaBaseMaximaPublicada_DaNueveCentavosMas()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Datos(BaseMaximaEnero2026));

        Assert.Equal(0.09m, resultado.Diferencia);
    }

    [Fact]
    public void ControlDelDetalle_ConElPromedioDeAnses_PcYPapCoincidenAlCentavo()
    {
        var detalle = new DetalleDelBeneficio(
            new DateOnly(2026, 1, 5),
            HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(15, 4) },
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(31, 5) },
            PromedioDependencia: HaberRelDepAnses,
            PromedioAutonomos: null)
        {
            PcLiquidada = 835_424.27m,
            PapLiquidada = 1_726_543.49m,
        };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(0m, resultado.Pc!.Diferencia);
        Assert.Equal(0m, resultado.Pap!.Diferencia);
    }
}
