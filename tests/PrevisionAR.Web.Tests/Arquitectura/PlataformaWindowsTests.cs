using System.Text.RegularExpressions;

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

    /// <summary>ADR 0028, decisión 4: la única llamada directa a Windows fuera de Lectura/Windows/ es el cuadro de mensaje.</summary>
    [Fact]
    public void LlamadasDirectasAWindows_SoloEnLecturaEInicio()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        string[] permitidas = [Path.Combine(web, "Lectura", "Windows") + Path.DirectorySeparatorChar, Path.Combine(web, "Inicio", "Windows") + Path.DirectorySeparatorChar];

        var infracciones = ArchivosDeCodigo(web)
            .Where(a => !permitidas.Any(c => a.StartsWith(c, StringComparison.Ordinal)))
            .Where(a => File.ReadAllText(a).Contains("DllImport", StringComparison.Ordinal) || File.ReadAllText(a).Contains("LibraryImport", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Llamadas directas a Windows fuera de Lectura/Windows/ e Inicio/Windows/: {string.Join(", ", infracciones)}");
    }

    /// <summary>ADR 0028, decisión 1: la versión del abogado no tiene consola; solo el código de desarrollo la usa.</summary>
    [Fact]
    public void Consola_FueraDeDesarrollo_NoSeUsa()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");

        var infracciones = ArchivosDeCodigo(web)
            .Where(a => Regex.Replace(File.ReadAllText(a), @"#if DEBUG.*?#endif", "", RegexOptions.Singleline).Contains("Console.", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Uso de la consola fuera de #if DEBUG: {string.Join(", ", infracciones)}");
    }

    [Fact]
    public void ProyectoWeb_EnRelease_SinConsolaYConBlazor()
    {
        var contenido = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", "PrevisionAR.Web.csproj"));

        // WinExe haría que no se publique _framework/blazor.web.js: se marca solo el ejecutable (ver el .csproj).
        Assert.DoesNotContain("<OutputType>WinExe</OutputType>", contenido, StringComparison.Ordinal);
        Assert.Matches(@"<Target Name=""ProgramaSinConsola"" AfterTargets=""_GetAppHostCreationConfiguration"" Condition=""'\$\(Configuration\)' == 'Release' and [^""]*RuntimeIdentifier\.StartsWith\('win'\)[^""]*"">\s*<PropertyGroup>\s*<_UseWindowsGraphicalUserInterface>true</_UseWindowsGraphicalUserInterface>", contenido);
    }

    private static IEnumerable<string> ArchivosDeCodigo(string web) =>
        Directory.GetFiles(web, "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(web, "*.razor", SearchOption.AllDirectories))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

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
