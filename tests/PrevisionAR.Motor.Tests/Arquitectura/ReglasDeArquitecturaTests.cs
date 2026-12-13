using System.Reflection;
using PrevisionAR.Motor.Computo;
using PrevisionAR.Motor.Modelo;

namespace PrevisionAR.Motor.Tests.Arquitectura;

/// <summary>
/// Verifica automáticamente las reglas de arquitectura de CLAUDE.md,
/// para que no se rompan sin que nadie lo note.
/// </summary>
public class ReglasDeArquitecturaTests
{
    private static readonly Assembly EnsambladoMotor = typeof(MarcadorMotor).Assembly;

    [Fact]
    public void Motor_Referencias_SoloUsaEnsambladosDelFramework()
    {
        // Regla 3: el motor no depende de otros proyectos ni de paquetes externos.
        var externas = EnsambladoMotor
            .GetReferencedAssemblies()
            .Select(r => r.Name ?? string.Empty)
            .Where(nombre => !EsDelFramework(nombre))
            .ToList();

        Assert.Empty(externas);
    }

    private static bool EsDelFramework(string nombre) =>
        nombre == "netstandard"
        || nombre == "mscorlib"
        || nombre == "System"
        || nombre.StartsWith("System.", StringComparison.Ordinal)
        || nombre.StartsWith("Microsoft.Win32.", StringComparison.Ordinal);

    [Fact]
    public void Motor_TiposResultado_IndicanLaReglaQueLosProdujo()
    {
        // Convención de trazabilidad: todo resultado público del motor dice con qué ficha se calculó.
        // El del orquestador (ADR 0008) no es una regla: dice qué reglas aplicó, en orden.
        var sinRegla = EnsambladoMotor.GetExportedTypes()
            .Where(t => t.Name.StartsWith("Resultado", StringComparison.Ordinal))
            .Where(t => t.GetProperty("Regla", typeof(string)) is null
                        && t.GetProperty("ReglasAplicadas", typeof(IReadOnlyList<string>)) is null)
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(sinRegla);
    }

    [Theory]
    [MemberData(nameof(OrigenesDelServicio))]
    public void ComputoDeServicios_CadaOrigenDelServicio_EstaContemplado(OrigenDelServicio origen)
    {
        // ADR 0008: cada regla decide con un switch exhaustivo qué orígenes cuenta. Si se agrega un valor al enum
        // y R001 no lo contempla, este test falla en lugar de que el error aparezca con datos de un abogado.
        var periodo = new PeriodoDeServicio("A (ficticio)", new DateOnly(2000, 1, 1), new DateOnly(2000, 12, 31), TipoDeServicio.RelacionDeDependencia, origen);

        var resultado = ComputoDeServicios.Calcular(new HistoriaLaboral([periodo]), new DateOnly(2026, 1, 1));

        // Además, el período queda clasificado exactamente una vez: computado o no computado, nunca descartado en silencio.
        var computado = resultado.Total.TotalMeses > 0 ? 1 : 0;
        var noComputado = resultado.NoComputados.Count(n => n.Periodo == periodo);
        Assert.Equal(1, computado + noComputado);
    }

    public static TheoryData<OrigenDelServicio> OrigenesDelServicio() => [.. Enum.GetValues<OrigenDelServicio>()];

    [Fact]
    public void Motor_Csproj_NoIncluyeArchivosDeDatos()
    {
        // ADR 0023: los datos oficiales viven en la Web y llegan al motor como parámetro (regla 3).
        var csproj = File.ReadAllText(Repositorio.Ruta("src", "PrevisionAR.Motor", "PrevisionAR.Motor.csproj"));

        Assert.DoesNotContain("EmbeddedResource", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("<Content", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public void ReglasDelHaber_SoloLaMovilidadUsaLaTablaDeValoresMensuales()
    {
        // ADR 0023: R007, R009 y R012 reciben el importe que confirmó el abogado. La única regla que recorre la tabla es la
        // movilidad mes a mes (R013, ficha con sus casos). Otra regla que la use cambia este test a propósito, con su ficha.
        var usos = Repositorio.ArchivosCs("src", "PrevisionAR.Motor", "Haber")
            .Where(archivo => File.ReadAllText(archivo).Contains("TablaDeValoresMensuales", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["MovilidadDelHaber.cs"], usos);
    }

    [Fact]
    public void Retroactivo_NetoDelMes_SoloLoArmaArmadoDelRetroactivo()
    {
        // ADR 0026: los intereses siempre reciben la lista armada, con aguinaldo, prescripción y pagos a cuenta. Nadie
        // arma en la Web (ni en otra regla) una lista paralela que se los saltee.
        var usos = Repositorio.ArchivosCs("src")
            .Where(ruta => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(ruta), @"new\s+NetoDelMes\s*\(|NetoDelMes\??\s+\w+\s*=\s*new\s*\("))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(["ArmadoDelRetroactivo.cs"], usos);
    }
}
