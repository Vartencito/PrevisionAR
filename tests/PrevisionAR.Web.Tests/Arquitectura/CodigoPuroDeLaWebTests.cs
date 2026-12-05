namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// ADR 0007: la conversión del archivo de caso es pura (sin disco, JavaScript ni Blazor), para poder probarla
/// y para que la app no deje copias de casos en la PC. Lo mismo vale para el formulario del detalle del beneficio
/// (Detalle/, R007) y para la importación de la historia laboral (Importacion/, issue #55).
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
    public void CodigoPuroDeLaWeb_PatronProhibido_NoAparece(string carpeta, string prohibido)
    {
        var archivos = Directory.GetFiles(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", carpeta), "*.cs");
        Assert.NotEmpty(archivos);

        var infracciones = archivos.Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal)).ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} en: {string.Join(", ", infracciones.Select(Path.GetFileName))}");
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
