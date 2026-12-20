using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>
/// Tests de la ficha R022 (docs/normativa/R022-autonomos-y-meses-simultaneos.md): rentas de autónomos y recorte
/// proporcional de los meses simultáneos, calculados dentro del promedio de R009. Casos ficticios, numerados como en la ficha.
/// </summary>
public class MesesSimultaneosTests
{
    /// <summary>"Dependencia 900": 120 meses de 01/2016 a 12/2025, remuneración 900 y coeficiente 1.</summary>
    private static List<RemuneracionMensual> Dependencia900(int anioDesde = 2016)
    {
        var inicio = new DateOnly(anioDesde, 1, 1);
        return Enumerable.Range(0, 120).Select(i => inicio.AddMonths(i))
            .Select(f => new RemuneracionMensual(f.Year, f.Month, 900m, 1m)).ToList();
    }

    private static PeriodoDeAportesAutonomos Periodo(int mesDesde, int anioDesde, int mesHasta, int anioHasta, int meses, decimal renta) =>
        new(anioDesde, mesDesde, anioHasta, mesHasta, "I", meses, renta);

    private static DatosDelPromedio Caso1() => new(Dependencia900())
    {
        Tope = 1_000m,
        Autonomos = [Periodo(1, 2025, 12, 2025, 12, 300m)],
    };

