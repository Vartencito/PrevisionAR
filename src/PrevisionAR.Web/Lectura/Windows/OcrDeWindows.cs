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
/// paquetes NuGet. Las APIs de Windows viven solo en esta carpeta (test de arquitectura). Necesita el idioma español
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

    public async Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(imagen);
        ArgumentNullException.ThrowIfNull(zona);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(anchoDelMarco);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(altoDelMarco);

        using var entrada = new InMemoryRandomAccessStream();
        await entrada.WriteAsync(imagen.Bytes.AsBuffer()).AsTask(cancelacion).ConfigureAwait(false);
        entrada.Seek(0);
        var decodificador = await BitmapDecoder.CreateAsync(entrada).AsTask(cancelacion).ConfigureAwait(false);
        using var mapa = await decodificador.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            new BitmapTransform(),
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage).AsTask(cancelacion).ConfigureAwait(false);

        // La zona viene en las coordenadas de la imagen que leyó el OCR (quizás achicada): se lleva a la original.
        var escalaX = (double)mapa.PixelWidth / anchoDelMarco;
        var escalaY = (double)mapa.PixelHeight / altoDelMarco;
        var x = (uint)Math.Clamp(Math.Floor(zona.Izquierda * escalaX), 0, mapa.PixelWidth - 1);
        var y = (uint)Math.Clamp(Math.Floor(zona.Arriba * escalaY), 0, mapa.PixelHeight - 1);
        var ancho = (uint)Math.Clamp(Math.Ceiling(zona.Ancho * escalaX), 1, mapa.PixelWidth - x);
        var alto = (uint)Math.Clamp(Math.Ceiling(zona.Alto * escalaY), 1, mapa.PixelHeight - y);

        using var salida = new InMemoryRandomAccessStream();
        var codificador = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, salida).AsTask(cancelacion).ConfigureAwait(false);
        codificador.SetSoftwareBitmap(mapa);
        codificador.BitmapTransform.Bounds = new BitmapBounds { X = x, Y = y, Width = ancho, Height = alto };
        await codificador.FlushAsync().AsTask(cancelacion).ConfigureAwait(false);

        var bytes = new byte[salida.Size];
        salida.Seek(0);
        await salida.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None).AsTask(cancelacion).ConfigureAwait(false);
        return new ImagenDePagina(imagen.NumeroDePagina, bytes, FormatoDeImagen.Png);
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
