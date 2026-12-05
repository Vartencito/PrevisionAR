using PrevisionAR.Web.Chat;
using Xunit;

namespace PrevisionAR.Web.Tests.Chat;

public class PresentacionDelChatTests
{
    private static readonly Dictionary<string, string> Alias = new(StringComparer.Ordinal)
    {
        ["C12"] = "carpeta 123",
        ["C7"] = string.Empty,
        ["Actual"] = "En pantalla",
    };

    [Fact]
    public void Segmentos_AliasConocidos_EnlaceYReferencia()
    {
        var segmentos = PresentacionDelChat.Segmentos("C12 cumple; C7 no (R002).", Alias);

        Assert.Equal(
            [
                new SegmentoDeRespuesta("C12", true, "carpeta 123", "/?caso=12"),
                new SegmentoDeRespuesta(" cumple; ", false, null, null),
                new SegmentoDeRespuesta("C7", true, null, "/?caso=7"),
                new SegmentoDeRespuesta(" no (R002).", false, null, null),
            ],
            segmentos);
    }

    [Fact]
    public void Segmentos_CasoSinGuardar_SinEnlace()
    {
        var segmentos = PresentacionDelChat.Segmentos("Actual tiene superposiciones.", Alias);

        Assert.Equal(new SegmentoDeRespuesta("Actual", true, "En pantalla", null), segmentos[0]);
    }

    [Theory]
    [InlineData("C99 no está en la tabla.")]
    [InlineData("C120 y AC12 no son alias.")]
    [InlineData("La situación actual del caso.")]
    [InlineData("")]
    public void Segmentos_SinAliasDeLaTabla_TextoTalCual(string texto)
    {
        var segmentos = PresentacionDelChat.Segmentos(texto, Alias);

        Assert.All(segmentos, s => Assert.False(s.EsAlias));
        Assert.Equal(texto, string.Concat(segmentos.Select(s => s.Texto)));
    }

    [Fact]
    public void Segmentos_TablaSinCasoActual_ActualQuedaComoTexto()
    {
        var segmentos = PresentacionDelChat.Segmentos("Actual y C12.", new Dictionary<string, string>(StringComparer.Ordinal) { ["C12"] = "carpeta 123" });

        Assert.False(segmentos[0].EsAlias);
        Assert.StartsWith("Actual", segmentos[0].Texto, StringComparison.Ordinal);
        Assert.True(segmentos[1].EsAlias);
    }

    [Fact]
    public void Segmentos_CualquierTexto_NoPierdeNiAgregaCaracteres()
    {
        const string texto = "Según C12, el caso Actual\ny C7: (C12).";

        Assert.Equal(texto, string.Concat(PresentacionDelChat.Segmentos(texto, Alias).Select(s => s.Texto)));
    }

    [Fact]
    public void SeUso_VariasPartes_ListaConY()
    {
        Assert.Equal(
            "Se usó: detalle de C12, índice de 42 casos y resumen de 30 de 41 casos.",
            PresentacionDelChat.SeUso(["Detalle de C12", "Índice de 42 casos", "Resumen de 30 de 41 casos"]));
    }

    [Fact]
    public void SeUso_UnaParte_SinY()
    {
        Assert.Equal("Se usó: detalle de Actual.", PresentacionDelChat.SeUso(["Detalle de Actual"]));
    }

    [Fact]
    public void SeUso_Nada_LoDice()
    {
        Assert.StartsWith("Se usó: ningún caso", PresentacionDelChat.SeUso([]), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(7.9, "0:07")]
    [InlineData(102, "1:42")]
    [InlineData(-3, "0:00")]
    public void TiempoTranscurrido_Segundos_MinutosYSegundos(double segundos, string esperado)
    {
        Assert.Equal(esperado, PresentacionDelChat.TiempoTranscurrido(TimeSpan.FromSeconds(segundos)));
    }

    [Fact]
    public void PieDeRespuesta_ConModelo_LoNombraYAclaraQueNoEsCriterio()
    {
        var pie = PresentacionDelChat.PieDeRespuesta("llama3.2:3b");

        Assert.StartsWith("Respuesta de IA (llama3.2:3b).", pie, StringComparison.Ordinal);
        Assert.Contains("No es un criterio jurídico.", pie, StringComparison.Ordinal);
    }

    /// <summary>El atajo no puede habilitar números en el control: la pregunta forma parte de lo que se acepta.</summary>
    [Fact]
    public void ExplicarEsteInforme_TextoDelAtajo_NoTieneCifras()
    {
        Assert.DoesNotContain(PresentacionDelChat.ExplicarEsteInforme, char.IsDigit);
    }
}
