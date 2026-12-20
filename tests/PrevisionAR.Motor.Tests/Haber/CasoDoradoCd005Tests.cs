using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Caso dorado CD-005 (docs/conocimiento/casos-dorados.md): PRPA real de un caso mixto, con pluriempleo y aportes
/// autónomos simultáneos, anonimizado y aprobado por el responsable el 2026-12-20. Fichas R009, R022 y R007. Compara con
/// lo que calculó ANSES; lo que no coincide no se ajusta en el código: queda documentado y preguntado (R009-13 a R009-15).
/// </summary>
public class CasoDoradoCd005Tests
{
    /// <summary>"Haber Rel. Dep." del detalle del beneficio.</summary>
    private const decimal HaberRelDepAnses = 256_177.77m;

    /// <summary>"Haber Autónomos" del detalle.</summary>
    private const decimal HaberAutonomosAnses = 19_468.53m;

    /// <summary>"Sumatoria de Remuneraciones - Relación Dep." (10/2011 a 09/2021).</summary>
    private const decimal SumatoriaDependenciaAnses = 30_741_333.42m;

    /// <summary>"Sumatoria de Remuneraciones - Autónomos" (12/1993 a 03/2021).</summary>
    private const decimal SumatoriaAutonomosAnses = 2_725_595.60m;

    /// <summary>Base imponible máxima de 09/2021, el mes del cese, como la usa el informe de referencia del caso.</summary>
    private const decimal Tope = 283_742.60m;

