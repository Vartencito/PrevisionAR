using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Proveedores;

/// <summary>ADR 0014: solo 127.0.0.1, ::1 y localhost son de esta PC; todo lo demás es externo.</summary>
public class DireccionesLocalesTests
{
    [Theory]
    [InlineData("http://127.0.0.1:11434/v1")]
    [InlineData("http://[::1]:11434/v1")]
    [InlineData("http://localhost:11434/v1")]
    [InlineData("http://LOCALHOST:1234/v1")]
    [InlineData("https://127.0.0.1/v1")]
    public void EsLocal_DireccionDeEstaPc_Verdadero(string direccion) =>
        Assert.True(DireccionesLocales.EsLocal(new Uri(direccion)));

    [Theory]
    [InlineData("http://192.168.0.10:11434/v1")]
    [InlineData("http://10.0.0.5:11434/v1")]
    [InlineData("https://api.ejemplo.com/v1")]
    [InlineData("http://127.0.0.1.ejemplo.com/v1")]
    [InlineData("http://localhost.ejemplo.com/v1")]
    [InlineData("http://127.0.0.2:11434/v1")]
    [InlineData("http://0.0.0.0:11434/v1")]
    [InlineData("http://[fe80::1]:11434/v1")]
    [InlineData("http://[::ffff:127.0.0.1]:11434/v1")]
    [InlineData("ftp://localhost/v1")]
    public void EsLocal_DireccionDeOtraPc_Falso(string direccion) =>
        Assert.False(DireccionesLocales.EsLocal(new Uri(direccion)));

    [Fact]
    public void EsLocal_DireccionRelativa_Falso() =>
        Assert.False(DireccionesLocales.EsLocal(new Uri("/v1", UriKind.Relative)));
}
