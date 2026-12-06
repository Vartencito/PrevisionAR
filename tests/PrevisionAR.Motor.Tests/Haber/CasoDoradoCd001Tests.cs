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

    /// <summary>Año, mes, importe original e importe actualizado, tal como figuran en el PRPA.</summary>
    private static readonly (int Anio, int Mes, decimal Original, decimal Actualizado)[] Prpa =
    [
        (2015, 12, 32212.120000m, 3590161.8730m),
        (2016, 1, 33055.990000m, 3684214.3569m),
        (2016, 2, 32855.310000m, 3661847.8165m),
        (2016, 3, 39555.750000m, 3821965.3613m),
        (2016, 4, 39784.670000m, 3844084.1256m),
        (2016, 5, 46561.110000m, 4498838.9704m),
        (2016, 6, 52974.040000m, 5118470.6630m),
        (2016, 7, 48303.100000m, 4667153.9547m),
        (2016, 8, 46833.150000m, 4525124.0859m),
        (2016, 9, 47445.350000m, 4015658.9210m),
        (2016, 10, 49281.940000m, 4171103.4275m),
        (2016, 11, 45914.850000m, 3886121.1269m),
        (2016, 12, 48815.670000m, 4131639.4698m),
        (2017, 1, 45914.850000m, 3886121.1269m),
        (2017, 2, 48381.610000m, 4094901.6881m),
        (2017, 3, 47451.200000m, 3555377.1696m),
        (2017, 4, 53751.250000m, 4027421.1629m),
        (2017, 5, 63678.650000m, 4771251.6944m),
        (2017, 6, 63565.060000m, 4762740.7338m),
        (2017, 7, 56102.360000m, 4203582.8367m),
        (2017, 8, 55689.900000m, 4172678.4367m),
        (2017, 9, 57877.000000m, 3826819.0341m),
        (2017, 10, 59370.320000m, 3925557.1408m),
        (2017, 11, 57455.150000m, 3798926.3719m),
        (2017, 12, 59106.290000m, 3908099.5146m),
        (2018, 1, 60709.770000m, 4014121.3849m),
        (2018, 2, 58533.510000m, 3870227.3822m),
        (2018, 3, 58533.510000m, 3613657.4823m),
        (2018, 4, 67731.060000m, 4181482.5688m),
        (2018, 5, 61550.940000m, 3799943.2270m),
        (2018, 6, 65069.140000m, 3839197.9367m),
        (2018, 7, 64821.460000m, 3824584.3650m),
        (2018, 8, 66018.510000m, 3895212.4982m),
        (2018, 9, 68726.490000m, 3799186.7875m),
        (2018, 10, 72951.390000m, 4032738.4247m),
        (2018, 11, 72194.410000m, 3990892.7199m),
        (2018, 12, 72654.670000m, 3809290.0390m),
        (2019, 1, 74452.170000m, 3903533.1048m),
        (2019, 2, 77924.970000m, 4085612.2809m),
        (2019, 3, 82807.170000m, 4076404.9343m),
        (2019, 4, 80135.970000m, 3944907.9533m),
        (2019, 5, 87962.100000m, 4330170.1830m),
        (2019, 6, 88662.970000m, 4006743.5796m),
        (2019, 7, 101262.810000m, 4576139.4393m),
        (2019, 8, 111203.830000m, 5025381.3050m),
        (2019, 9, 105724.110000m, 4219324.7394m),
        (2019, 10, 81918.550000m, 3269272.8710m),
        (2019, 11, 110000.760000m, 4390000.8051m),
        (2019, 12, 116899.090000m, 4362419.3662m),
        (2020, 1, 112713.870000m, 4206236.0735m),
        (2020, 2, 117551.020000m, 4386747.9735m),
        (2020, 3, 126801.630000m, 4326125.1044m),
        (2020, 4, 118876.530000m, 4055742.3494m),
        (2020, 5, 118876.530000m, 4055742.3494m),
        (2020, 6, 91669.130000m, 2869530.7920m),
        (2020, 7, 135576.940000m, 4243982.7237m),
        (2020, 8, 135576.940000m, 4243982.7237m),
        (2020, 9, 122839.080000m, 3351784.7438m),
        (2020, 10, 146246.860000m, 3990488.9728m),
        (2020, 11, 138308.790000m, 3773890.9494m),
        (2020, 12, 142712.950000m, 3794708.0733m),
        (2021, 1, 147529.380000m, 3922775.9592m),
        (2021, 2, 149458.190000m, 3974062.6216m),
        (2021, 3, 161387.440000m, 3745275.9514m),
        (2021, 4, 159165.130000m, 3693703.3867m),
        (2021, 5, 160977.000000m, 3735750.9781m),
        (2021, 6, 163194.730000m, 3340636.7207m),
        (2021, 7, 166288.710000m, 3403971.2610m),
        (2021, 8, 190221.580000m, 3893883.0636m),
        (2021, 9, 180896.460000m, 3321607.0518m),
        (2021, 10, 184880.370000m, 3394759.3045m),
        (2021, 11, 195263.900000m, 3585420.8933m),
        (2021, 12, 210981.240000m, 3477223.3403m),
        (2022, 1, 254744.040000m, 4198486.6602m),
        (2022, 2, 212196.880000m, 3497258.5424m),
        (2022, 3, 231971.070000m, 3508924.1414m),
        (2022, 4, 232690.600000m, 3519808.1546m),
        (2022, 5, 268835.000000m, 4066548.5638m),
        (2022, 6, 290179.620000m, 3714801.8137m),
        (2022, 7, 289157.520000m, 3701717.1631m),
        (2022, 8, 282623.450000m, 3618069.7481m),
        (2022, 9, 314507.540000m, 3454348.2114m),
        (2022, 10, 346189.450000m, 3802321.9011m),
        (2022, 11, 356568.840000m, 3916322.4344m),
        (2022, 12, 387292.780000m, 3633233.9679m),
        (2023, 1, 377975.570000m, 3545828.2490m),
        (2023, 2, 411128.650000m, 3856840.7507m),
        (2023, 3, 502187.130000m, 4013438.8633m),
        (2023, 4, 627231.230000m, 5012781.1814m),
        (2023, 5, 595351.370000m, 4757999.9227m),
        (2023, 6, 692468.490000m, 4479666.3296m),
        (2023, 7, 700318.890000m, 4530451.5611m),
        (2023, 8, 763347.590000m, 4938192.2010m),
        (2023, 9, 776478.320000m, 3982525.7706m),
        (2023, 10, 895276.570000m, 4591837.1705m),
        (2023, 11, 955328.250000m, 4899839.7985m),
        (2023, 12, 1004803.080000m, 4140490.8126m),
        (2024, 1, 957320.120000m, 3944827.8378m),
        (2024, 2, 957320.120000m, 3944827.8378m),
        (2024, 3, 957320.120000m, 3067529.7649m),
        (2024, 4, 1471616.100000m, 4715482.4128m),
        (2024, 5, 1782556.120000m, 5711823.9151m),
        (2024, 6, 2260700.160000m, 4970337.7046m),
        (2024, 7, 1471616.100000m, 3235470.6377m),
        (2024, 8, 2268566.540000m, 4987632.5966m),
        (2024, 9, 2334358.450000m, 3881922.1810m),
        (2024, 10, 2549312.640000m, 4239380.3246m),
        (2024, 11, 2511039.390000m, 4175733.8104m),
        (2024, 12, 2712394.820000m, 3914988.2918m),
        (2025, 1, 2544298.190000m, 3672362.7221m),
        (2025, 2, 2741966.490000m, 3957671.1420m),
        (2025, 3, 2696124.100000m, 3478122.8493m),
        (2025, 4, 2665944.990000m, 3439190.4233m),
        (2025, 5, 2881375.040000m, 3717104.9968m),
        (2025, 6, 2899224.500000m, 3299651.2974m),
        (2025, 7, 2890089.320000m, 3289254.4107m),
        (2025, 8, 3028059.690000m, 3446280.5777m),
        (2025, 9, 3184030.050000m, 3365546.3566m),
        (2025, 10, 3184030.050000m, 3365546.3566m),
        (2025, 11, 3184030.050000m, 3365546.3566m),
    ];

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
