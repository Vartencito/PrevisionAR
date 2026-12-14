using System.Text.RegularExpressions;
using PrevisionAR.Web.Actualizaciones;
using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Inicio;

namespace PrevisionAR.Web.Tests.Arquitectura;

/// <summary>
/// Controles del instalador de Windows (ADR 0013) leyendo el texto del script de Inno Setup y del workflow, como los
/// demás tests de arquitectura. Lo que importa: sin administrador, y que instalar o desinstalar nunca se lleve los casos.
/// </summary>
public sealed class InstaladorTests
{
    private static readonly string Raiz = RaizDelRepositorio();

    private static readonly string Script = File.ReadAllText(Path.Combine(Raiz, "instalador", "PrevisionAR.iss"));

    private static readonly string Workflow = File.ReadAllText(Path.Combine(Raiz, ".github", "workflows", "release.yml"));

    private static string Valor(string clave)
    {
        var coincidencia = Regex.Match(Script, $@"^{clave}=(.+?)\r?$", RegexOptions.Multiline);
        Assert.True(coincidencia.Success, $"Falta {clave} en el script del instalador.");
        return coincidencia.Groups[1].Value.Trim();
    }

    private static string Seccion(string nombre)
    {
        var coincidencia = Regex.Match(Script, $@"^\[{nombre}\]\r?$(.*?)(?=^\[|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
        return coincidencia.Success ? coincidencia.Groups[1].Value : string.Empty;
    }

    [Fact]
    public void Script_Privilegios_SonDeUsuarioSinAdministrador()
    {
        Assert.Equal("lowest", Valor("PrivilegesRequired"));
    }

    [Fact]
    public void Script_CarpetaDelPrograma_NoEsNiContieneLaDeLosCasos()
    {
        var programa = Valor("DefaultDirName");
        var datos = @"{localappdata}\" + CarpetaDeDatos.NombreDeLaCarpeta;

        Assert.Equal(@"{localappdata}\Programs\PrevisionAR", programa);
        Assert.False(programa.Equals(datos, StringComparison.OrdinalIgnoreCase));
        Assert.False(programa.StartsWith(datos + @"\", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>ADR 0015: el programa reconoce que está instalado y qué archivo descargar con estos mismos nombres.</summary>
    [Fact]
    public void Script_CarpetaYNombreDelInstalador_CoincidenConLosDeLasActualizaciones()
    {
        Assert.Equal(@"{localappdata}\" + string.Join('\\', ModosDeEjecucion.CarpetaDelInstalador), Valor("DefaultDirName"));
        Assert.Equal("yes", Valor("DisableDirPage"));
        Assert.Equal("PrevisionAR-v{#Version}-instalador-windows", Valor("OutputBaseFilename"));
        Assert.Equal("PrevisionAR-v1.2.3-instalador-windows.exe", DecisionDeActualizacion.NombreDelInstalador(new VersionPublicada(1, 2, 3)));
        Assert.Contains(HuellasPublicadas.NombreDelArchivo, Workflow, StringComparison.Ordinal);
    }

    /// <summary>ADR 0015, decisión 1: el instalador escribe la preferencia con el mismo archivo y texto que el programa.</summary>
    [Fact]
    public void Script_Preferencias_MismoArchivoYTextoQueElPrograma()
    {
        var codigo = Seccion("Code");

        Assert.Contains($@"{{#CarpetaDeDatos}}\{PreferenciasDelPrograma.NombreDelArchivo}", codigo, StringComparison.Ordinal);
        Assert.Contains($"'{PreferenciasDelPrograma.Texto(true)}'", codigo, StringComparison.Ordinal);
        Assert.Contains($"'{PreferenciasDelPrograma.Texto(false)}'", codigo, StringComparison.Ordinal);
    }

    /// <summary>ADR 0015, decisión 1: la actualización silenciosa nunca pisa lo que eligió el abogado.</summary>
    [Fact]
    public void Script_InstalacionSilenciosa_NoPisaLaPreferenciaGuardada()
    {
        var codigo = Seccion("Code");

        Assert.Contains("if not WizardSilent then", codigo, StringComparison.Ordinal);
        Assert.Contains("else if not FileExists(RutaDePreferencias) then", codigo, StringComparison.Ordinal);
        Assert.Contains("{param:ACTUALIZACIONES|si}", codigo, StringComparison.Ordinal);
        Assert.Contains("usará internet solo para esto", codigo, StringComparison.Ordinal);
    }

    /// <summary>ADR 0015, decisión 4: "Instalar ahora" vuelve a abrir el programa; la instalación normal en silencio, no.</summary>
    [Fact]
    public void Script_AbrirAlTerminar_SoloConElParametro()
    {
        var ejecutar = Seccion("Run").Split('\n').Where(l => l.StartsWith("Filename:", StringComparison.Ordinal)).ToList();

        Assert.Equal(2, ejecutar.Count);
        Assert.Contains(ejecutar, l => l.Contains("postinstall skipifsilent", StringComparison.Ordinal));
        Assert.Contains(ejecutar, l => l.Contains("Check: AbrirAlTerminar", StringComparison.Ordinal));
        Assert.All(ejecutar, l => Assert.Contains("--ReabiertoPorElInstalador=true", l, StringComparison.Ordinal));
        Assert.Contains("Pos('/ABRIRALTERMINAR', UpperCase(GetCmdTail)) > 0", Seccion("Code"), StringComparison.Ordinal);
        Assert.Equal("force", Valor("CloseApplications"));
    }

    /// <summary>
    /// ADR 0028, decisiones 2 y 6: el instalador silencioso espera a que se cierre el programa antes de copiar, y el
    /// programa no arranca mientras se instala. Los dos usan los mismos nombres de mutex.
    /// </summary>
    [Fact]
    public void Script_Mutex_MismosNombresQueElProgramaYEsperaAntesDeCopiar()
    {
        Assert.Equal(CopiaUnica.MutexDelPrograma, Regex.Match(Script, @"^#define MutexDelPrograma ""(.+)""", RegexOptions.Multiline).Groups[1].Value);
        Assert.Equal(CopiaUnica.MutexDelInstalador, Regex.Match(Script, @"^#define MutexDelInstalador ""(.+)""", RegexOptions.Multiline).Groups[1].Value);
        Assert.Equal("{#MutexDelInstalador}", Valor("SetupMutex"));

        var codigo = Seccion("Code");
        Assert.Contains("function PrepareToInstall(var NeedsRestart: Boolean): String;", codigo, StringComparison.Ordinal);
        Assert.Contains("if not WizardSilent then", codigo, StringComparison.Ordinal);
        Assert.Contains("while CheckForMutexes('{#MutexDelPrograma}')", codigo, StringComparison.Ordinal);
        Assert.Contains("Result := 'Previsión AR está abierto", codigo, StringComparison.Ordinal);
    }

    /// <summary>ADR 0028, decisión 2: la copia abierta durante la instalación deja una marca y el instalador reabre.</summary>
    [Fact]
    public void Script_MarcaParaReabrir_MismaRutaQueElPrograma()
    {
        Assert.Equal(Actualizador.MarcaParaReabrir, Regex.Match(Script, @"^#define MarcaParaReabrir ""(.+)""", RegexOptions.Multiline).Groups[1].Value);
        Assert.Contains($@"{{localappdata}}\{{#CarpetaDeDatos}}\{Actualizador.NombreDeLaCarpeta}\{{#MarcaParaReabrir}}", Seccion("Code"), StringComparison.Ordinal);
        Assert.Contains("Check: AbrirAlTerminar or ReabrirPedido", Seccion("Run"), StringComparison.Ordinal);
    }

    [Fact]
    public void Script_CarpetaDeDatos_CoincideConLaDeLaWeb()
    {
        var definida = Regex.Match(Script, @"^#define CarpetaDeDatos ""(.+)""", RegexOptions.Multiline);

        Assert.True(definida.Success);
        Assert.Equal(CarpetaDeDatos.NombreDeLaCarpeta, definida.Groups[1].Value);
        Assert.Contains(@"ExpandConstant('{localappdata}\{#CarpetaDeDatos}')", Script, StringComparison.Ordinal);
    }

    [Fact]
    public void Script_Desinstalacion_NoBorraLosCasosSinPreguntar()
    {
        var aBorrar = Seccion("UninstallDelete");

        Assert.DoesNotContain("{localappdata}", aBorrar, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(CarpetaDeDatos.NombreDeLaCarpeta, aBorrar, StringComparison.OrdinalIgnoreCase);
        var codigo = Seccion("Code");
        Assert.Contains("if UninstallSilent or not DirExists(Carpeta) then", codigo, StringComparison.Ordinal);
        Assert.Contains("MB_YESNO or MB_DEFBUTTON2) = IDYES then", codigo, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(codigo, @"DelTree\("));
    }

    [Fact]
    public void Script_AppId_EsUnGuidFijo()
    {
        Assert.Matches(@"^\{\{[0-9A-F]{8}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{12}\}$", Valor("AppId"));
    }

    [Fact]
    public void Script_Codificacion_EsUtf8ConBom()
    {
        var bytes = File.ReadAllBytes(Path.Combine(Raiz, "instalador", "PrevisionAR.iss"));

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
    }

    [Fact]
    public void Workflow_Publicacion_SoloConEtiquetaYConHuellas()
    {
        var huellas = Workflow[Workflow.IndexOf("  huellas:", StringComparison.Ordinal)..Workflow.IndexOf("  crear-version:", StringComparison.Ordinal)];
        var crearVersion = Workflow[Workflow.IndexOf("  crear-version:", StringComparison.Ordinal)..];

        Assert.Contains("needs: [publicar, instalador]", huellas, StringComparison.Ordinal);
        Assert.Contains("pattern: '{zip,instalador}'", huellas, StringComparison.Ordinal);
        Assert.Contains("if: github.event_name == 'push' && startsWith(github.ref, 'refs/tags/v')", crearVersion, StringComparison.Ordinal);
        Assert.Contains("needs: huellas", crearVersion, StringComparison.Ordinal);
        Assert.Contains("SHA256SUMS.txt", crearVersion, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(Workflow, "contents: write"));
        Assert.Contains("contents: write", crearVersion, StringComparison.Ordinal);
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
