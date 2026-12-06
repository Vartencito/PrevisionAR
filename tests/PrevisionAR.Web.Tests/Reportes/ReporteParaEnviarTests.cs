using System.Text.Json;
using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>ADR 0018: lo que viaja al buzón es lo mismo que la vista previa, más el correo para responder si lo hay.</summary>
public class ReporteParaEnviarTests
{
    private static readonly DatosDelReporte Datos = new("0.4.1", new DateTime(2026, 12, 6, 10, 30, 0), "/mis-casos");

    [Fact]
    public void Desde_CorreoArmado_MismoAsuntoYCuerpoQueLaVistaPrevia()
    {
        var correo = CorreoDeReporte.Armar(TipoDeReporte.Problema, "No me avisa con 31/02.", Datos);

        var reporte = ReporteParaEnviar.Desde(correo, "  ana.ejemplo@example.com ");

        Assert.Equal(correo.Asunto, reporte.Asunto);
        Assert.Equal(correo.Cuerpo, reporte.Cuerpo);
        Assert.Equal("ana.ejemplo@example.com", reporte.ResponderA);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Desde_SinCorreo_ResponderANulo(string? correo)
    {
        var reporte = ReporteParaEnviar.Desde(CorreoDeReporte.Armar(TipoDeReporte.Queja, "Texto", Datos), correo);

        Assert.Null(reporte.ResponderA);
    }

    [Fact]
    public void ComoJson_ConCorreo_SoloAsuntoCuerpoYResponderA()
    {
        var reporte = new ReporteParaEnviar("[Previsión AR] Problema – v0.4.1", "Línea 1\nñ & ? # % +", "ana.ejemplo@example.com");

        using var json = JsonDocument.Parse(reporte.ComoJson());

        Assert.Equal(["asunto", "cuerpo", "responderA"], json.RootElement.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(reporte.Asunto, json.RootElement.GetProperty("asunto").GetString());
        Assert.Equal(reporte.Cuerpo, json.RootElement.GetProperty("cuerpo").GetString());
        Assert.Equal(reporte.ResponderA, json.RootElement.GetProperty("responderA").GetString());
    }

    [Fact]
    public void ComoJson_SinCorreo_NoLlevaResponderA()
    {
        using var json = JsonDocument.Parse(new ReporteParaEnviar("[Previsión AR] Sugerencia – v0.4.1", "Texto", null).ComoJson());

        Assert.Equal(["asunto", "cuerpo"], json.RootElement.EnumerateObject().Select(p => p.Name).Order());
    }

    [Fact]
    public void ComoJson_ConRegistros_LlevaNombreYContenidoDeCadaUno()
    {
        var reporte = new ReporteParaEnviar("[Previsión AR] Problema – v0.4.1", "Texto", null)
        {
            Registros = [new RegistroAdjunto("previsionar-2026-12-06.log", "línea 1\nlínea 2")],
        };

        using var json = JsonDocument.Parse(reporte.ComoJson());

        Assert.Equal(["asunto", "cuerpo", "registros"], json.RootElement.EnumerateObject().Select(p => p.Name).Order());
        var registro = Assert.Single(json.RootElement.GetProperty("registros").EnumerateArray());
        Assert.Equal("previsionar-2026-12-06.log", registro.GetProperty("nombre").GetString());
        Assert.Equal("línea 1\nlínea 2", registro.GetProperty("contenido").GetString());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("ana.ejemplo@example.com", "ana.ejemplo@example.com")]
    [InlineData("  estudio+reportes@example.com.ar ", "estudio+reportes@example.com.ar")]
    public void ValidarCorreo_VacioOValido_SinError(string? correo, string? esperado)
    {
        Assert.Null(ReporteParaEnviar.ValidarCorreo(correo, out var limpio));
        Assert.Equal(esperado, limpio);
    }

    [Theory]
    [InlineData("ana")]
    [InlineData("ana@example")]
    [InlineData("ana ejemplo@example.com")]
    [InlineData("ana@@example.com")]
    [InlineData("@example.com")]
    [InlineData("a,b@example.com")]
    [InlineData("ana@example.com;otro@example.com")]
    [InlineData("<ana@example.com>")]
    public void ValidarCorreo_SinFormaDeCorreo_Error(string correo)
    {
        Assert.NotNull(ReporteParaEnviar.ValidarCorreo(correo, out var limpio));
        Assert.Null(limpio);
    }

    [Fact]
    public void ValidarCorreo_JustoElMaximo_Valido()
    {
        var correo = new string('a', ReporteParaEnviar.LargoMaximoDelCorreo - "@example.com".Length) + "@example.com";

        Assert.Null(ReporteParaEnviar.ValidarCorreo(correo, out var limpio));
        Assert.Equal(correo, limpio);
    }

    [Fact]
    public void Desde_CorreoInvalido_Excepcion()
    {
        var correo = CorreoDeReporte.Armar(TipoDeReporte.Problema, "Texto", Datos);

        Assert.Throws<ArgumentException>(() => ReporteParaEnviar.Desde(correo, "no es un correo"));
    }

    [Fact]
    public void ValidarCorreo_MasLargoQueElMaximo_Error()
    {
        var largo = new string('a', ReporteParaEnviar.LargoMaximoDelCorreo) + "@example.com";

        Assert.NotNull(ReporteParaEnviar.ValidarCorreo(largo, out _));
    }
}
