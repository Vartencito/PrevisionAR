namespace PrevisionAR.Web.Tests.Chat;

/// <summary>Recálculo de los casos de la base para el chat. Datos ficticios.</summary>
public class CasosParaElChatTests
{
    // Antes, una fecha de cálculo 31/12/9999 con un período sin fecha hasta lanzaba ArgumentOutOfRangeException desde el
    // motor y cortaba la conexión. Ahora el motor la rechaza como dato inválido y el caso figura con su motivo.
    [Fact]
    public void Calcular_FechaDeCalculoAnio9999_FiguraComoNoCalculableYElRestoSigue()
    {
        var extremo = CasosDePrueba.ConSuperposicion("Fecha extrema");
        extremo.FechaDeCalculo = new(9999, 12, 31);

        var casos = CasosDePrueba.Calculados(CasosDePrueba.Activo(1, extremo), CasosDePrueba.Activo(2, CasosDePrueba.SinServicios()));

        Assert.Null(casos[0].Resultado);
        Assert.Equal("La fecha de cálculo tiene que estar entre el 01/01/1900 y el 31/12/2100.", casos[0].ErrorDeCalculo);
        Assert.NotNull(casos[1].Resultado);
    }
}
