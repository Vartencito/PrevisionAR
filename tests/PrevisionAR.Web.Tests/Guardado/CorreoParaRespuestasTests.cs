using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Guardado;

/// <summary>ADR 0018: el correo para responder se recuerda en reportes.json y se olvida si el abogado lo borra.</summary>
public sealed class CorreoParaRespuestasTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "previsionar-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Fact]
    public void Leer_SinArchivo_Nulo()
    {
        Assert.Null(new CorreoParaRespuestas(_carpeta).Leer());
    }

    [Fact]
    public void GuardarYLeer_IdaYVuelta_MismoCorreo()
    {
        new CorreoParaRespuestas(_carpeta).Guardar(" ana.ejemplo@example.com ");

        Assert.Equal("ana.ejemplo@example.com", new CorreoParaRespuestas(_carpeta).Leer());
    }

    [Fact]
    public void Guardar_Vacio_BorraElArchivo()
    {
        var correo = new CorreoParaRespuestas(_carpeta);
        correo.Guardar("ana.ejemplo@example.com");

        correo.Guardar("");

        Assert.False(File.Exists(correo.Ruta));
        Assert.Null(correo.Leer());
    }

    [Fact]
    public void Guardar_VacioSinCarpeta_NoFalla()
    {
        new CorreoParaRespuestas(_carpeta).Guardar(null);

        Assert.False(Directory.Exists(_carpeta));
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("[]")]
    [InlineData("""{"responderA": 3}""")]
    [InlineData("""{"otro": "ana.ejemplo@example.com"}""")]
    public void Leer_ArchivoIlegible_Nulo(string contenido)
    {
        var correo = new CorreoParaRespuestas(_carpeta);
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(correo.Ruta, contenido);

        Assert.Null(correo.Leer());
    }

    [Fact]
    public void Ruta_EnDesarrollo_OtroArchivo()
    {
        Assert.EndsWith(CorreoParaRespuestas.NombreDeDesarrollo, new CorreoParaRespuestas(_carpeta, esDesarrollo: true).Ruta);
        Assert.EndsWith(CorreoParaRespuestas.NombreDelArchivo, new CorreoParaRespuestas(_carpeta).Ruta);
    }
}
