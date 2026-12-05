using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>Textos de "Mis casos" y de la papelera. Datos ficticios.</summary>
public class TextosDeCasosTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static CasoGuardado Caso(string referencia, DateTimeOffset? borrado = null) => new(1, referencia, Fecha, Fecha, borrado);

    [Fact]
    public void Nombre_SinReferencia_DiceCuandoSeCreo()
    {
        Assert.StartsWith("(sin referencia) – creado el ", TextosDeCasos.Nombre(Caso("  ")), StringComparison.Ordinal);
    }

    [Fact]
    public void Nombre_ConReferencia_LaDevuelve()
    {
        Assert.Equal("Carpeta ficticia", TextosDeCasos.Nombre(Caso("Carpeta ficticia")));
    }

    [Theory]
    [InlineData("perez")]
    [InlineData("PÉREZ")]
    [InlineData(" carpeta ")]
    [InlineData("")]
    public void Coincide_SinDistinguirMayusculasNiAcentos_Encuentra(string busqueda)
    {
        Assert.True(TextosDeCasos.Coincide(Caso("Carpeta Pérez (ficticia)"), busqueda));
    }

    [Fact]
    public void Coincide_OtraReferencia_NoEncuentra()
    {
        Assert.False(TextosDeCasos.Coincide(Caso("Carpeta Pérez (ficticia)"), "gomez"));
    }

    [Fact]
    public void DiaDeEliminacion_CasoEnLaPapelera_Es30DiasDespues()
    {
        Assert.Equal(TextosDeCasos.Dia(Fecha.AddDays(30)), TextosDeCasos.DiaDeEliminacion(Caso("x", Fecha)));
    }
}
