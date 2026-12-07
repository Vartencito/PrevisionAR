using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// ADR 0008: la Web no decide el orden de las reglas. Llama solo al orquestador (EvaluacionDeDerecho) y muestra
/// lo que devuelve. Se revisa el texto de los .razor y .cs de la Web: ninguna llamada a métodos de las clases de las reglas que combina
/// (leer sus constantes para mostrar textos sí se permite).
/// R007 (ControlDelDetalle) no se incluye: es un control aparte del detalle del beneficio, no parte de la evaluación
/// del derecho, y su pantalla lo llama directamente.
/// </summary>
public class WebUsaElOrquestadorTests
{
    [Theory]
    [InlineData("RequisitosPbu")]
    [InlineData("ComputoDeServicios")]
    [InlineData("AvisoDeRegimenDiferencial")]
    public void CodigoDeLaWeb_NoLlamaALasReglasDirectamente(string clase)
    {
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var archivos = Directory.EnumerateFiles(raiz, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".razor", StringComparison.Ordinal) || a.EndsWith(".cs", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(archivos);

        // "Clase.Metodo(" sin nada pegado antes: no confunde ResultadoRequisitosPbu ni CatalogoDeFichas.RequisitosPbu.
        var uso = new Regex($@"(?<![\w.]){clase}\.\w+\s*\(", RegexOptions.None, TimeSpan.FromSeconds(1));
        var infracciones = archivos.Where(a => uso.IsMatch(File.ReadAllText(a))).ToList();

        Assert.True(infracciones.Count == 0, $"La Web llama a un método de {clase}; tiene que usar EvaluacionDeDerecho.Evaluar. En: {string.Join(", ", infracciones.Select(Path.GetFileName))}");
    }

    [Fact]
    public void CodigoDeLaWeb_UsaElOrquestador()
    {
        var home = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", "Components", "Pages", "Home.razor"));

        Assert.Contains("EvaluacionDeDerecho.Evaluar", home, StringComparison.Ordinal);
    }

    /// <summary>
    /// ADR 0019, decisión 4: el permiso para mandar a la nube lo crea solo la confirmación del abogado. Ninguna otra
    /// parte de la Web puede fabricarlo (si algún día hace falta otro lugar, se suma acá con su porqué).
    /// </summary>
    [Fact]
    public void PermisoDeEnvio_SoloLoConcedeLaConfirmacionDelAbogado()
    {
        // LectorDeDocumentos.LeerConLaNube: concede el permiso solo con las páginas que el abogado marcó en la confirmación.
        string[] permitidos = ["LectorDeDocumentos.cs"];

        var llamadas = ArchivosDeLaWeb()
            .Where(a => File.ReadAllText(a).Contains("PermisoDeEnvio.Conceder", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Equal(permitidos, llamadas);
    }

    /// <summary>
    /// ADR 0017 y 0022: el motor se llama en tres lugares conocidos, y ninguno recibe texto del modelo: la pantalla de
    /// carga, el recálculo de los casos guardados para el chat y el de la exportación a planilla (Planillas/TablasDeCasos).
    /// </summary>
    [Fact]
    public void EvaluacionDeDerecho_SoloEnLugaresConocidos()
    {
        string[] permitidos = ["Home.razor", "CasosParaElChat.cs", "TablasDeCasos.cs"];

        var llamadas = ArchivosDeLaWeb()
            .Where(a => File.ReadAllText(a).Contains("EvaluacionDeDerecho.Evaluar", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(permitidos.Order(StringComparer.Ordinal), llamadas);
    }

    /// <summary>
    /// ADR 0017: la respuesta de la IA nunca vuelve al caso ni al motor. Un archivo que maneja mensajes del chat o
    /// respuestas del modelo no toca las filas del caso, la base, el archivo de caso ni el motor.
    /// </summary>
    [Theory]
    [InlineData("FilaPeriodo")]
    [InlineData(".Filas.")]
    [InlineData("BaseDeCasos")]
    [InlineData("ArchivoDeCasos")]
    [InlineData("EvaluacionDeDerecho")]
    public void RespuestaDelModelo_NoVuelveAlCasoNiAlMotor(string prohibido)
    {
        // Si el test no encuentra el chat (por ejemplo, porque se renombró), no estaría controlando nada.
        Assert.Contains(ArchivosDeLaWeb(), a => a.EndsWith("ChatDelAsistente.razor", StringComparison.Ordinal) && ArchivoDelChat(File.ReadAllText(a)));

        var infracciones = ArchivosDeLaWeb()
            .Select(a => (Archivo: a, Texto: File.ReadAllText(a)))
            .Where(x => ArchivoDelChat(x.Texto))
            .Where(x => x.Texto.Contains(prohibido, StringComparison.Ordinal))
            .Select(x => Path.GetFileName(x.Archivo))
            .ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} junto a mensajes del chat en: {string.Join(", ", infracciones)}");
    }

    // Un archivo "del chat" es el que puede tener en las manos texto del modelo, aunque lo recorra con var.
    private static readonly string[] DisparadoresDelChat =
        ["MensajeDelChat", "RespuestaDelModelo", "Conversacion", "AsistenteDelChat", "PrevisionAR.Asistente.Chat"];

    private static bool ArchivoDelChat(string texto) => DisparadoresDelChat.Any(d => texto.Contains(d, StringComparison.Ordinal));

    private static List<string> ArchivosDeLaWeb()
    {
        var raiz = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        return [.. Directory.EnumerateFiles(raiz, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".razor", StringComparison.Ordinal) || a.EndsWith(".cs", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))];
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
