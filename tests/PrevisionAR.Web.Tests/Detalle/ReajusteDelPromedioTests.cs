using PrevisionAR.Tests.Compartido;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Lo que la pantalla del reajuste pasa al motor (ficha R014 y R009), con una serie ficticia de 2020 a 2029.</summary>
public class ReajusteDelPromedioTests
{
    // Serie A: 100 en cada mes de 01/2020 a 11/2029 y 200 en 12/2029. Coeficiente 2 para todos los meses salvo el último.
    private static readonly SeriesParaReajusteCargadas Series = new(
        [new SerieDisponible(
            new SerieParaReajuste("A", Meses().ToDictionary(m => m, m => m == (2029, 12) ? 200m : 100m)),
            "Ficticia", "https://www.argentina.gob.ar/ficticia", "01/2020", "12/2029", null)],
        []);

    private static IEnumerable<(int Anio, int Mes)> Meses() => Enumerable.Range(0, 120).Select(i => (2020 + i / 12, i % 12 + 1));

    private static readonly IReadOnlyList<RemuneracionMensual> Remuneraciones =
        Meses().Select(m => new RemuneracionMensual(m.Anio, m.Mes, 1_000m, 1m)).ToList();

    private static DatosDelReajusteEnEdicion Datos(bool? tope = false, string? serie = "A")
    {
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2029, 12, 1), Corte = CorteDeDecimales.SinCortar, AplicarTope = tope };
        datos.Tramos[0].Serie = serie;
        return datos;
    }

    [Fact]
    public void Calcular_CadenaCompleta_DaElPromedioReajustadoYLaDiferenciaConAnses()
    {
        var calculado = ReajusteDelPromedio.Calcular(Datos(), Remuneraciones, tope: null, promedioAnses: 1_000m, Series);

        Assert.Empty(calculado.Errores);
        Assert.Equal(1_991.66m, calculado.Promedio!.Promedio); // (119 × 2.000 + 1.000) ÷ 120, truncado
        Assert.Equal(991.66m, calculado.Diferencia);
        Assert.Equal(99.17m, calculado.DiferenciaPorcentual);
        Assert.Equal(2m, calculado.Reajuste!.Meses[0].Coeficiente);
    }

    [Fact]
    public void Calcular_ConTope_LoAplicaEnElPromedio()
    {
        var calculado = ReajusteDelPromedio.Calcular(Datos(tope: true), Remuneraciones, tope: 1_500m, promedioAnses: null, Series);

        Assert.Equal(1_495.83m, calculado.Promedio!.Promedio);
        Assert.Null(calculado.Diferencia);
    }

    [Fact]
    public void Calcular_SinRemuneraciones_PideCargarlas()
    {
        var calculado = ReajusteDelPromedio.Calcular(Datos(), [], null, null, Series);

        Assert.Equal([ReajusteDelPromedio.FaltanLasRemuneraciones], calculado.Errores);
    }

    [Fact]
    public void Calcular_FaltanElecciones_LasPideTodasJuntas()
    {
        var datos = new DatosDelReajusteEnEdicion();
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = "A" });

        var calculado = ReajusteDelPromedio.Calcular(datos, Remuneraciones, tope: null, null, Series);

        Assert.Equal(
            ["Elija el mes de adquisición.", "Elija cómo cortar los decimales: cambia los centavos de cada actualizada.",
             "Indique si se aplica el tope a las actualizadas.", "Elija la serie del tramo 1.", "Falta el último mes del tramo 1."],
            calculado.Errores);
    }

    [Fact]
    public void Calcular_TopeSinCargar_LoDice()
    {
        var calculado = ReajusteDelPromedio.Calcular(Datos(tope: true), Remuneraciones, tope: null, null, Series);

        Assert.Equal(["Eligió aplicar el tope, pero no hay tope cargado en la sección del promedio."], calculado.Errores);
    }

    [Fact]
    public void Calcular_CadenaQueNoLlegaALaAdquisicion_MuestraElMensajeDelMotorSinJergas()
    {
        var datos = Datos();
        datos.Tramos.Insert(0, new TramoDeLaCadenaEnEdicion { Serie = "A", UltimoMes = new DateOnly(2029, 12, 1) });

        var error = Assert.Single(ReajusteDelPromedio.Calcular(datos, Remuneraciones, null, null, Series).Errores);

        Assert.Contains("tiene que terminar después", error, StringComparison.Ordinal);
        Assert.DoesNotContain("Parameter", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_MesSinCoeficiente_NoPromediaYDiceCuales()
    {
        var conUnoAntes = Remuneraciones.Prepend(new RemuneracionMensual(2019, 12, 1_000m, 1m)).ToList();

        var calculado = ReajusteDelPromedio.Calcular(Datos(), conUnoAntes, null, null, Series);

        Assert.Null(calculado.Promedio);
        Assert.Equal("La serie A no tiene 12/2019.", Assert.Single(calculado.SinCoeficiente).Motivo);
    }

    [Fact]
    public void Calcular_TopeCargadoPeroElegidoNo_NoLoAplica()
    {
        var calculado = ReajusteDelPromedio.Calcular(Datos(tope: false), Remuneraciones, tope: 1_500m, null, Series);

        Assert.Equal(1_991.66m, calculado.Promedio!.Promedio);
    }

    [FactConCasoPrivado("cd-001")]
    public void Calcular_Cd001ConLaCadenaDelInforme_DaElPromedioSinTope()
    {
        // Ficha R014, "En pantalla": ISBIC no calificado hasta 02/2009, movilidad hasta 12/2019 y RIPTE hasta 01/2026,
        // sin cortar y sin tope. El informe de referencia da un centavo más (RIPTE de 12/2019). Datos fuera del repo.
        var caso = CasosPrivados.Cargar("cd-001");
        var series = CargaDeSeriesParaReajuste.DelPrograma(CargaDeValoresOficiales.DelPrograma().Tabla);
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2026, 1, 1), Corte = CorteDeDecimales.SinCortar, AplicarTope = false };
        datos.Tramos[0] = new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.IsbicNoCalificado, UltimoMes = new DateOnly(2009, 2, 1) };
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Movilidad, UltimoMes = new DateOnly(2019, 12, 1) });
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Ripte });
        var meses = caso.Remuneraciones()
            .Select(p => RemuneracionMensual.DelPrpa(p.Anio, p.Mes, p.Original, p.Actualizado)).ToList();

        var calculado = ReajusteDelPromedio.Calcular(datos, meses, tope: null, promedioAnses: null, series);

        Assert.Equal(caso.Valor("PromedioReajustadoSinTope"), calculado.Promedio!.Promedio);
    }

    [Fact]
    public void Avisos_MovilidadQueTerminaEnFebrero2020_SinAvisoDe2020()
    {
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2020, 2, 1) };
        datos.Tramos[0].Serie = CargaDeSeriesParaReajuste.Movilidad;

        Assert.Equal([ReajusteDelPromedio.AvisoSiempre], ReajusteDelPromedio.Avisos(datos, [new(2015, 1, 1m, 1m)]));
    }

    [Fact]
    public void Avisos_MovilidadEntre2021Y2023_AvisaQueDesde2020NoSePuedeUsar()
    {
        // El índice de la movilidad se corta en 03/2020: un tramo posterior tampoco tiene coeficiente.
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2023, 12, 1) };
        datos.Tramos[0] = new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Ripte, UltimoMes = new DateOnly(2021, 6, 1) };
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Movilidad });

        var avisos = ReajusteDelPromedio.Avisos(datos, [new(2015, 1, 1m, 1m)]);

        Assert.Contains(ReajusteDelPromedio.AvisoMovilidad2020, avisos);
    }

    [Fact]
    public void Avisos_IsbicQueTerminaEnAgosto2015_SinAvisoDeProvisorios()
    {
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2015, 8, 1) };
        datos.Tramos[0].Serie = CargaDeSeriesParaReajuste.IsbicCalificado;

        Assert.Equal([ReajusteDelPromedio.AvisoSiempre], ReajusteDelPromedio.Avisos(datos, [new(2006, 1, 1m, 1m)]));
    }

    [Fact]
    public void Avisos_CadenaQuePasaPorLosMesesDudosos_LosMuestraTodos()
    {
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2026, 1, 1) };
        datos.Tramos[0] = new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.IsbicNoCalificado, UltimoMes = new DateOnly(2009, 2, 1) };
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Movilidad, UltimoMes = new DateOnly(2024, 12, 1) });
        IReadOnlyList<RemuneracionMensual> meses = [new(2005, 5, 1m, 1m)];

        var avisos = ReajusteDelPromedio.Avisos(datos, meses);

        Assert.Equal([ReajusteDelPromedio.AvisoSiempre, ReajusteDelPromedio.AvisoMovilidad2020, ReajusteDelPromedio.AvisoMovilidad2024, ReajusteDelPromedio.AvisoEmpalme], avisos);
    }

    [Fact]
    public void Avisos_IsbicEn2016UnSoloTramo_SoloElDelIsbic()
    {
        var datos = new DatosDelReajusteEnEdicion { MesDeAdquisicion = new DateOnly(2016, 6, 1) };
        datos.Tramos[0].Serie = CargaDeSeriesParaReajuste.IsbicCalificado;

        var avisos = ReajusteDelPromedio.Avisos(datos, [new(2007, 1, 1m, 1m)]);

        Assert.Equal([ReajusteDelPromedio.AvisoSiempre, ReajusteDelPromedio.AvisoIsbicProvisorio], avisos);
    }

    // Ficha R014, criterio 9 (meses simultáneos con autónomo, R022): autónomo todo 2029 con renta 500 y tope 2.200.
    private static readonly PeriodoDeAportesAutonomos[] Autonomo2029 = [new(2029, 1, 2029, 12, "C", 12, 500m)];

    [Fact]
    public void Calcular_ConAutonomosYTope_RecortaLosMesesSimultaneosConLaReajustada()
    {
        // Criterio 9: de 01 a 11/2029, 2.000 + 500 > 2.200: 1.760 y 440. En 12/2029 (coeficiente 1), 1.000 + 500 no pasa.
        var calculado = ReajusteDelPromedio.Calcular(Datos(tope: true), Remuneraciones, tope: 2_200m, promedioAnses: null, Series, Autonomo2029,
            promedioDeAutonomosAnses: 500m);

        Assert.Empty(calculado.Errores);
        Assert.Equal(1_969.66m, calculado.Promedio!.Promedio); // (108 × 2.000 + 11 × 1.760 + 1.000) ÷ 120, truncado
        Assert.Equal(445.00m, calculado.Promedio.Autonomos!.Promedio); // (11 × 440 + 500) ÷ 12
        Assert.Equal(11, calculado.Promedio.Autonomos.MesesConRecorte);
        Assert.Equal(-55.00m, calculado.DiferenciaDeAutonomos);
    }

    [Fact]
    public void Datos_RehacerElRecorte_VieneMarcado()
    {
        // Criterio 11: la opción viene aplicada por defecto (decisión del responsable, 20/12/2026).
        Assert.True(new DatosDelReajusteEnEdicion().RehacerElRecorteDeAutonomos);
    }

    [Fact]
    public void Calcular_SinRehacerElRecorte_SoloTopeaYDejaElPromedioDeAutonomos()
    {
        // Criterio 11: cada mes de 2029 topea 2.000 en 2.200 (no pasa); no hay lado de autónomos reajustado.
        var datos = Datos(tope: true);
        datos.RehacerElRecorteDeAutonomos = false;

        var calculado = ReajusteDelPromedio.Calcular(datos, Remuneraciones, tope: 2_200m, promedioAnses: null, Series, Autonomo2029,
            promedioDeAutonomosAnses: 500m);

        Assert.Equal(1_991.66m, calculado.Promedio!.Promedio);
        Assert.Null(calculado.Promedio.Autonomos);
        Assert.True(calculado.RecorteNoRehecho);
        Assert.Null(calculado.DiferenciaDeAutonomos);
    }

    [Fact]
    public void Calcular_SinAutonomos_LaOpcionNoCambiaNada()
    {
        var datos = Datos(tope: true);
        datos.RehacerElRecorteDeAutonomos = false;

        var calculado = ReajusteDelPromedio.Calcular(datos, Remuneraciones, tope: 1_500m, promedioAnses: null, Series);

        Assert.Equal(1_495.83m, calculado.Promedio!.Promedio);
        Assert.False(calculado.RecorteNoRehecho);
    }

    [Fact]
    public void Calcular_ConAutonomosSinTope_NoRecorta()
    {
        // Criterio 9
        var calculado = ReajusteDelPromedio.Calcular(Datos(tope: false), Remuneraciones, tope: 2_200m, promedioAnses: null, Series, Autonomo2029);

        Assert.Equal(1_991.66m, calculado.Promedio!.Promedio);
        Assert.Equal(500.00m, calculado.Promedio.Autonomos!.Promedio);
        Assert.Null(calculado.DiferenciaDeAutonomos);
    }
}
