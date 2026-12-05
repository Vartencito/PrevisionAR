using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Chat;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>ADR 0017, decisión 4: lo que se ve según el estado del modelo local.</summary>
public class TextosDelAsistenteTests
{
    [Fact]
    public void Estado_SinServidor_NoSeEncontroUnModelo() =>
        Assert.Equal("No se encontró un modelo de IA en esta PC.", TextosDelAsistente.Estado(new EstadoDelProveedor.SinServidor("x")));

    [Fact]
    public void Estado_FaltaElModelo_DiceComoDescargarloYLosInstalados()
    {
        var texto = TextosDelAsistente.Estado(new EstadoDelProveedor.FaltaElModelo("llama3.2:3b", ["qwen2.5:3b"]));

        Assert.Contains("ollama pull llama3.2:3b", texto, StringComparison.Ordinal);
        Assert.Contains("qwen2.5:3b", texto, StringComparison.Ordinal);
    }

    [Fact]
    public void PasosDeInstalacion_DicenElModelo() =>
        Assert.Contains(TextosDelAsistente.PasosDeInstalacion("llama3.2:3b"), p => p.Contains("ollama pull llama3.2:3b", StringComparison.Ordinal));

    [Theory]
    [InlineData("http://127.0.0.1:11434/v1", "Local: los datos no salen de esta PC.")]
    [InlineData("http://192.168.0.10:11434/v1", "Externa: todavía no habilitada. El programa no envía nada a esta dirección.")]
    public void TipoDeDireccion_SegunLaDireccion(string direccion, string esperado) =>
        Assert.Equal(esperado, TextosDelAsistente.TipoDeDireccion(new Uri(direccion)));
}
