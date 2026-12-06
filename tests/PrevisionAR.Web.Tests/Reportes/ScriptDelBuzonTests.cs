using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>
/// ADR 0018: el script del buzón (herramientas/buzon-de-reportes/Codigo.gs) no corre en CI, pero el responsable lo copia
/// y pega en Google. Una vez los acentos se estropearon al pegarlo ("PrevisiÃ³n") y el buzón rechazó todos los reportes.
/// Por eso el código (no los comentarios) tiene que ser solo ASCII, y el principio del asunto tiene que coincidir con el
/// que arma el programa.
/// </summary>
public class ScriptDelBuzonTests
{
    [Fact]
    public void Codigo_FueraDeLosComentarios_SoloAscii()
    {
        var lineasConOtrosCaracteres = LineasDeCodigo()
            .Where(l => l.Texto.Any(c => c > 127))
            .Select(l => l.Numero)
            .ToList();

        Assert.True(lineasConOtrosCaracteres.Count == 0, $"Codigo.gs tiene caracteres no ASCII fuera de comentarios en las líneas {string.Join(", ", lineasConOtrosCaracteres)}");
    }

    [Fact]
    public void PrincipioDelAsunto_CoincideConElAsuntoQueArmaElPrograma()
    {
        var codigo = File.ReadAllText(RutaDelScript());
        Assert.Contains("var O_CON_TILDE = String.fromCharCode(243);", codigo, StringComparison.Ordinal);
        Assert.Contains("var PRINCIPIO_DEL_ASUNTO = '[Previsi' + O_CON_TILDE + 'n AR] ';", codigo, StringComparison.Ordinal);

        var principioEnElScript = "[Previsi" + (char)243 + "n AR] ";
        var asunto = CorreoDeReporte.Armar(TipoDeReporte.Problema, "Texto", new DatosDelReporte("0.4.1", new DateTime(2026, 12, 6), "/")).Asunto;

        Assert.StartsWith(principioEnElScript, asunto, StringComparison.Ordinal);
    }

    [Fact]
    public void LimitesDeLosRegistros_CoincidenConLosDelPrograma()
    {
        var codigo = File.ReadAllText(RutaDelScript());

        Assert.Contains($"var MAXIMO_DE_REGISTROS = {RegistrosParaElReporte.MaximoDeArchivos};", codigo, StringComparison.Ordinal);
        Assert.Contains(@"var NOMBRE_DE_REGISTRO = /^previsionar-\d{4}-\d{2}-\d{2}\.log$/;", codigo, StringComparison.Ordinal);
        var largo = System.Text.RegularExpressions.Regex.Match(codigo, @"var LARGO_MAXIMO_DEL_REGISTRO = (\d+);");
        Assert.True(largo.Success, "Falta LARGO_MAXIMO_DEL_REGISTRO en Codigo.gs");
        Assert.True(int.Parse(largo.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) > RegistrosParaElReporte.LargoMaximoPorArchivo + RegistrosParaElReporte.AvisoDeRecorte.Length);
    }

    // Las líneas que no son comentario, sin la parte de comentario al final ("// ...").
    private static IEnumerable<(int Numero, string Texto)> LineasDeCodigo()
    {
        var enComentario = false;
        var numero = 0;
        foreach (var linea in File.ReadAllLines(RutaDelScript()))
        {
            numero++;
            var texto = linea.Trim();
            if (enComentario)
            {
                enComentario = !texto.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (texto.StartsWith("/*", StringComparison.Ordinal))
            {
                enComentario = !texto.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (texto.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            var corte = texto.IndexOf("// ", StringComparison.Ordinal);
            yield return (numero, corte >= 0 ? texto[..corte] : texto);
        }
    }

    private static string RutaDelScript()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "PrevisionAR.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return Path.Combine(carpeta?.FullName ?? throw new InvalidOperationException("No se encontró PrevisionAR.slnx."), "herramientas", "buzon-de-reportes", "Codigo.gs");
    }
}
