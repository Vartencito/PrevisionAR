using System.Text.RegularExpressions;

namespace PrevisionAR.Motor.Tests.Arquitectura;

/// <summary>
/// La documentación que leen las sesiones de IA sin memoria no puede quedar atrás del repositorio (auditoría del
/// proceso, issue #190): cada ficha está en la lista de docs/vision.md, cada carpeta de la Web y cada comando están en
/// CLAUDE.md, y el registro de casos dorados está ordenado y apunta a tests que existen.
/// </summary>
public class DocumentacionAlDiaTests
{
    private static string Leer(params string[] ruta) => File.ReadAllText(Repositorio.Ruta(ruta));

    public static TheoryData<string> Fichas()
    {
        var datos = new TheoryData<string>();
        foreach (var archivo in Directory.EnumerateFiles(Repositorio.Ruta("docs", "normativa"), "R*.md").Select(Path.GetFileName).Order())
        {
            if (Regex.Match(archivo!, @"^(R\d{3})-") is { Success: true } m)
            {
                datos.Add(m.Groups[1].Value);
            }
        }

        return datos;
    }

    [Theory]
    [MemberData(nameof(Fichas))]
    public void Vision_CadaFicha_EstaEnLaLista(string codigo)
    {
        Assert.Matches(new Regex($@"^\s*- \[[ x]\] {codigo} — ", RegexOptions.Multiline), Leer("docs", "vision.md"));
    }

    public static TheoryData<string> CarpetasDeLaWeb()
    {
        var datos = new TheoryData<string>();
        var omitidas = new[] { "bin", "obj", "Properties", "wwwroot" };
        foreach (var carpeta in Directory.EnumerateDirectories(Repositorio.Ruta("src", "PrevisionAR.Web")).Select(Path.GetFileName).Order())
        {
            if (!omitidas.Contains(carpeta))
            {
                datos.Add(carpeta!);
            }
        }

        return datos;
    }

    [Theory]
    [MemberData(nameof(CarpetasDeLaWeb))]
    public void ClaudeMd_CadaCarpetaDeLaWeb_EstaEnLaEstructura(string carpeta)
    {
        Assert.Matches(new Regex($@"^\s+{Regex.Escape(carpeta)}/\s", RegexOptions.Multiline), Leer("CLAUDE.md"));
    }

    public static TheoryData<string> Comandos()
    {
        var datos = new TheoryData<string>();
        foreach (var archivo in Directory.EnumerateFiles(Repositorio.Ruta(".claude", "commands"), "*.md").Order())
        {
            datos.Add(Path.GetFileNameWithoutExtension(archivo));
        }

        return datos;
    }

    [Theory]
    [MemberData(nameof(Comandos))]
    public void ClaudeMd_CadaComando_EstaListado(string comando)
    {
        Assert.Contains($"/{comando}", Leer("CLAUDE.md"), StringComparison.Ordinal);
    }

    [Fact]
    public void CasosDorados_Registro_EstaOrdenado()
    {
        var codigos = Regex.Matches(Leer("docs", "conocimiento", "casos-dorados.md"), @"^\| (CD-\d{3}) \|", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value)
            .ToList();

        Assert.NotEmpty(codigos);
        Assert.Equal(codigos.Order(StringComparer.Ordinal), codigos);
        Assert.Equal(codigos.Distinct(), codigos);
    }

    [Fact]
    public void CasosDorados_CadaTestCitado_Existe()
    {
        var citados = Regex.Matches(Leer("docs", "conocimiento", "casos-dorados.md"), @"`(CasoDoradoCd\d{3}Tests)`")
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .ToList();
        var existentes = Directory.EnumerateFiles(Repositorio.Ruta("tests"), "CasoDoradoCd*Tests.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .ToHashSet();

        Assert.NotEmpty(citados);
        Assert.All(citados, test => Assert.Contains(test, existentes));
    }
}
