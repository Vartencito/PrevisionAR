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
        Assert.Equal(["372 meses"], control.NoEncontrados);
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
        Assert.Equal(["30 meses"], control.NoEncontrados);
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
    public void Controlar_AliasQueEstaEnLosHechos_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("El caso [C12] cumple (R002).", Enviado).Aprobada);

    [Fact]
    public void Controlar_AliasQueNoEstaEnLosHechos_Descartada() =>
        Assert.Equal(["C99", "E3"], ControlDeLaRespuesta.Controlar("El caso [C99] y el empleador E3.", Enviado).NoEncontrados);

    // Revisión del PR 2: caminos por los que un dato inventado pasaba el control.
    [Fact]
    public void Controlar_NormaQueSoloEstaEnLaPregunta_Descartada()
    {
        var control = ControlDeLaRespuesta.Controlar("Sí, le aplica la Ley 27.705 y la R004.", Enviado, "¿Le aplica la Ley 27.705 o la R004?");

        Assert.Equal(["R004", "Ley 27.705"], control.NoEncontrados);
    }

    [Fact]
    public void Controlar_CantidadQueSoloEstaEnLaPregunta_Descartada()
    {
        // El modelo no puede confirmar un número que propuso el abogado.
        var control = ControlDeLaRespuesta.Controlar("Sí, tiene 30 años de servicios (R001).", Enviado, "¿Tiene 30 años de servicios?");

        Assert.Equal(["30 años"], control.NoEncontrados);
    }

    [Fact]
    public void Controlar_FechaQueSoloEstaEnLaPregunta_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("El programa no calculó nada al 01/01/2030.", Enviado, "¿Y al 01/01/2030?").Aprobada);

    [Theory]
    [InlineData("Aplica la ley bases.", "ley bases")]
    [InlineData("Aplica la LEY BASES.", "LEY BASES")]
    public void Controlar_LeyConNombreEnMinusculaOMayuscula_Descartada(string respuesta, string noEncontrado) =>
        Assert.Contains(noEncontrado, ControlDeLaRespuesta.Controlar(respuesta, Enviado).NoEncontrados);

    [Fact]
    public void Controlar_LeyConAdjetivoComun_NoEsUnaNorma() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Según la ley vigente, cumple (R002).", Enviado).Aprobada);

    [Theory]
    [InlineData("Tiene 36.5 años de servicios.", "36.5 años")]
    [InlineData("Un 36.5 por ciento.", "36.5")]
    [InlineData("Tiene 443meses.", "443meses")]
    [InlineData("Según el artículo 47º de la Ley 24.241.", "artículo 47")]
    [InlineData("Lo dice R0045.", "R0045")]
    [InlineData("Lo dice R04.", "R04")]
    [InlineData("Según la regla R 004.", "R 004")]
    [InlineData("Según R-004.", "R-004")]
    [InlineData("Nació el 4-5-1960.", "4-5-1960")]
    [InlineData("Nació el 11.05.1990.", "11.05.1990")]
    [InlineData("Nació el 5 de noviembre de 1990.", "5 de noviembre de 1990")]
    [InlineData("Ver el Decreto 460/2016.", "Decreto 460/2016")]
    [InlineData("Según la Resolución 123/2020.", "Resolución 123/2020")]
    [InlineData("Por el DNU 70/2023.", "DNU 70/2023")]
    [InlineData("Puede entrar en la ley de moratoria.", "ley de moratoria")]
    [InlineData("Según la Ley Bases.", "Ley Bases")]
    [InlineData("Le faltan 5 años.", "5 años")]
    [InlineData("Le faltan\n15. Por eso no cumple.", "15")]
    [InlineData("Faltan -36 meses.", "-36 meses")]
    [InlineData("Cobraría un millón de pesos.", "un millón de pesos")]
    [InlineData("En dos semanas.", "dos semanas")]
    public void Controlar_DatoInventadoDisfrazado_Descartado(string respuesta, string noEncontrado)
    {
        var control = ControlDeLaRespuesta.Controlar(respuesta, Enviado);

        Assert.False(control.Aprobada);
        Assert.Contains(noEncontrado, control.NoEncontrados);
    }

    [Theory]
    [InlineData("Ver el Decreto 460/99.", "Ver el Decreto 460/1999.")]
    [InlineData("La ley número 24.241.", "Ley 24241")]
    [InlineData("Ley Nro. 24.241.", "Ley 24241")]
    [InlineData("LEY 24.241.", "Ley 24241")]
    [InlineData("Arts. 19 y 20.", "art. 19 y art. 20")]
    [InlineData("El 24.241 dice eso.", "Ley 24.241")]
    [InlineData("Desde 03/1988.", "01/03/1988")]
    [InlineData("Desde marzo de 1988.", "01/03/1988")]
    [InlineData("Desde el 1 de marzo de 1988.", "01/03/1988")]
    [InlineData("Trabajó 1988-1994.", "01/03/1988 a 30/06/1994")]
    [InlineData("Del 01/03/1988-30/06/1994.", "01/03/1988 a 30/06/1994")]
    [InlineData("Un 40 %.", "40 por ciento")]
    [InlineData("Ley N° 24.241, art. 19.", "Ley 24.241, art. 19.")]
    public void Controlar_DatoDeLosHechosEscritoDistinto_Aprobada(string respuesta, string hechos) =>
        Assert.True(ControlDeLaRespuesta.Controlar(respuesta, hechos).Aprobada, string.Join(", ", ControlDeLaRespuesta.Controlar(respuesta, hechos).NoEncontrados));

    [Fact]
    public void Controlar_ListaQueEmpiezaEnUnoYSigue_SeIgnoraLaNumeracion() =>
        Assert.True(ControlDeLaRespuesta.Controlar("1. Cumple la edad.\n2. Cumple los servicios.\n3. Sin superposiciones.", Enviado).Aprobada);

    [Fact]
    public void Controlar_NumeroRepetido_SeListaUnaVez() =>
        Assert.Equal(["99"], ControlDeLaRespuesta.Controlar("99 y otra vez 99.", Enviado).NoEncontrados);

    [Fact]
    public void Controlar_AnioDeLaPregunta_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("Usted preguntó por 2030.", Enviado, "¿Y en 2030?").Aprobada);

    [Fact]
    public void Controlar_RespuestaSinNumerosNiNormas_Aprobada() =>
        Assert.True(ControlDeLaRespuesta.Controlar("No figura en los datos del programa.", Enviado).Aprobada);
}
