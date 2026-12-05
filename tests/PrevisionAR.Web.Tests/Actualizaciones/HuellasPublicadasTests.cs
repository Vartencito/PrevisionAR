using PrevisionAR.Web.Actualizaciones;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>Lectura de SHA256SUMS.txt (ADR 0015, decisión 5): ante cualquier duda, sin huella y no se instala.</summary>
public class HuellasPublicadasTests
{
    private const string HuellaA = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string HuellaB = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";
    private const string Instalador = "PrevisionAR-v0.4.1-instalador-windows.exe";

    [Theory]
    [InlineData($"{HuellaB}  PrevisionAR-v0.4.1-windows.zip\n{HuellaA}  {Instalador}\n")]
    [InlineData($"{HuellaB}  PrevisionAR-v0.4.1-windows.zip\r\n{HuellaA} *{Instalador}\r\n")]
    public void HuellaDe_FormatoDeSha256sum_DevuelveLaDelArchivo(string contenido)
    {
        Assert.Equal(HuellaA, HuellasPublicadas.HuellaDe(contenido, Instalador));
    }

    [Fact]
    public void HuellaDe_HuellaEnMayusculas_LaDevuelveEnMinusculas()
    {
        Assert.Equal(HuellaA, HuellasPublicadas.HuellaDe($"{HuellaA.ToUpperInvariant()}  {Instalador}", Instalador));
    }

    [Theory]
    [InlineData($"{HuellaB}  PrevisionAR-v0.4.1-windows.zip")] // nombre parecido, no el mismo
    [InlineData($"{HuellaA}  {Instalador}\n{HuellaB}  {Instalador}")] // repetido
    [InlineData($"0123456789abcdef  {Instalador}")] // largo incorrecto
    [InlineData($"0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdeg  {Instalador}")] // no hexadecimal
    [InlineData("")]
    public void HuellaDe_SinUnaLineaValida_DevuelveNull(string contenido)
    {
        Assert.Null(HuellasPublicadas.HuellaDe(contenido, Instalador));
    }
}
