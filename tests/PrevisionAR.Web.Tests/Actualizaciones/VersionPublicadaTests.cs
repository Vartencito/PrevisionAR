using PrevisionAR.Web.Actualizaciones;

namespace PrevisionAR.Web.Tests.Actualizaciones;

/// <summary>ADR 0015, decisión 3: solo versiones "vX.Y.Z"; los sufijos y las versiones de prueba no se distribuyen.</summary>
public class VersionPublicadaTests
{
    [Theory]
    [InlineData("v0.4.0", 0, 4, 0)]
    [InlineData("0.4.0", 0, 4, 0)]
    [InlineData("v1.10.200", 1, 10, 200)]
    public void TryLeer_VersionPublicada_LaLee(string texto, int mayor, int menor, int parche)
    {
        Assert.True(VersionPublicada.TryLeer(texto, out var version));
        Assert.Equal(new VersionPublicada(mayor, menor, parche), version);
    }

    [Theory]
    [InlineData("v0.4.0-rc.1")]
    [InlineData("v0.4")]
    [InlineData("v0.4.0.1")]
    [InlineData("0.0.0-prueba.12")]
    [InlineData("desconocida")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData(" v0.4.0")]
    [InlineData("V0.4.0")]
    [InlineData("v0.4.0\n")]
    [InlineData("v0.٤.0")]
    public void TryLeer_OtraForma_NoEsUnaVersionPublicada(string? texto)
    {
        Assert.False(VersionPublicada.TryLeer(texto, out _));
    }

    [Theory]
    [InlineData("0.10.0", "0.9.9")]
    [InlineData("1.0.0", "0.99.99")]
    [InlineData("0.4.1", "0.4.0")]
    public void Comparar_PorNumeros_LaPrimeraEsMayor(string mayor, string menor)
    {
        VersionPublicada.TryLeer(mayor, out var a);
        VersionPublicada.TryLeer(menor, out var b);

        Assert.True(a > b);
        Assert.False(b > a);
    }

    [Fact]
    public void Comparar_Iguales_NingunaEsMayor()
    {
        var a = new VersionPublicada(0, 4, 0);

        Assert.False(a > new VersionPublicada(0, 4, 0));
        Assert.Equal("v0.4.0", a.Etiqueta);
    }
}
