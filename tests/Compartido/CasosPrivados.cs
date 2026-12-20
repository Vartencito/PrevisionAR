using System.Globalization;
using System.Text.Json;
using Xunit;

namespace PrevisionAR.Tests.Compartido;

/// <summary>
/// Datos de los casos dorados (casos reales anonimizados), guardados FUERA del repositorio: ningún dato real de una
/// persona puede estar en el repositorio público ni en un commit (decisión del responsable del 20/12/2026). Cada caso
/// es un archivo JSON (por ejemplo cd-001.json) en la carpeta de la variable de entorno PREVISIONAR_CASOS_PRIVADOS o,
/// si no está definida, en "Previsión AR\casos-dorados-privados" del escritorio del responsable. En el CI y en una PC
/// sin esa carpeta, los tests que los usan quedan salteados (no fallan). El formato está en
/// docs/conocimiento/casos-dorados.md.
/// </summary>
internal static class CasosPrivados
{
    public const string Variable = "PREVISIONAR_CASOS_PRIVADOS";

    public static string? Carpeta
    {
        get
        {
            var configurada = Environment.GetEnvironmentVariable(Variable);
            if (!string.IsNullOrWhiteSpace(configurada))
            {
                return configurada;
            }

            var escritorio = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var habitual = Path.Combine(escritorio, "Previsión AR", "casos-dorados-privados");
            return Directory.Exists(habitual) ? habitual : null;
        }
    }

    public static bool Hay(string caso) => Carpeta is { } carpeta && File.Exists(Path.Combine(carpeta, $"{caso}.json"));

    /// <summary>El JSON del caso. Solo se llama desde un test marcado con <see cref="FactConCasoPrivadoAttribute"/>.</summary>
    public static CasoPrivado Cargar(string caso)
    {
        var ruta = Path.Combine(Carpeta ?? throw new InvalidOperationException($"No está la carpeta de casos privados ({Variable})."), $"{caso}.json");
        using var documento = JsonDocument.Parse(File.ReadAllText(ruta));
        return new CasoPrivado(documento.RootElement.Clone());
    }
}

/// <summary>Un caso privado: valores con nombre y tablas de renglones.</summary>
internal sealed class CasoPrivado(JsonElement raiz)
{
    /// <summary>Un importe del caso, por su nombre en "valores".</summary>
    public decimal Valor(string nombre) =>
        raiz.GetProperty("valores").TryGetProperty(nombre, out var valor)
            ? valor.GetDecimal()
            : throw new KeyNotFoundException($"El caso privado no tiene el valor \"{nombre}\".");

    public int Entero(string nombre) => (int)Valor(nombre);

    public DateOnly Fecha(string nombre) =>
        DateOnly.ParseExact(raiz.GetProperty("fechas").GetProperty(nombre).GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Renglones del "Detalle de remuneraciones": año, mes, importe original e importe actualizado.</summary>
    public (int Anio, int Mes, decimal Original, decimal Actualizado)[] Remuneraciones() =>
        [.. raiz.GetProperty("remuneraciones").EnumerateArray()
            .Select(r => (r[0].GetInt32(), r[1].GetInt32(), r[2].GetDecimal(), r[3].GetDecimal()))];

    /// <summary>Renglones del "Detalle de aportes autónomos": año y mes desde, año y mes hasta, categoría, meses e importe.</summary>
    public (int AnioDesde, int MesDesde, int AnioHasta, int MesHasta, string Categoria, int Meses, decimal Importe)[] Autonomos() =>
        [.. raiz.GetProperty("autonomos").EnumerateArray()
            .Select(r => (r[0].GetInt32(), r[1].GetInt32(), r[2].GetInt32(), r[3].GetInt32(), r[4].GetString()!, r[5].GetInt32(), r[6].GetDecimal()))];

    /// <summary>Tiempo tomado de un tramo ("antes" o "despues" del 7/94): años y meses de dependencia, autónomos y simultáneos.</summary>
    public int[] Tiempo(string tramo) => [.. raiz.GetProperty("tiempos").GetProperty(tramo).EnumerateArray().Select(v => v.GetInt32())];

    /// <summary>Una lista de textos con nombre (por ejemplo, meses "09/2019").</summary>
    public string[] Textos(string nombre) => [.. raiz.GetProperty("textos").GetProperty(nombre).EnumerateArray().Select(v => v.GetString()!)];

    /// <summary>Una lista de importes con nombre (por ejemplo, los aumentos de movilidad hasta el alta).</summary>
    public decimal[] Lista(string nombre) => [.. raiz.GetProperty("listas").GetProperty(nombre).EnumerateArray().Select(v => v.GetDecimal())];
}

/// <summary>Un test que necesita un caso privado: se saltea, con el motivo, si el caso no está en esta PC.</summary>
internal sealed class FactConCasoPrivadoAttribute : FactAttribute
{
    public FactConCasoPrivadoAttribute(string caso)
    {
        if (!CasosPrivados.Hay(caso))
        {
            Skip = $"Caso privado {caso} fuera del repositorio (variable {CasosPrivados.Variable}); en esta PC no está.";
        }
    }
}
