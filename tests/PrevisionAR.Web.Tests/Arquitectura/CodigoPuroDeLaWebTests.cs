namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// ADR 0007: la conversión del archivo de caso es pura (sin disco, JavaScript ni Blazor), para poder probarla
/// y para que la app no deje copias de casos en la PC. Lo mismo vale para el formulario del detalle del beneficio
/// (Detalle/, R007) y para la importación de la historia laboral (Importacion/, issue #55).
/// ADR 0012: la base SQLite vive solo en Guardado/, que tampoco usa Blazor ni JavaScript (se prueba sin pantalla).
/// ADR 0016: Reportes/ arma el correo de "Reportar un problema" sin disco, red, procesos ni acceso a los casos.
/// ADR 0018: la única excepción de red en Reportes/ es ClienteDelBuzonDeReportes.cs, que envía al buzón.
/// ADR 0020: Registro/ solo declara los mensajes del registro de actividad; el archivo lo escribe Guardado/.
/// ADR 0017: Chat/ arma el contexto del asistente sin disco, red, Blazor ni la base (recibe los casos ya leídos).
/// ADR 0023: ValoresOficiales/ pasa el archivo embebido de valores mensuales a la tabla del motor, sin disco ni casos.
/// ADR 0022: Planillas/ arma y escribe las planillas de exportación en memoria (sin disco, red, Blazor ni la base).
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
    [InlineData("Reportes", "File.")]
    [InlineData("Reportes", "Directory.")]
    [InlineData("Reportes", "IJSRuntime")]
    [InlineData("Reportes", "Microsoft.AspNetCore")]
    [InlineData("Reportes", "Sqlite")]
    [InlineData("Reportes", "HttpClient")]
    [InlineData("Reportes", "Process")]
    [InlineData("Reportes", "CasoEnEdicion")]
    [InlineData("Reportes", "BaseDeCasos")]
    [InlineData("Reportes", "PrevisionAR.Web.Guardado")]
    [InlineData("Reportes", "PrevisionAR.Web.Casos")]
    [InlineData("Reportes", "PrevisionAR.Motor")]
    [InlineData("Chat", "File.")]
    [InlineData("Chat", "Directory.")]
    [InlineData("Chat", "IJSRuntime")]
    [InlineData("Chat", "Microsoft.AspNetCore")]
    [InlineData("Chat", "Sqlite")]
    [InlineData("Chat", "HttpClient")]
    [InlineData("Chat", "Process")]
    [InlineData("Chat", "BaseDeCasos")]
    [InlineData("Lectura", "File.")]
    [InlineData("Lectura", "Directory.")]
    [InlineData("Lectura", "IJSRuntime")]
    [InlineData("Lectura", "Microsoft.AspNetCore")]
    [InlineData("Lectura", "Sqlite")]
    [InlineData("Lectura", "HttpClient")]
    [InlineData("Lectura", "Process")]
    [InlineData("Lectura", "BaseDeCasos")]
    [InlineData("Lectura", "PrevisionAR.Motor")]
    [InlineData("Registro", "File.")]
    [InlineData("Registro", "Directory.")]
    [InlineData("Registro", "HttpClient")]
    [InlineData("Registro", "Process")]
    [InlineData("Registro", "Microsoft.AspNetCore")]
    [InlineData("Registro", "Sqlite")]
    [InlineData("Planillas", "File.")]
    [InlineData("Planillas", "Directory.")]
    [InlineData("Planillas", "IJSRuntime")]
    [InlineData("Planillas", "Microsoft.AspNetCore")]
    [InlineData("Planillas", "Sqlite")]
    [InlineData("Planillas", "HttpClient")]
    [InlineData("Planillas", "Process")]
    [InlineData("Planillas", "BaseDeCasos")]
    [InlineData("ValoresOficiales", "File.")]
    [InlineData("ValoresOficiales", "Directory.")]
    [InlineData("ValoresOficiales", "IJSRuntime")]
    [InlineData("ValoresOficiales", "Microsoft.AspNetCore")]
    [InlineData("ValoresOficiales", "Sqlite")]
    [InlineData("ValoresOficiales", "HttpClient")]
    [InlineData("ValoresOficiales", "Process")]
    [InlineData("ValoresOficiales", "BaseDeCasos")]
    [InlineData("ValoresOficiales", "PrevisionAR.Web.Casos")]
    public void CodigoPuroDeLaWeb_PatronProhibido_NoAparece(string carpeta, string prohibido)
    {
        var archivos = Directory.GetFiles(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", carpeta), "*.cs");
        Assert.NotEmpty(archivos);

        var infracciones = archivos
            .Where(a => !(prohibido == "HttpClient" && Path.GetFileName(a) == ClienteDelBuzon))
            .Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal))
            .ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} en: {string.Join(", ", infracciones.Select(Path.GetFileName))}");
    }

    /// <summary>
    /// ADR 0022: el modelo de planilla y sus escritores no conocen casos ni el motor, para que el cálculo del haber (#87)
    /// los reutilice sin arrastrar el caso. Solo TablasDeCasos.cs sabe qué es un caso.
    /// </summary>
    [Theory]
    [InlineData("Planilla.cs")]
    [InlineData("EscritorDeXlsx.cs")]
    [InlineData("EscritorDeCsv.cs")]
    [InlineData("LectorDeCsv.cs")]
    public void EscritoresDePlanillas_SinDominio(string archivo)
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", "Planillas", archivo));
        string[] prohibidos = ["PrevisionAR.Motor", "PrevisionAR.Web.Casos", "PrevisionAR.Web.Guardado", "CasoEnEdicion", "EvaluacionDeDerecho"];

        var encontrados = prohibidos.Where(p => texto.Contains(p, StringComparison.Ordinal)).ToList();

        Assert.True(encontrados.Count == 0, $"{archivo} usa {string.Join(", ", encontrados)}");
    }

    private const string ClienteDeGitHub = "ClienteDeGitHub.cs";

    private const string ClienteDelBuzon = "ClienteDelBuzonDeReportes.cs";

    /// <summary>
    /// ADR 0017: Chat/ usa Components/Formato.cs para escribir fechas y meses como el informe. Vive junto a Blazor, así
    /// que se controla aparte que siga siendo puro.
    /// </summary>
    [Fact]
    public void FormatoUsadoPorElChat_SinDiscoRedNiBlazor()
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", "Components", "Formato.cs"));
        string[] prohibidos = ["File.", "Directory.", "HttpClient", "IJSRuntime", "Microsoft.AspNetCore", "Sqlite", "BaseDeCasos"];

        Assert.All(prohibidos, p => Assert.DoesNotContain(p, texto, StringComparison.Ordinal));
    }

    /// <summary>ADR 0015: las piezas que deciden sobre las actualizaciones son puras; la red y el disco van aparte.</summary>
    [Theory]
    [InlineData("VersionPublicada.cs")]
    [InlineData("HuellasPublicadas.cs")]
    [InlineData("ModoDeEjecucion.cs")]
    [InlineData("DecisionDeActualizacion.cs")]
    public void PiezasPurasDeActualizaciones_SinDiscoRedNiBlazor(string archivo)
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", "Actualizaciones", archivo));
        string[] prohibidos = ["File.", "Directory.", "FileStream", "HttpClient", "System.Net", "Process", "IJSRuntime", "Microsoft.AspNetCore", "DateTime.Now", "Environment."];

        var encontrados = prohibidos.Where(p => texto.Contains(p, StringComparison.Ordinal)).ToList();

        Assert.True(encontrados.Count == 0, $"{archivo} usa {string.Join(", ", encontrados)}");
    }

    /// <summary>ADR 0023: los datos oficiales se cargan en un solo lugar obvio, ValoresOficiales/.</summary>
    [Fact]
    public void RecursoEmbebido_FueraDeValoresOficiales_NoSeLee()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var valores = Path.Combine(web, "ValoresOficiales") + Path.DirectorySeparatorChar;
        var infracciones = Directory.EnumerateFiles(web, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".cs", StringComparison.Ordinal) || a.EndsWith(".razor", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.StartsWith(valores, StringComparison.Ordinal))
            .Where(a => File.ReadAllText(a).Contains("GetManifestResourceStream", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Recurso embebido fuera de ValoresOficiales/: {string.Join(", ", infracciones)}");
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
    /// Única excepción con nombre (ADR 0015): Actualizaciones/Actualizador.cs, que solo escribe en la carpeta "actualizacion".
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
                && !a.StartsWith(guardado, StringComparison.Ordinal)
                && a != Path.Combine(web, "Actualizaciones", "Actualizador.cs"))
            .Where(a => accesoADisco.IsMatch(File.ReadAllText(a)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Acceso a disco fuera de Guardado/: {string.Join(", ", infracciones)}");
    }

    /// <summary>
    /// ADR 0016, decisión 3: la casilla de los reportes está en un solo lugar, para cambiarla sin buscarla y para que
    /// ninguna otra dirección de correo quede metida en el programa.
    /// </summary>
    [Fact]
    public void DireccionDeCorreo_FueraDeDestinoDeReportes_NoAparece()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var destino = Path.Combine(web, "Reportes", "DestinoDeReportes.cs");
        var correo = new System.Text.RegularExpressions.Regex(@"[\w.+\-]+@[\w\-]+\.[a-z]{2,}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var infracciones = Directory.EnumerateFiles(web, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".cs", StringComparison.Ordinal) || a.EndsWith(".razor", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !a.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && a != destino)
            .Where(a => correo.IsMatch(File.ReadAllText(a)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(File.Exists(destino), "Falta Reportes/DestinoDeReportes.cs");
        Assert.True(infracciones.Count == 0, $"Dirección de correo fuera de DestinoDeReportes.cs: {string.Join(", ", infracciones)}");
    }

    /// <summary>
    /// ADR 0015 y 0018: la red está encerrada en dos clases, cada una con su lista fija de servidores:
    /// ClienteDeGitHub.cs (actualizaciones) y ClienteDelBuzonDeReportes.cs (reportes).
    /// </summary>
    [Theory]
    [InlineData("HttpClient")]
    [InlineData("HttpRequestMessage")]
    [InlineData("HttpMessageHandler")]
    [InlineData("System.Net.Http")]
    [InlineData("WebClient")]
    [InlineData("Socket")]
    [InlineData("TcpClient")]
    [InlineData("SmtpClient")]
    public void Red_FueraDeLasDosClasesConRed_NoAparece(string prohibido)
    {
        string[] permitidos = [ClienteDeGitHub, ClienteDelBuzon];
        var infracciones = ArchivosDeLaWeb()
            .Where(a => !permitidos.Contains(Path.GetFileName(a)))
            .Where(a => File.ReadAllText(a).Contains(prohibido, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"{prohibido} fuera de {string.Join(" y ", permitidos)}: {string.Join(", ", infracciones)}");
    }

    /// <summary>Cada clase con red habla solo con sus servidores: los de GitHub y los de Google Apps Script no se cruzan.</summary>
    [Theory]
    [InlineData("github.com", ClienteDeGitHub)]
    [InlineData("githubusercontent.com", ClienteDeGitHub)]
    [InlineData("script.google.com", ClienteDelBuzon)]
    [InlineData("googleusercontent.com", ClienteDelBuzon)]
    public void Servidor_FueraDeSuClase_NoAparece(string servidor, string clase)
    {
        var infracciones = ArchivosDeLaWeb()
            .Where(a => Path.GetFileName(a) != clase)
            .Where(a => File.ReadAllText(a).Contains(servidor, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"{servidor} fuera de {clase}: {string.Join(", ", infracciones)}");
    }

    /// <summary>ADR 0015, decisión 6, y ADR 0018: las clases que hablan con la red no pueden ver casos ni la configuración.</summary>
    [Theory]
    [InlineData("Actualizaciones", ClienteDeGitHub, "PrevisionAR.Web.Casos")]
    [InlineData("Actualizaciones", ClienteDeGitHub, "PrevisionAR.Web.Guardado")]
    [InlineData("Actualizaciones", ClienteDeGitHub, "PrevisionAR.Motor")]
    [InlineData("Actualizaciones", ClienteDeGitHub, "CasoEnEdicion")]
    [InlineData("Actualizaciones", ClienteDeGitHub, "BaseDeCasos")]
    [InlineData("Actualizaciones", ClienteDeGitHub, "Preferencias")]
    [InlineData("Reportes", ClienteDelBuzon, "PrevisionAR.Web.Casos")]
    [InlineData("Reportes", ClienteDelBuzon, "PrevisionAR.Web.Guardado")]
    [InlineData("Reportes", ClienteDelBuzon, "PrevisionAR.Web.Chat")]
    [InlineData("Reportes", ClienteDelBuzon, "PrevisionAR.Motor")]
    [InlineData("Reportes", ClienteDelBuzon, "CasoEnEdicion")]
    [InlineData("Reportes", ClienteDelBuzon, "BaseDeCasos")]
    [InlineData("Reportes", ClienteDelBuzon, "Preferencias")]
    [InlineData("Reportes", ClienteDelBuzon, "Environment.")]
    public void ClaseConRed_AccesoACasos_NoAparece(string carpeta, string clase, string prohibido)
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web", carpeta, clase));

        Assert.DoesNotContain(prohibido, texto, StringComparison.Ordinal);
    }

    /// <summary>ADR 0015: solo dos lugares inician procesos: Program.cs (el navegador) y el Actualizador (el instalador).</summary>
    [Fact]
    public void Procesos_FueraDeProgramYActualizador_NoAparecen()
    {
        string[] permitidos = ["Program.cs", "Actualizador.cs"];
        var infracciones = ArchivosDeLaWeb()
            .Where(a => !permitidos.Contains(Path.GetFileName(a)))
            .Where(a => File.ReadAllText(a).Contains("Process", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(infracciones.Count == 0, $"Procesos fuera de Program.cs y Actualizador.cs: {string.Join(", ", infracciones)}");
    }

    private static IEnumerable<string> ArchivosDeLaWeb()
    {
        var web = Path.Combine(RaizDelRepositorio(), "src", "PrevisionAR.Web");
        var separador = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(web, "*.*", SearchOption.AllDirectories)
            .Where(a => a.EndsWith(".cs", StringComparison.Ordinal) || a.EndsWith(".razor", StringComparison.Ordinal))
            .Where(a => !a.Contains($"{separador}obj{separador}", StringComparison.Ordinal) && !a.Contains($"{separador}bin{separador}", StringComparison.Ordinal));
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
