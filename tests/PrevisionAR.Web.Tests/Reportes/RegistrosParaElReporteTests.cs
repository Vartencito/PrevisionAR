using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>ADR 0020, decisión 4: los registros que se adjuntan van tapados, recortados y solo los de nombre válido.</summary>
public class RegistrosParaElReporteTests
{
    [Fact]
    public void Tapar_CuilYCarpetaDeUsuario_Reemplazados()
    {
        // Datos inventados.
        var texto = "Error al abrir C:\\Users\\JuanEjemplo\\Documents\\caso.pdf del CUIL 20-12345678-6";

        var tapado = RegistrosParaElReporte.Tapar(texto);

        Assert.DoesNotContain("JuanEjemplo", tapado, StringComparison.Ordinal);
        Assert.DoesNotContain("20-12345678-6", tapado, StringComparison.Ordinal);
        Assert.Contains("C:\\Users\\[usuario]\\Documents", tapado, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C:/Users/ana.ejemplo/AppData", "C:/Users/[usuario]/AppData")]
    [InlineData("/home/ana/previsionar", "/home/[usuario]/previsionar")]
    [InlineData("d:\\usuarios\\Ana\\x", "d:\\usuarios\\[usuario]\\x")]
    [InlineData("C:\\Users\\Juan Pérez\\AppData\\x.log", "C:\\Users\\[usuario]\\AppData\\x.log")]
    [InlineData("en C:\\Users\\Juan Pérez", "en C:\\Users\\[usuario]")]
    public void Tapar_OtrasFormasDeRuta_UsuarioReemplazado(string texto, string esperado)
    {
        Assert.Equal(esperado, RegistrosParaElReporte.Tapar(texto));
    }

    [Theory]
    [InlineData("valor 30123456 no válido", "valor [número quitado] no válido")]
    [InlineData("12 páginas, 2 con problemas", "12 páginas, 2 con problemas")]
    [InlineData("a las 19:22:36.123 de 2026-12-06", "a las 19:22:36.123 de 2026-12-06")]
    public void Tapar_TirasDeSieteDigitosOMas_Tapadas(string texto, string esperado)
    {
        Assert.Equal(esperado, RegistrosParaElReporte.Tapar(texto));
    }

    [Fact]
    public void Preparar_ExactamenteElMaximo_SinRecorte()
    {
        var texto = new string('a', RegistrosParaElReporte.LargoMaximoPorArchivo);

        var preparado = Assert.Single(RegistrosParaElReporte.Preparar([("previsionar-2026-12-06.log", texto)]));

        Assert.Equal(texto, preparado.Contenido);
    }

    [Fact]
    public void Tapar_RutaEnUnRegistroLargo_LaTapaRenglonPorRenglon()
    {
        // Antes la expresión corría sobre el texto entero y un servidor lento pasaba el límite de 1 s.
        var relleno = string.Join("\n", Enumerable.Repeat("renglón sin rutas " + new string('a', 200), 600));
        var texto = relleno + "\nError en C:\\Users\\Juan Perez\\AppData\\x.db\n" + relleno;

        var tapado = RegistrosParaElReporte.Tapar(texto);

        Assert.DoesNotContain("Juan Perez", tapado, StringComparison.Ordinal);
        Assert.Equal(texto.Split('\n').Length, tapado.Split('\n').Length);
    }

    [Fact]
    public void Preparar_LargoSinSaltosDeLinea_RecortaIgualAlMaximo()
    {
        var texto = new string('a', RegistrosParaElReporte.LargoMaximoPorArchivo + 10);

        var preparado = Assert.Single(RegistrosParaElReporte.Preparar([("previsionar-2026-12-06.log", texto)]));

        Assert.Equal(RegistrosParaElReporte.AvisoDeRecorte + Environment.NewLine + new string('a', RegistrosParaElReporte.LargoMaximoPorArchivo), preparado.Contenido);
    }

    [Fact]
    public void Preparar_MasDeCuatroYNombresAjenos_SoloLosCuatroPrimerosDeRegistro()
    {
        var archivos = new[]
        {
            ("previsionar-2026-12-06.log", "a"),
            ("instalacion.log", "b"),
            ("previsionar-2026-12-05.log", "c"),
            ("previsionar-2026-12-04.log", "d"),
            ("previsionar-2026-12-03.log", "e"),
            ("previsionar-2026-12-02.log", "f"),
        };

        var preparados = RegistrosParaElReporte.Preparar(archivos);

        Assert.Equal(["previsionar-2026-12-06.log", "previsionar-2026-12-05.log", "previsionar-2026-12-04.log", "previsionar-2026-12-03.log"], preparados.Select(p => p.Nombre));
    }

    [Fact]
    public void Preparar_ArchivoLargo_QuedaElFinalConElAviso()
    {
        var lineas = string.Join("\n", Enumerable.Range(1, 20_000).Select(n => $"línea {n:00000}"));

        var preparado = Assert.Single(RegistrosParaElReporte.Preparar([("previsionar-2026-12-06.log", lineas)]));

        Assert.StartsWith(RegistrosParaElReporte.AvisoDeRecorte, preparado.Contenido, StringComparison.Ordinal);
        Assert.EndsWith("línea 20000", preparado.Contenido, StringComparison.Ordinal);
        Assert.True(preparado.Contenido.Length <= RegistrosParaElReporte.LargoMaximoPorArchivo + RegistrosParaElReporte.AvisoDeRecorte.Length + 2);
        // Corta en un salto de línea: la primera línea después del aviso está entera.
        Assert.Matches(@"^línea \d{5}$", preparado.Contenido.Split('\n')[1].TrimEnd('\r'));
    }

    [Fact]
    public void Preparar_ArchivoCorto_SinRecorte()
    {
        var preparado = Assert.Single(RegistrosParaElReporte.Preparar([("previsionar-2026-12-06.log", "corto")]));

        Assert.Equal("corto", preparado.Contenido);
    }
}
