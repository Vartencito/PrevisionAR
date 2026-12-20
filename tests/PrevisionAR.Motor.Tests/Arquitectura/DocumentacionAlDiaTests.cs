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
    public void CasosDorados_CadaUno_TieneSuTestPrivado()
    {
        // Los datos están fuera del repositorio; el test que los lee sí está y nombra el caso ("cd-001").
        // Los que son solo referencia (sin cálculo de ANSES) no tienen test.
        var codigos = Regex.Matches(Leer("docs", "conocimiento", "casos-dorados.md"), @"^\| (CD-\d{3}) \|(?<resto>.*)$", RegexOptions.Multiline)
            .Where(m => !m.Groups["resto"].Value.Contains("Solo referencia", StringComparison.Ordinal))
            .Select(m => m.Groups[1].Value.ToLowerInvariant())
            .ToList();
        var tests = string.Concat(Directory.EnumerateFiles(Repositorio.Ruta("tests"), "*.cs", SearchOption.AllDirectories)
            .Where(r => !r.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText));

        Assert.All(codigos, codigo => Assert.Contains($"[FactConCasoPrivado(\"{codigo}\")]", tests, StringComparison.Ordinal));
    }
}
