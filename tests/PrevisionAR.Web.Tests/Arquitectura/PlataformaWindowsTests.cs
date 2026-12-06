namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// ADR 0019, decisión 1: la Web compila para Windows por el lector de texto de imágenes, pero las APIs de Windows
/// viven solo en Lectura/Windows/, y el motor y el asistente siguen siendo portables (net10.0).
/// </summary>
public class PlataformaWindowsTests
{
    [Fact]
    public void ApisDeWindows_FueraDeLecturaWindows_NoAparecen()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var carpetaPermitida = Path.Combine(web, "Lectura", "Windows") + Path.DirectorySeparatorChar;

        var infracciones = Directory.GetFiles(web, "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(web, "*.razor", SearchOption.AllDirectories))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(a => !a.StartsWith(carpetaPermitida, StringComparison.Ordinal))
            .Where(a => File.ReadAllLines(a).Any(l => l.TrimStart().StartsWith("using Windows.", StringComparison.Ordinal)
                                                      || l.Contains("global::Windows.", StringComparison.Ordinal)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"APIs de Windows fuera de Lectura/Windows/: {string.Join(", ", infracciones)}");
    }

    [Theory]
    [InlineData("src/PrevisionAR.Motor/PrevisionAR.Motor.csproj")]
    [InlineData("src/PrevisionAR.Asistente/PrevisionAR.Asistente.csproj")]
    [InlineData("tests/PrevisionAR.Motor.Tests/PrevisionAR.Motor.Tests.csproj")]
    [InlineData("tests/PrevisionAR.Asistente.Tests/PrevisionAR.Asistente.Tests.csproj")]
    public void ProyectosPortables_NoCambianElFrameworkComun(string proyecto)
    {
        var contenido = File.ReadAllText(Path.Combine(RaizDelRepositorio(), proyecto));

        Assert.DoesNotContain("<TargetFramework", contenido, StringComparison.Ordinal);
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "PrevisionAR.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró PrevisionAR.slnx.");
    }
}
