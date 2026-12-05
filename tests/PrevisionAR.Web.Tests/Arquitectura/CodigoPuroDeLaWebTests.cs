namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// ADR 0007: la conversión del archivo de caso es pura (sin disco, JavaScript ni Blazor), para poder probarla
/// y para que la app no deje copias de casos en la PC. Lo mismo vale para el formulario del detalle del beneficio
/// (Detalle/, R007) y para la importación de la historia laboral (Importacion/, issue #55).
/// ADR 0012: la base SQLite vive solo en Guardado/, que tampoco usa Blazor ni JavaScript (se prueba sin pantalla).
/// </summary>
public class CodigoPuroDeLaWebTests
{
    [Theory]
    [InlineData("Casos", "File.")]
    [InlineData("Casos", "Directory.")]
    [InlineData("Casos", "IJSRuntime")]
    [InlineData("Casos", "Microsoft.AspNetCore")]
    [InlineData("Detalle", "File.")]
    [InlineData("Detalle", "Directory.")]
    [InlineData("Detalle", "IJSRuntime")]
    [InlineData("Detalle", "Microsoft.AspNetCore")]
    [InlineData("Importacion", "File.")]
    [InlineData("Importacion", "Directory.")]
    [InlineData("Importacion", "IJSRuntime")]
    [InlineData("Importacion", "Microsoft.AspNetCore")]
    [InlineData("Casos", "Sqlite")]
    [InlineData("Detalle", "Sqlite")]
    [InlineData("Importacion", "Sqlite")]
    [InlineData("Guardado", "IJSRuntime")]
    [InlineData("Guardado", "Microsoft.AspNetCore")]
    public void CodigoPuroDeLaWeb_PatronProhibido_NoAparece(string carpeta, string prohibido)
    {
        var archivos = Directory.GetFiles(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", carpeta), "*.cs");
        Assert.NotEmpty(archivos);

        var infracciones = archivos.Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal)).ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} en: {string.Join(", ", infracciones.Select(Path.GetFileName))}");
    }

    [Fact]
    public void Sqlite_FueraDeGuardado_NoAparece()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var guardado = Path.Combine(web, "Guardado") + Path.DirectorySeparatorChar;
        var archivos = Directory.EnumerateFiles(web, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".cs", StringComparison.Ordinal) || a.EndsWith(".razor", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.StartsWith(guardado, StringComparison.Ordinal));

        var infracciones = archivos.Select(a => (Archivo: a, Texto: File.ReadAllText(a)))
            .Where(x => x.Texto.Contains("Microsoft.Data.Sqlite", StringComparison.Ordinal) || x.Texto.Contains("SqliteConnection", StringComparison.Ordinal))
            .Select(x => x.Archivo)
            .ToList();

        Assert.True(infracciones.Count == 0, $"SQLite fuera de Guardado/: {string.Join(", ", infracciones.Select(Path.GetFileName))}");
    }

    /// <summary>
    /// CLAUDE.md: Guardado/ es lo único que escribe en disco. Fuera de esa carpeta no se usan File, Directory ni
    /// FileStream (los archivos que sube el abogado se leen como flujo, <c>e.File.OpenReadStream</c>, que no es disco).
    /// </summary>
    [Fact]
    public void AccesoADisco_FueraDeGuardado_NoAparece()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var guardado = Path.Combine(web, "Guardado") + Path.DirectorySeparatorChar;
        var accesoADisco = new System.Text.RegularExpressions.Regex(@"(?<![.\w])(File|Directory|FileStream|FileInfo|DirectoryInfo)\b\s*[.(]");
        var infracciones = Directory.EnumerateFiles(web, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".cs", StringComparison.Ordinal) || a.EndsWith(".razor", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.StartsWith(guardado, StringComparison.Ordinal))
            .Where(a => accesoADisco.IsMatch(File.ReadAllText(a)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Acceso a disco fuera de Guardado/: {string.Join(", ", infracciones)}");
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