    /// <summary>Los 220 renglones del "Detalle de remuneraciones": año, mes, importe original e importe actualizado.</summary>
    private static readonly (int Anio, int Mes, decimal Original, decimal Actualizado)[] Remuneraciones =
    [
        (2011, 10, 14386.41m, 261736.926748m),
        (2011, 10, 9484.80m, 172560.242814m),
        (2011, 11, 8447.40m, 153686.466256m),
        (2011, 11, 14386.41m, 261736.926748m),
        (2011, 12, 8447.40m, 153686.466256m),
        (2011, 12, 14955.42m, 272089.122236m),
        (2012, 1, 9235.82m, 168030.463666m),
        (2012, 1, 15345.63m, 279188.347559m),
        (2012, 2, 8447.40m, 153686.466256m),
        (2012, 2, 15345.63m, 279188.347559m),
        (2012, 3, 8447.40m, 130663.548934m),
        (2012, 3, 15345.63m, 237364.689304m),
        (2012, 4, 9292.14m, 143729.903827m),
        (2012, 4, 15345.63m, 237364.689304m),
        (2012, 5, 9292.14m, 143729.903827m),
        (2012, 5, 15345.63m, 237364.689304m),
        (2012, 6, 9292.14m, 143729.903827m),
        (2012, 6, 19070.56m, 294981.383990m),
        (2012, 7, 9292.14m, 143729.903827m),
        (2012, 7, 19070.55m, 294981.383990m),
        (2012, 8, 9292.14m, 143729.903827m),
        (2012, 8, 19070.55m, 294981.383990m),
        (2012, 9, 9292.14m, 128998.298176m),
        (2012, 9, 19514.13m, 270905.255450m),
        (2012, 10, 10221.35m, 141898.072463m),
        (2012, 10, 20639.67m, 286530.584441m),
        (2012, 11, 10221.35m, 141898.072463m),
        (2012, 11, 19889.31m, 276113.698447m),
        (2012, 12, 10221.35m, 141898.072463m),
        (2012, 12, 19889.31m, 276113.698447m),
        (2013, 1, 11175.35m, 155141.994365m),
        (2013, 1, 20077.91m, 278731.941288m),
        (2013, 2, 10221.35m, 141898.072463m),
        (2013, 2, 20054.39m, 278405.424472m),
        (2013, 3, 10221.35m, 123196.798457m),
        (2013, 3, 20054.39m, 241713.339531m),
        (2013, 4, 11447.92m, 137980.510695m),
        (2013, 4, 20054.39m, 241713.339531m),
        (2013, 5, 11447.92m, 137980.510695m),
        (2013, 5, 20054.39m, 241713.339531m),
        (2013, 6, 11447.92m, 137980.510695m),
        (2013, 6, 24473.92m, 294981.444692m),
        (2013, 7, 11447.92m, 137980.510695m),
        (2013, 7, 24473.92m, 294981.444692m),
        (2013, 8, 11447.92m, 137980.510695m),
        (2013, 8, 24473.92m, 294981.444692m),
        (2013, 9, 11447.92m, 120601.792409m),
        (2013, 9, 25156.25m, 265016.600421m),
        (2013, 10, 12592.71m, 132661.950580m),
        (2013, 10, 25156.25m, 265016.600421m),
        (2013, 11, 12592.71m, 132661.950580m),
        (2013, 11, 25156.25m, 265016.600421m),
        (2013, 12, 18609.42m, 196046.915745m),
        (2013, 12, 25156.25m, 265016.600421m),
        (2014, 1, 14187.80m, 149465.938820m),
        (2014, 1, 25795.86m, 271754.777526m),
        (2014, 2, 12592.71m, 132661.950580m),
        (2014, 2, 25795.86m, 271754.777526m),
        (2014, 3, 14103.83m, 133484.260057m),
        (2014, 3, 25795.86m, 244142.285083m),
        (2014, 4, 14103.83m, 133484.260057m),
        (2014, 4, 25795.86m, 244142.285083m),
        (2014, 5, 14103.83m, 133484.260057m),
        (2014, 5, 25795.86m, 244142.285083m),
        (2014, 6, 14103.83m, 133484.260057m),
        (2014, 6, 31116.76m, 294501.400255m),
        (2014, 7, 14103.83m, 133484.260057m),
        (2014, 7, 31116.76m, 294501.400255m),
        (2014, 8, 14103.83m, 133484.260057m),
        (2014, 8, 31116.76m, 294501.400255m),
        (2014, 9, 15091.10m, 121856.647251m),
        (2014, 9, 33057.44m, 266930.098210m),
        (2014, 10, 15091.10m, 121856.647251m),
        (2014, 10, 33057.44m, 266930.098210m),
        (2014, 11, 15091.10m, 121856.647251m),
        (2014, 11, 33057.44m, 266930.098210m),
        (2014, 12, 15091.10m, 121856.647251m),
        (2014, 12, 33057.44m, 266930.098210m),
        (2015, 1, 17203.85m, 138916.545567m),
        (2015, 1, 33322.81m, 269072.890881m),
        (2015, 2, 15091.10m, 121856.647251m),
        (2015, 2, 33322.81m, 269072.890881m),
        (2015, 3, 15091.10m, 103041.304964m),
        (2015, 3, 39120.92m, 267115.760164m),
        (2015, 4, 17354.76m, 118497.466569m),
        (2015, 4, 39120.92m, 267115.760164m),
        (2015, 5, 17354.76m, 118497.466569m),
        (2015, 5, 39120.92m, 267115.760164m),
        (2015, 6, 17354.76m, 118497.466569m),
        (2015, 6, 43033.06m, 293827.663922m),
        (2015, 7, 17354.76m, 118497.466569m),
        (2015, 7, 43033.06m, 293827.663922m),
        (2015, 8, 17354.76m, 118497.466569m),
        (2015, 8, 43033.06m, 293827.663922m),
        (2015, 9, 17354.76m, 105340.444990m),
        (2015, 9, 43033.06m, 261203.363785m),
        (2015, 10, 19437.33m, 117981.291105m),
        (2015, 10, 43033.06m, 261203.363785m),
        (2015, 11, 19437.33m, 117981.291105m),
        (2015, 11, 43033.06m, 261203.363785m),
        (2015, 12, 29156.00m, 176971.967007m),
        (2015, 12, 43033.06m, 261203.363785m),
        (2016, 1, 22158.56m, 134498.694925m),
        (2016, 1, 43767.28m, 265659.954457m),
        (2016, 2, 19437.33m, 117981.291105m),
        (2016, 2, 43767.28m, 265659.954457m),
        (2016, 2, 73759.19m, 294982.089805m),
        (2016, 3, 19437.33m, 102281.136632m),
        (2016, 3, 115907.30m, 294980.588634m),
        (2016, 4, 23324.80m, 122737.385007m),
        (2016, 4, 115907.30m, 294980.588634m),
        (2016, 5, 29156.00m, 153421.731259m),
        (2016, 5, 123283.22m, 294980.588634m),
        (2016, 6, 23324.80m, 122737.385007m),
        (2016, 6, 155539.23m, 294980.588634m),
        (2016, 7, 23324.80m, 122737.385007m),
        (2016, 7, 133293.40m, 294980.588634m),
        (2016, 8, 23324.80m, 122737.385007m),
        (2016, 8, 133293.40m, 294980.588634m),
        (2016, 9, 23324.80m, 107513.476705m),
        (2016, 9, 133293.40m, 294982.311814m),
        (2016, 10, 25657.28m, 118264.824376m),
        (2016, 10, 133293.40m, 294982.311814m),
        (2016, 11, 51314.57m, 236529.694846m),
        (2016, 11, 165283.81m, 294982.311814m),
        (2016, 12, 25657.28m, 118264.824376m),
        (2016, 12, 191935.04m, 294982.311814m),
        (2017, 1, 29249.29m, 134821.857382m),
        (2017, 1, 152274.37m, 294982.311814m),
        (2017, 2, 25657.28m, 118264.824376m),
        (2017, 2, 152274.37m, 294982.311814m),
        (2017, 3, 25657.28m, 104696.197217m),
        (2017, 3, 152274.37m, 294982.488878m),
        (2017, 4, 28223.01m, 115165.825099m),
        (2017, 4, 167501.81m, 294982.488878m),
        (2017, 5, 42334.51m, 172748.717246m),
        (2017, 5, 182729.25m, 294982.488878m),
        (2017, 6, 28223.01m, 115165.825099m),
        (2017, 6, 215107.93m, 294982.488878m),
        (2017, 7, 28223.01m, 115165.825099m),
        (2017, 7, 209377.25m, 294982.488878m),
        (2017, 8, 28223.01m, 115165.825099m),
        (2017, 8, 184251.98m, 294982.488878m),
        (2017, 9, 28223.01m, 101628.860836m),
        (2017, 9, 184251.98m, 294982.498298m),
        (2017, 10, 31609.78m, 113824.355825m),
        (2017, 10, 184251.98m, 294982.498298m),
        (2017, 11, 63219.55m, 227648.675640m),
        (2017, 11, 184251.98m, 294982.498298m),
        (2017, 12, 31609.78m, 113824.355825m),
        (2017, 12, 235418.70m, 294982.498298m),
        (2018, 1, 36035.15m, 129759.768521m),
        (2018, 1, 187864.77m, 294982.498298m),
        (2018, 2, 31609.78m, 113824.355825m),
        (2018, 2, 187864.77m, 294982.498298m),
        (2018, 3, 31609.78m, 106278.570863m),
        (2018, 3, 187864.77m, 291153.768295m),
        (2018, 4, 31609.78m, 106278.570863m),
        (2018, 4, 197258.01m, 291153.768295m),
        (2018, 5, 31609.78m, 106278.570863m),
        (2018, 5, 206651.25m, 291153.768295m),
        (2018, 6, 31609.78m, 101570.765180m),
        (2018, 6, 259518.55m, 294089.449074m),
        (2018, 7, 31609.78m, 101570.765180m),
        (2018, 7, 206651.25m, 294089.449074m),
        (2018, 8, 31609.78m, 101570.765180m),
        (2018, 8, 197258.01m, 294089.449074m),
        (2018, 9, 47414.67m, 142745.040649m),
        (2018, 9, 256435.41m, 293943.151311m),
        (2018, 10, 36351.25m, 109437.873530m),
        (2018, 10, 236709.61m, 293943.151311m),
        (2018, 11, 36351.25m, 109437.873530m),
        (2018, 11, 287996.69m, 293943.151311m),
        (2018, 12, 36351.25m, 103796.251636m),
        (2018, 12, 370501.80m, 300480.015493m),
        (2019, 1, 43136.82m, 123171.561459m),
        (2019, 1, 243272.24m, 300480.015493m),
        (2019, 2, 36351.25m, 103796.251636m),
        (2019, 2, 243272.24m, 300480.015493m),
        (2019, 3, 36351.25m, 97456.439294m),
        (2019, 3, 311663.88m, 315502.616650m),
        (2019, 4, 44348.52m, 118896.842534m),
        (2019, 4, 311663.88m, 315502.616650m),
        (2019, 5, 44348.52m, 118896.842534m),
        (2019, 5, 340443.44m, 315502.616650m),
        (2019, 6, 44348.52m, 109146.602114m),
        (2019, 6, 474742.98m, 320735.643271m),
        (2019, 7, 44348.52m, 109146.602114m),
        (2019, 7, 369682.01m, 320735.643271m),
        (2019, 8, 44348.52m, 109146.602114m),
        (2019, 8, 389585.40m, 320735.643271m),
        (2019, 9, 44348.52m, 96389.529322m),
        (2019, 9, 439742.77m, 317861.024456m),
        (2019, 10, 48783.37m, 106028.477908m),
        (2019, 10, 469985.61m, 317861.024456m),
        (2019, 11, 53218.23m, 115667.448228m),
        (2019, 11, 460961.24m, 317861.024456m),
        (2019, 12, 53218.23m, 108157.968805m),
        (2019, 12, 146203.77m, 297136.954664m),
        (2020, 1, 66712.30m, 135582.616376m),
        (2020, 2, 57218.23m, 116287.361218m),
        (2020, 3, 57218.23m, 106314.003169m),
        (2020, 4, 57218.23m, 106314.003169m),
        (2020, 5, 57218.23m, 106314.003169m),
        (2020, 6, 57218.23m, 97544.775419m),
        (2020, 7, 57218.23m, 97544.775419m),
        (2020, 8, 57218.23m, 97544.775419m),
        (2020, 9, 68661.88m, 102032.157372m),
        (2020, 10, 68661.88m, 102032.157372m),
        (2020, 11, 68661.88m, 102032.157372m),
        (2020, 12, 68661.88m, 99428.867443m),
        (2021, 1, 184000.00m, 266449.325442m),
        (2021, 2, 189000.00m, 273689.796242m),
        (2021, 3, 225171.69m, 284581.853031m),
        (2021, 4, 197000.00m, 248978.662591m),
        (2021, 5, 199500.00m, 252138.290289m),
        (2021, 6, 249645.01m, 278309.367589m),
        (2021, 7, 203000.00m, 226308.555579m),
        (2021, 8, 205500.00m, 229095.606756m),
        (2021, 9, 207500.00m, 207500.000000m),
    ];