    // Caso 1 — Criterios 1, 4 y 8.
    [Fact]
    public void Calcular_MesesSimultaneosQuePasanElTope_RecortaEnProporcion()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1());

        Assert.Empty(resultado.Problemas);
        var simultaneos = resultado.Detalle.Where(m => m.Mes.Anio == 2025).ToList();
        Assert.Equal(12, simultaneos.Count);
        Assert.All(simultaneos, m =>
        {
            Assert.True(m.RecorteSimultaneo);
            Assert.Equal(750m, m.Computada);
            Assert.Equal(300m, m.Renta);
            Assert.Equal(250m, m.RentaComputada);
        });
        Assert.Equal(885.00m, resultado.Promedio);
        var autonomos = resultado.Autonomos!;
        Assert.Equal(3_000m, autonomos.Suma);
        Assert.Equal(12, autonomos.Meses);
        Assert.Equal(250.00m, autonomos.Promedio);
        Assert.Equal(12, autonomos.MesesConRecorte);
        Assert.Equal(Reglas.MesesSimultaneos, autonomos.Regla);
    }

    // Caso 2 — Criterio 5.
    [Fact]
    public void Calcular_SumaQueNoPasaElTope_NoRecorta()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Tope = 1_500m });

        Assert.Equal(900.00m, resultado.Promedio);
        Assert.Equal(300.00m, resultado.Autonomos!.Promedio);
        Assert.Equal(12, resultado.Autonomos.MesesSimultaneos);
        Assert.Equal(0, resultado.Autonomos.MesesConRecorte);
        Assert.DoesNotContain(resultado.Detalle, m => m.RecorteSimultaneo);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("En ningún mes simultáneo la remuneración más la renta pasa el tope", StringComparison.Ordinal));
    }

    // Caso 3 — Criterios 1 y 8: los meses de autónomo fuera de los 120 entran enteros.
    [Fact]
    public void Calcular_PeriodoFueraDeLosMesesDeDependencia_EntraEntero()
    {
        var datos = Caso1() with { Autonomos = [Periodo(6, 2010, 5, 2011, 12, 400m), Periodo(1, 2025, 12, 2025, 12, 300m)] };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        Assert.Equal(325.00m, resultado.Autonomos!.Promedio);
        Assert.Equal(24, resultado.Autonomos.Meses);
        Assert.Equal(12, resultado.Autonomos.MesesSimultaneos);
        Assert.Equal(885.00m, resultado.Promedio);
    }

    // Caso 4 — Criterios 6 y 8.
    [Fact]
    public void Calcular_MesesSimultaneosAnterioresAFebrero1994_NoSeRecortan()
    {
        var datos = new DatosDelPromedio(Dependencia900(1993))
        {
            Tope = 1_000m,
            Autonomos = [Periodo(12, 1993, 2, 1994, 3, 300m)],
        };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        Assert.Equal(898.75m, resultado.Promedio);
        Assert.Equal(283.33m, resultado.Autonomos!.Promedio);
        Assert.Equal(1, resultado.Autonomos.MesesConRecorte);
        var enero94 = Assert.Single(resultado.Detalle, m => m.Mes.Anio == 1994 && m.Mes.Mes == 1);
        Assert.False(enero94.RecorteSimultaneo);
        Assert.Equal(900m, enero94.Computada);
        var febrero94 = Assert.Single(resultado.Detalle, m => m.Mes.Anio == 1994 && m.Mes.Mes == 2);
        Assert.Equal(750m, febrero94.Computada);
    }

    // Caso 5 — Criterio 7.
    [Fact]
    public void Calcular_SinTope_NoRecortaYAvisa()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Tope = null });

        Assert.Equal(900.00m, resultado.Promedio);
        Assert.Equal(300.00m, resultado.Autonomos!.Promedio);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("No se informó el tope: no se controló el recorte de los meses simultáneos", StringComparison.Ordinal));
    }

    // Caso 6 — Criterio 2.
    [Fact]
    public void Calcular_PeriodoConMesesQueNoCoinciden_SinPromedio()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Autonomos = [Periodo(1, 2025, 12, 2025, 11, 300m)] });

        Assert.Null(resultado.Promedio);
        Assert.Null(resultado.Autonomos);
        Assert.Contains("01/2025 a 12/2025 son 12 meses y el período dice 11.", resultado.Problemas);
    }

    // Caso 7 — Criterio 3.
    [Fact]
    public void Calcular_MesEnDosPeriodos_SinPromedioYLoNombra()
    {
        var datos = Caso1() with { Autonomos = [Periodo(1, 2025, 6, 2025, 6, 300m), Periodo(6, 2025, 12, 2025, 7, 300m)] };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        Assert.Null(resultado.Promedio);
        Assert.Contains("06/2025 está en dos períodos de autónomo.", resultado.Problemas);
    }

    // Caso 8 — Criterio 4: la dependencia que sola ya pasa el tope también se recorta en proporción (D sin topear).
    [Fact]
    public void Calcular_DependenciaQueSolaPasaElTope_RecortaLasDosEnProporcion()
    {
        var meses = Dependencia900();
        var indice = meses.FindIndex(m => m.Anio == 2025 && m.Mes == 3);
        meses[indice] = new RemuneracionMensual(2025, 3, 1_200m, 1m);
        var datos = new DatosDelPromedio(meses) { Tope = 1_000m, Autonomos = [Periodo(3, 2025, 3, 2025, 1, 300m)] };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        var marzo = resultado.Detalle[indice];
        Assert.Equal(800m, marzo.Computada);
        Assert.Equal(200m, marzo.RentaComputada);
        Assert.False(marzo.TopeAplicado);
        Assert.Equal(899.16m, resultado.Promedio);
        Assert.Equal(200.00m, resultado.Autonomos!.Promedio);
    }

    // Caso 9 — Criterio 9.
    [Fact]
    public void Calcular_ConDatosDeAnses_InformaLasDiferencias()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAutonomosAnses = 2_999.99m, PromedioAutonomosAnses = 250.00m });

        Assert.Equal(0.01m, resultado.Autonomos!.DiferenciaDeSuma);
        Assert.Equal(0m, resultado.Autonomos.DiferenciaDePromedio);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Sumatoria de autónomos de ANSES: $ 2.999,99. Diferencia: +$ 0,01", StringComparison.Ordinal));
        Assert.Contains("El promedio de autónomos coincide al centavo con ANSES.", resultado.Explicacion);
    }

    // Caso 10 — Criterio 10.
    [Fact]
    public void Calcular_MasDe420Meses_CalculaYAvisa()
    {
        var datos = Caso1() with { Autonomos = [Periodo(1, 1980, 12, 2015, 432, 100m)] };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        Assert.Equal(100.00m, resultado.Autonomos!.Promedio);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Entre dependencia y autónomos hay 552 meses, más que los 420", StringComparison.Ordinal));
    }

    // Criterio 10: un mes simultáneo es un solo mes de servicios y se cuenta una vez.
    [Fact]
    public void Calcular_MasDe420ConSimultaneos_CuentaCadaMesUnaVez()
    {
        var datos = Caso1() with { Autonomos = [Periodo(1, 1990, 12, 2025, 432, 100m)] };

        var resultado = PromedioDeRemuneraciones.Calcular(datos);

        Assert.Equal(120, resultado.Autonomos!.MesesSimultaneos);
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Entre dependencia y autónomos hay 432 meses", StringComparison.Ordinal));
    }

    // Criterio 9: los datos de ANSES tienen que ser positivos.
    [Theory]
    [InlineData(0, 250)]
    [InlineData(3000, -1)]
    public void Calcular_SumatoriaOPromedioDeAutonomosNoPositivo_SinPromedio(int sumatoria, int promedio)
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { SumatoriaAutonomosAnses = sumatoria, PromedioAutonomosAnses = promedio });

        Assert.Null(resultado.Promedio);
        Assert.Contains("La sumatoria y el promedio de autónomos de ANSES tienen que ser mayores que cero.", resultado.Problemas);
    }

    // Caso 11 — Criterio 2.
    [Fact]
    public void Calcular_RentaCero_SinPromedio()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Autonomos = [Periodo(1, 2025, 12, 2025, 12, 0m)] });

        Assert.Null(resultado.Promedio);
        Assert.Contains("Período de autónomo 01/2025 a 12/2025: la renta tiene que ser mayor que cero.", resultado.Problemas);
    }

    // Criterio 2: desde posterior a hasta.
    [Fact]
    public void Calcular_DesdePosteriorAHasta_SinPromedio()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1() with { Autonomos = [Periodo(12, 2025, 1, 2025, 12, 300m)] });

        Assert.Contains("Período de autónomo 12/2025 a 01/2025: el mes desde es posterior al mes hasta.", resultado.Problemas);
    }

    // Criterio 11: la explicación cita la norma de cada paso.
    [Fact]
    public void Calcular_Explicacion_CitaElDecreto679()
    {
        var resultado = PromedioDeRemuneraciones.Calcular(Caso1());

        Assert.Contains(resultado.Explicacion, l => l.Contains("12 meses simultáneos", StringComparison.Ordinal) && l.Contains("ap. 5 c", StringComparison.Ordinal));
        Assert.Contains(resultado.Explicacion, l => l.StartsWith("Sumatoria de autónomos: $ 3.000,00. Promedio de autónomos = sumatoria ÷ 12 = $ 250,00", StringComparison.Ordinal));
    }

    [Fact]
    public void Recortar_SumaQueNoPasaElTope_DevuelveLoMismo()
    {
        Assert.Equal((600m, 300m), MesesSimultaneos.Recortar(600m, 300m, 1_000m));
        Assert.Equal((750m, 250m), MesesSimultaneos.Recortar(900m, 300m, 1_000m));
    }
}
