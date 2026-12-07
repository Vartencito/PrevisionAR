using PrevisionAR.Motor.Computo;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.Requisitos;

namespace PrevisionAR.Motor.Tests;

/// <summary>
/// Rango de fechas que admite el motor (validación de datos, no una regla previsional). Una fecha extrema, como un
/// 31/12/9999 tipeado de más, tiene que dar un error de validación claro y no una excepción que corte la pantalla.
/// Datos ficticios.
/// </summary>
public class FechasAdmitidasTests
{
    private static readonly Persona Persona = new(new DateOnly(1960, 5, 10), Sexo.Mujer);

    private static PeriodoDeServicio Periodo(DateOnly desde, DateOnly? hasta) =>
        new("Empresa (ficticia)", desde, hasta, TipoDeServicio.RelacionDeDependencia, OrigenDelServicio.ConAportes);

    private static DatosDelCaso Caso(DateOnly fechaDeCalculo, params PeriodoDeServicio[] periodos) =>
        new(Persona, new HistoriaLaboral(periodos), fechaDeCalculo, false);

    // El caso que cortaba la conexión de Blazor: fecha de cálculo 31/12/9999 y un período sin fecha hasta.
    [Fact]
    public void Evaluar_FechaDeCalculoAnio9999YPeriodoSinHasta_LanzaDatosPersonalesInvalidos()
    {
        var caso = Caso(new DateOnly(9999, 12, 31), Periodo(new DateOnly(2000, 1, 1), null));

        var ex = Assert.Throws<DatosPersonalesInvalidosException>(() => EvaluacionDeDerecho.Evaluar(caso));

        Assert.Contains("fecha de cálculo", ex.Message, StringComparison.Ordinal);
        Assert.Contains("01/01/1900", ex.Message, StringComparison.Ordinal);
        Assert.Contains("31/12/2100", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1899, 12, 31)]
    [InlineData(2101, 1, 1)]
    [InlineData(1, 1, 1)]
    public void Verificar_FechaDeCalculoFueraDeRango_LanzaDatosPersonalesInvalidos(int anio, int mes, int dia)
    {
        Assert.Throws<DatosPersonalesInvalidosException>(
            () => RequisitosPbu.Verificar(Persona, new HistoriaLaboral(), new DateOnly(anio, mes, dia)));
    }

    [Fact]
    public void Verificar_FechaDeCalculoEnElUltimoDiaAdmitidoConPeriodoSinHasta_Calcula()
    {
        var resultado = RequisitosPbu.Verificar(Persona, new HistoriaLaboral(Periodo(new DateOnly(2100, 1, 1), null)), FechasAdmitidas.Maxima);

        Assert.Equal(12, resultado.ServiciosAcreditadosMeses);
    }

    [Fact]
    public void Verificar_FechaDeCalculoEnElPrimerDiaAdmitido_Calcula()
    {
        var persona = new Persona(FechasAdmitidas.Minima, Sexo.Hombre);

        var resultado = RequisitosPbu.Verificar(persona, new HistoriaLaboral(Periodo(FechasAdmitidas.Minima, null)), FechasAdmitidas.Minima);

        Assert.Equal(0, resultado.EdadCumplidaMeses);
    }

    [Fact]
    public void Verificar_NacimientoAnteriorA1900_LanzaDatosPersonalesInvalidos()
    {
        var persona = new Persona(new DateOnly(1899, 12, 31), Sexo.Hombre);

        var ex = Assert.Throws<DatosPersonalesInvalidosException>(
            () => RequisitosPbu.Verificar(persona, new HistoriaLaboral(), new DateOnly(2026, 1, 1)));

        Assert.Contains("fecha de nacimiento", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(198, 5, 1)] // un año tipeado con un dígito de menos
    [InlineData(1899, 12, 31)]
    [InlineData(2101, 1, 1)]
    public void Calcular_DesdeFueraDeRango_LanzaHistoriaLaboralInvalidaQueIdentificaElPeriodo(int anio, int mes, int dia)
    {
        var periodo = Periodo(new DateOnly(anio, mes, dia), null);

        var ex = Assert.Throws<HistoriaLaboralInvalidaException>(
            () => ComputoDeServicios.Calcular(new HistoriaLaboral(periodo), new DateOnly(2026, 1, 1)));

        Assert.Equal(periodo, ex.Periodo);
        Assert.Contains("fecha desde", ex.Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_DesdeYFechaDeCalculoEnElUltimoDiaAdmitido_CuentaUnDia()
    {
        var resultado = ComputoDeServicios.Calcular(new HistoriaLaboral(Periodo(FechasAdmitidas.Maxima, null)), FechasAdmitidas.Maxima);

        Assert.Equal(1, resultado.Total.DiasCalendario);
    }

    [Fact]
    public void Rango_TextoDelMensaje_CoincideConLasFechasLimite() =>
        Assert.Equal("entre el 01/01/1900 y el 31/12/2100", FechasAdmitidas.Rango);

    // "Hasta" muy lejana no se rechaza: el cómputo la corta en la fecha de cálculo (Ley 24.241, art. 22).
    [Fact]
    public void Calcular_HastaAnio9999_CortaEnLaFechaDeCalculo()
    {
        var resultado = ComputoDeServicios.Calcular(
            new HistoriaLaboral(Periodo(new DateOnly(2016, 1, 1), new DateOnly(9999, 12, 31))), new DateOnly(2025, 12, 31));

        Assert.Equal(120, resultado.Total.TotalMeses);
    }

    // Llamado directo al cómputo: la fecha de cálculo es un parámetro, no un dato del caso; RequisitosPbu la valida antes.
    [Fact]
    public void Calcular_FechaDeCalculoFueraDeRango_LanzaArgumentOutOfRange()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => ComputoDeServicios.Calcular(new HistoriaLaboral(Periodo(new DateOnly(2000, 1, 1), null)), DateOnly.MaxValue));

        Assert.Equal("fechaDeCalculo", ex.ParamName);
    }
}
