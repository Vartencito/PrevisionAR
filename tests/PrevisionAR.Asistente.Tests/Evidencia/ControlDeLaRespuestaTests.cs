using PrevisionAR.Asistente.Evidencia;

namespace PrevisionAR.Asistente.Tests.Evidencia;

/// <summary>ADR 0017, decisión 1 y 7: cada número y cada norma de la respuesta tiene que figurar en lo enviado.</summary>
public class ControlDeLaRespuestaTests
{
    private const string Enviado = """
        [C12] Caso "carpeta 123" — fecha de cálculo 05/12/2026
        Períodos: Empresa A (ficticia), 01/03/1988 a 30/06/1994, con aportes.
        - R001 Servicios con aportes: 36 años, 7 meses, 1 día (439 meses completos).
        - R002 Edad cumplida 750 meses; requerida 720 meses: cumple. Servicios 439 de 360 meses: cumple. Ley 24.241, art. 19.
        - Haber de referencia $ 1.234,50.
        """;

    [Fact]
    public void Controlar_SoloNumerosDelContexto_Aprobada()
    {
        var control = ControlDeLaRespuesta.Controlar("El caso [C12] tiene 36 años, 7 meses y 1 día de servicios (R001): 439 de 360 meses, cumple (R002).", Enviado);

        Assert.True(control.Aprobada, string.Join(", ", control.NoEncontrados));
        Assert.Empty(control.NoEncontrados);
    }

    [Fact]
    public void Controlar_NumeroAusente_DescartadaYListado()
    {
        var control = ControlDeLaRespuesta.Controlar("Le faltan 372 meses.", Enviado);

        Assert.False(control.Aprobada);
        Assert.Equal(["372"], control.NoEncontrados);
    }

    [Theory]
    [InlineData("Según la Ley 24241.")]
    [InlineData("Según la ley N° 24.241.")]
    [InlineData("Según el artículo 19.")]
    public void Controlar_NormaDelContextoEscritaDistinto_Aprobada(string respuesta) =>
        Assert.True(ControlDeLaRespuesta.Controlar(respuesta, Enviado).Aprobada);

    [Theory]
    [InlineData("Puede aplicar la Ley 27.705.", "Ley 27.705")]
    [InlineData("Lo dice R004.", "R004")]
    [InlineData("Ver el Decreto 460/99.", "Decreto 460/99")]
    [InlineData("Según el art. 20.", "art. 20")]
    public void Controlar_NormaAusente_Descartada(string respuesta, string noEncontrada)
    {
        var control = ControlDeLaRespuesta.Controlar(respuesta, Enviado);

        Assert.False(control.Aprobada);
        Assert.Equal([noEncontrada], control.NoEncontrados);
    }

    [Fact]
    public void Controlar_MilesConPuntoContraSinPunto_Aprobada()
    {
        Assert.True(ControlDeLaRespuesta.Controlar("El haber es de 1234,50 pesos.", Enviado).Aprobada);
        Assert.True(ControlDeLaRespuesta.Controlar("Ley 24.241", "Ley 24241").Aprobada);
    }

    [Fact]
    public void Controlar_FechaSinCeroAdelante_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Se calculó al 5/12/2026.", Enviado).Aprobada);

    [Fact]
    public void Controlar_FechaQueNoEsta_Descartada() =>
        Assert.False(ControlDeLaRespuesta.Controlar("Se calculó al 06/12/2026.", Enviado).Aprobada);

    [Fact]
    public void Controlar_AnioSueltoDeUnaFechaDelContexto_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Trabajó desde 1988 hasta 1994.", Enviado).Aprobada);

    [Fact]
    public void Controlar_DiaSueltoDeUnaFecha_Descartada()
    {
        // "30" solo figura como día de 30/06/1994: no es un dato que el programa haya dado suelto.
        var control = ControlDeLaRespuesta.Controlar("Le faltan 30 meses.", Enviado);

        Assert.False(control.Aprobada);
        Assert.Equal(["30"], control.NoEncontrados);
    }

    [Fact]
    public void Controlar_NumeroEnPalabrasConUnidadQueNoEsta_Descartada()
    {
        var control = ControlDeLaRespuesta.Controlar("Le faltan dos años.", Enviado);

        Assert.False(control.Aprobada);
        Assert.Equal(["dos años"], control.NoEncontrados);
    }

    [Theory]
    [InlineData("Tiene treinta y seis años de servicios.")]
    [InlineData("Suma siete meses más.")]
    [InlineData("Un día.")]
    public void Controlar_NumeroEnPalabrasConUnidadQueEsta_Aprobada(string respuesta) =>
        Assert.True(ControlDeLaRespuesta.Controlar(respuesta, Enviado).Aprobada);

    [Fact]
    public void Controlar_NumeroEnPalabrasSinUnidad_NoSeControla() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Hay dos casos con superposiciones.", Enviado).Aprobada);

    [Fact]
    public void Controlar_MilesEnPalabrasConPesos_SeControla()
    {
        var control = ControlDeLaRespuesta.Controlar("Cobraría diez mil pesos.", Enviado);

        Assert.Equal(["diez mil pesos"], control.NoEncontrados);
    }

    [Fact]
    public void Controlar_NumerosDeLista_SeIgnoran() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Resumen:\n1. Cumple la edad (R002).\n2) Cumple los servicios.\n  3. Sin superposiciones.", Enviado).Aprobada);

    [Fact]
    public void Controlar_AliasDeCasosYEmpleadores_NoSonNumeros() =>
        Assert.True(ControlDeLaRespuesta.Controlar("El caso [C12] y el empleador E3 (C7).", Enviado).Aprobada);

    [Fact]
    public void Controlar_NumeroRepetido_SeListaUnaVez() =>
        Assert.Equal(["99"], ControlDeLaRespuesta.Controlar("99 y otra vez 99.", Enviado).NoEncontrados);

    [Fact]
    public void Controlar_NumeroDeLaPregunta_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Usted preguntó por 2030.", "¿Y en 2030?").Aprobada);

    [Fact]
    public void Controlar_RespuestaSinNumerosNiNormas_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("No figura en los datos del programa.", Enviado).Aprobada);
}
