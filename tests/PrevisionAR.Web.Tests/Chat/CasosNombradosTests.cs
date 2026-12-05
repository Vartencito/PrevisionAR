using PrevisionAR.Web.Chat;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>ADR 0017, decisión 2: casos nombrados en la pregunta, sin IA.</summary>
public class CasosNombradosTests
{
    private static readonly IReadOnlyList<CasoParaElChat> Casos = CasosDePrueba.Calculados(
        CasosDePrueba.Activo(1, CasosDePrueba.SinServicios("Pérez")),
        CasosDePrueba.Activo(2, CasosDePrueba.SinServicios("Ana")),
        CasosDePrueba.Activo(3, CasosDePrueba.SinServicios("Carpeta  González, Juana")),
        CasosDePrueba.Activo(7, CasosDePrueba.SinServicios("Otro")));

    [Theory]
    [InlineData("¿qué pasa con Perez?", new long[] { 1 })]
    [InlineData("¿Y PÉREZ?", new long[] { 1 })]
    [InlineData("¿Y el c7?", new long[] { 7 })]
    [InlineData("Compará C7 con Pérez", new long[] { 7, 1 })]
    [InlineData("carpeta gonzalez juana", new long[] { 3 })]
    [InlineData("¿Qué dice Ana?", new long[0])]
    [InlineData("¿Perezoso?", new long[0])]
    [InlineData("¿C77?", new long[0])]
    [InlineData("¿Qué casos cumplen?", new long[0])]
    public void Buscar_Pregunta_CasosEnOrdenDeAparicion(string pregunta, long[] esperados) =>
        Assert.Equal(esperados, CasosNombrados.Buscar(pregunta, Casos));
}
