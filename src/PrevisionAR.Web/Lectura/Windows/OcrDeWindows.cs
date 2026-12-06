using System.Runtime.InteropServices.WindowsRuntime;
using System.Runtime.Versioning;
using PrevisionAR.Web.Importacion;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace PrevisionAR.Web.Lectura.Windows;

/// <summary>
/// Opción A del ADR 0019: el lector de texto que trae Windows (Windows.Media.Ocr). Corre en la PC, sin red ni
/// paquetes NuGet. Es el ÚNICO archivo que usa APIs de Windows (test de arquitectura). Necesita el idioma español
/// del lector de Windows; si falta, lo dice con los pasos para instalarlo.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class OcrDeWindows : IOcrLocal
{
    private static readonly string[] PasosParaInstalarElEspanol =
    [
        "Abra Configuración de Windows → Hora e idioma → Idioma y región.",
        "Toque \"Agregar un idioma\", elija Español (Argentina o España) e instálelo.",
        "Cierre y vuelva a abrir Previsión AR.",
    ];

    private readonly OcrEngine? _motor;

    public OcrDeWindows()
    {
        var espanol = OcrEngine.AvailableRecognizerLanguages
            .FirstOrDefault(i => i.LanguageTag.StartsWith("es", StringComparison.OrdinalIgnoreCase));
        _motor = espanol is null ? null : OcrEngine.TryCreateFromLanguage(new Language(espanol.LanguageTag));
        Estado = _motor is null
            ? new EstadoDelLector.NoDisponible("Falta el idioma español del lector de texto de Windows.", PasosParaInstalarElEspanol)
            : new EstadoDelLector.Listo();
    }

    public EstadoDelLector Estado { get; }

    public async Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(imagen);
        var motor = _motor ?? throw new InvalidOperationException("Falta el idioma español del lector de texto de Windows.");

        using var flujo = new InMemoryRandomAccessStream();
        await flujo.WriteAsync(imagen.Bytes.AsBuffer()).AsTask(cancelacion).ConfigureAwait(false);
        flujo.Seek(0);
        var decodificador = await BitmapDecoder.CreateAsync(flujo).AsTask(cancelacion).ConfigureAwait(false);
        using var mapa = await AchicarSiHaceFalta(decodificador, cancelacion).ConfigureAwait(false);
        var resultado = await motor.RecognizeAsync(mapa).AsTask(cancelacion).ConfigureAwait(false);

        var palabras = resultado.Lines
            .SelectMany(l => l.Words)
            .Select(p => new PalabraUbicada(p.Text, p.BoundingRect.X, p.BoundingRect.Y, p.BoundingRect.Width, p.BoundingRect.Height))
            .ToList();
        return new PalabrasDeLaImagen(palabras, resultado.TextAngle ?? 0d, mapa.PixelWidth, mapa.PixelHeight);
    }

    /// <summary>El lector de Windows tiene un tamaño máximo de imagen: una foto más grande se achica sin deformarla.</summary>
    private static async Task<SoftwareBitmap> AchicarSiHaceFalta(BitmapDecoder decodificador, CancellationToken cancelacion)
    {
        var maximo = OcrEngine.MaxImageDimension;
        var mayor = Math.Max(decodificador.PixelWidth, decodificador.PixelHeight);
        var transformacion = new BitmapTransform();
        if (mayor > maximo)
        {
            var escala = (double)maximo / mayor;
            transformacion.ScaledWidth = (uint)(decodificador.PixelWidth * escala);
            transformacion.ScaledHeight = (uint)(decodificador.PixelHeight * escala);
            transformacion.InterpolationMode = BitmapInterpolationMode.Fant;
        }

        return await decodificador.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transformacion,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage).AsTask(cancelacion).ConfigureAwait(false);
    }
}
