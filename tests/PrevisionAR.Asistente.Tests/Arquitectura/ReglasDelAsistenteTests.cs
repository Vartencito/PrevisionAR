using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Arquitectura;

/// <summary>
/// ADR 0014 y 0017: el Asistente no ve el motor ni la base de casos (regla 5 de CLAUDE.md), tiene un único lugar con
/// red y no toca disco, procesos ni reloj.
/// </summary>
public class ReglasDelAsistenteTests
{
    [Fact]
    public void ProyectoDelAsistente_SinReferenciasAProyectos()
    {
        // Se mira el .csproj porque una referencia que no se usa no aparece en el ensamblado.
        var csproj = File.ReadAllText(Repositorio.Ruta("src", "PrevisionAR.Asistente", "PrevisionAR.Asistente.csproj"));

        Assert.DoesNotContain("ProjectReference", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("PackageReference", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public void EnsambladoDelAsistente_NoReferenciaOtrosProyectos()
    {
        var propios = typeof(IProveedorDeIA).Assembly.GetReferencedAssemblies()
            .Select(r => r.Name ?? string.Empty)
            .Where(n => n.StartsWith("PrevisionAR", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(propios);
    }

    [Theory]
    [InlineData("HttpClient")]
    [InlineData("HttpRequestMessage")]
    [InlineData("HttpMessageHandler")]
    [InlineData("System.Net.Http")]
    [InlineData("WebClient")]
    [InlineData("Socket")]
    [InlineData("TcpClient")]
    public void Red_FueraDelProveedor_NoAparece(string prohibido)
    {
        var infracciones = Repositorio.ArchivosDelAsistente()
            .Where(a => Path.GetFileName(a) != "ProveedorCompatibleConOpenAI.cs")
            .Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} fuera de ProveedorCompatibleConOpenAI.cs: {string.Join(", ", infracciones)}");
    }

    [Theory]
    [InlineData("File.")]
    [InlineData("Directory.")]
    [InlineData("FileStream")]
    [InlineData("Process")]
    [InlineData("DateTime.Now")]
    [InlineData("DateTime.UtcNow")]
    [InlineData("Environment.")]
    public void Asistente_DiscoProcesosNiReloj_NoAparecen(string prohibido)
    {
        var archivos = Repositorio.ArchivosDelAsistente().ToList();
        Assert.NotEmpty(archivos);

        var infracciones = archivos
            .Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} en: {string.Join(", ", infracciones)}");
    }
}
