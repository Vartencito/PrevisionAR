using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;
using PrevisionAR.Web.Lectura.Windows;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>Lector de texto local (opción A del ADR 0019). La imagen de muestra es ficticia.</summary>
public class OcrLocalTests
{
    private static ImagenDePagina Muestra()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Lectura", "Muestras", "prpa-ficticio.png");
        return new ImagenDePagina(1, File.ReadAllBytes(ruta), FormatoDeImagen.Png);
    }

    [Fact]
    public async Task SinOcrLocal_Estado_NoDisponibleYNoLee()
    {
        var ocr = new SinOcrLocal();

        Assert.IsType<EstadoDelLector.NoDisponible>(ocr.Estado);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ocr.LeerPalabras(Muestra(), CancellationToken.None));
    }

    /// <summary>
    /// Solo hace algo en Windows con el idioma español del lector instalado (la PC de desarrollo). En el CI de Linux
    /// termina sin comprobar nada: ahí lo cubre <see cref="SinOcrLocal_Estado_NoDisponibleYNoLee"/>.
    /// </summary>
    [Fact]
    public async Task OcrDeWindows_ImagenFicticia_LeeLosNumerosDeLosRenglones()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            return;
        }

        var ocr = new OcrDeWindows();
        if (ocr.Estado is not EstadoDelLector.Listo)
        {
            return;
        }

        var leidas = await ocr.LeerPalabras(Muestra(), CancellationToken.None);

        var textos = leidas.Palabras.Select(p => p.Texto).ToList();
        Assert.Contains("1250000,5000", textos);
        Assert.Contains("1262500,7500", textos);
        Assert.Contains("01.02.2016", textos);
        Assert.True(leidas.Ancho > 0 && leidas.Alto > 0);
    }
}