    /// <summary>El "Detalle de aportes autónomos": desde, hasta, categoría, meses e importe actualizado de un mes.</summary>
    private static readonly PeriodoDeAportesAutonomos[] Autonomos =
    [
        new(1993, 12, 2000, 6, "C", 79, 18_624.41m),
        new(2000, 7, 2000, 8, "A", 2, 11_349.38m),
        new(2016, 4, 2020, 7, "01", 52, 29_101.80m),
        new(2020, 9, 2021, 3, "01", 7, 29_101.80m),
    ];

    private static ResultadoDelPromedio Promedio() =>
        PromedioDeRemuneraciones.Calcular(
            new DatosDelPromedio(Remuneraciones.Select(r => RemuneracionMensual.DelPrpa(r.Anio, r.Mes, r.Original, r.Actualizado)).ToList())
            {
                Tope = Tope,
                PromedioAnses = HaberRelDepAnses,
                SumatoriaAnses = SumatoriaDependenciaAnses,
                Autonomos = Autonomos,
                SumatoriaAutonomosAnses = SumatoriaAutonomosAnses,
                PromedioAutonomosAnses = HaberAutonomosAnses,
            });

    // R009, criterio 11: 220 renglones en 120 meses distintos; 99 meses tienen más de una remuneración.
    [Fact]
    public void Promedio_Pluriempleo_JuntaLos220RenglonesEn120Meses()
    {
        var resultado = Promedio();

        Assert.Empty(resultado.Problemas);
        Assert.Equal(120, resultado.Detalle.Count);
        Assert.Equal(220, resultado.Detalle.Sum(m => m.Lineas.Count));
        Assert.Equal(99, resultado.Detalle.Count(m => m.Lineas.Count > 1));
    }

