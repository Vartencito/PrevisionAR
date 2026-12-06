using PrevisionAR.Asistente.Envios;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>
/// Lee el texto de la imagen de una página (ADR 0019): A (Windows), B (modelo de visión local) o C (en la nube).
/// Leer produce solo renglones de texto; los interpretan el cuadro de R009 y el importador, como si se hubieran pegado.
/// </summary>
public interface ILectorDeImagenes
{
    /// <summary>Por ejemplo "lector de texto de Windows (en esta PC)": va en medio de una frase ("con el ...").</summary>
    string Descripcion { get; }

    /// <summary>Verdadero si las imágenes salen de la PC (opción C).</summary>
    bool EsExterno { get; }

    /// <summary>Si se puede usar ahora. No manda imágenes.</summary>
    Task<EstadoDelLector> Comprobar(CancellationToken cancelacion);

    /// <summary>
    /// Lee una página. Nunca lanza por el contenido: los problemas vuelven en <see cref="PaginaLeida.Problema"/>.
    /// Un lector externo sin permiso para esa imagen no envía nada.
    /// </summary>
    Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

/// <summary>Lo que se leyó de una página.</summary>
/// <param name="Lineas">Renglones tal como se leyeron, sin interpretar.</param>
/// <param name="Problema">Si no es null, la página no se leyó y esto dice por qué.</param>
public sealed record PaginaLeida(int NumeroDePagina, IReadOnlyList<string> Lineas, string? Problema);
