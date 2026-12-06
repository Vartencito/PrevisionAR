using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>Si un lector se puede usar ahora, o por qué no y qué hacer (ADR 0019).</summary>
public abstract record EstadoDelLector
{
    private EstadoDelLector()
    {
    }

    public sealed record Listo : EstadoDelLector;

    /// <param name="Motivo">Qué falta, en palabras para el abogado.</param>
    /// <param name="Pasos">Cómo resolverlo, paso a paso. Puede estar vacío.</param>
    public sealed record NoDisponible(string Motivo, IReadOnlyList<string> Pasos) : EstadoDelLector;
}

/// <summary>Las palabras que el lector encontró en una imagen, con el giro de la hoja y el tamaño de la imagen.</summary>
/// <param name="AnguloDelTexto">Grados que está girado el texto (positivo: el texto baja hacia la derecha, giro horario), si el lector lo informa.</param>
public sealed record PalabrasDeLaImagen(IReadOnlyList<PalabraUbicada> Palabras, double AnguloDelTexto, int Ancho, int Alto);

/// <summary>
/// El lector de texto que trae el sistema operativo (opción A del ADR 0019). Hoy solo existe en Windows
/// (<see cref="Windows.OcrDeWindows"/>); fuera de Windows se usa <see cref="SinOcrLocal"/>.
/// </summary>
public interface IOcrLocal
{
    /// <summary>Si se puede usar (Windows 10 o posterior con el idioma español del lector instalado).</summary>
    EstadoDelLector Estado { get; }

    /// <summary>Lee las palabras de una imagen. Sin red: todo pasa en la PC.</summary>
    /// <exception cref="InvalidOperationException">Si <see cref="Estado"/> no es <see cref="EstadoDelLector.Listo"/>.</exception>
    Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion);

    /// <summary>
    /// Recorta la imagen (PNG) para la opción C: lo único que sale de la PC es esa parte (ADR 0019, decisión 5).
    /// </summary>
    /// <param name="zona">En las coordenadas de <see cref="LeerPalabras"/> (que pueden ser de la imagen achicada).</param>
    /// <param name="anchoDelMarco">Ancho de la imagen en esas coordenadas (<see cref="PalabrasDeLaImagen.Ancho"/>).</param>
    /// <param name="altoDelMarco">Alto de la imagen en esas coordenadas (<see cref="PalabrasDeLaImagen.Alto"/>).</param>
    Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion);
}

/// <summary>Fuera de Windows (por ejemplo, en el CI de Linux) no hay lector local.</summary>
public sealed class SinOcrLocal : IOcrLocal
{
    public EstadoDelLector Estado { get; } = new EstadoDelLector.NoDisponible(
        "El lector de texto de imágenes solo está disponible en Windows 10 o posterior.", []);

    public Task<PalabrasDeLaImagen> LeerPalabras(ImagenDePagina imagen, CancellationToken cancelacion) =>
        throw new InvalidOperationException("No hay lector de texto local en este sistema.");

    public Task<ImagenDePagina> Recortar(ImagenDePagina imagen, ZonaDeRecorte zona, int anchoDelMarco, int altoDelMarco, CancellationToken cancelacion) =>
        throw new InvalidOperationException("No hay lector de imágenes local en este sistema.");
}