    // R022, criterios 5 y 9: con el recorte proporcional (dependencia sin topear antes) las dos sumatorias quedan a
    // $ 256,85 y $ 8,41 de las de ANSES; las otras lecturas del ap. 5 c) erran por cientos de miles (ficha R022).
    // La diferencia que queda no se explica: se documenta, no se ajusta (pregunta R009-13).
    [Fact]
    public void Promedio_RecorteProporcional_QuedaCercaDeLasSumatoriasDeAnses()
    {
        var resultado = Promedio();

        Assert.Equal(59, resultado.Autonomos!.MesesSimultaneos);
        Assert.Equal(140, resultado.Autonomos.Meses);
        Assert.Equal(256.85m, resultado.DiferenciaDeSuma);
        Assert.Equal(8.41m, resultado.Autonomos.DiferenciaDeSuma);
    }

    // R007, criterio 13: con el promedio de dependencia impreso y el de autónomos de la sumatoria ÷ 140 meses,
    // redondeado, la PC y la PAP del alta (12/2023) salen al centavo aplicando la movilidad de la Ley 27.609
    // truncando en cada aumento (convención de R013, a validar: REA-12).
    [Fact]
    public void ControlDelDetalle_PcYPapDelAlta_CoincidenAlCentavo()
    {
        var detalle = new DetalleDelBeneficio(
            new DateOnly(2021, 10, 13),
            HastaJunio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(4, 6), Autonomos = new AniosYMeses(0, 1), Simultaneos = new AniosYMeses(0, 6) },
            DesdeJulio1994: TiempoDelDetalle.Vacio with { Dependencia = new AniosYMeses(14, 7), Autonomos = new AniosYMeses(1, 10), Simultaneos = new AniosYMeses(9, 3) },
            PromedioDependencia: HaberRelDepAnses,
            PromedioAutonomos: HaberAutonomosAnses)
        { SumatoriaDependencia = SumatoriaDependenciaAnses, SumatoriaAutonomos = SumatoriaAutonomosAnses };

        var resultado = ControlDelDetalle.Controlar(detalle);

        Assert.Equal(19_065.91m, resultado.Pc!.Calculada);
        Assert.Equal(96_051.62m, resultado.Pap!.Calculada);
        Assert.Equal(64_326.48m, AlAlta(resultado.Pc.Calculada));
        Assert.Equal(324_068.84m, AlAlta(resultado.Pap.Calculada));
    }

    /// <summary>Aumentos de movilidad de la Ley 27.609 de 12/2021 a 09/2023, en porcentaje.</summary>
    private static readonly decimal[] AumentosHastaElAlta = [12.11m, 12.28m, 15m, 15.53m, 15.62m, 17.04m, 20.92m, 23.29m];

    // Aplica los aumentos truncando cada paso.
    private static decimal AlAlta(decimal importe) =>
        AumentosHastaElAlta
            .Aggregate(importe, (valor, porcentaje) => Math.Truncate(valor * (1 + (porcentaje / 100m)) * 100m) / 100m);
}
