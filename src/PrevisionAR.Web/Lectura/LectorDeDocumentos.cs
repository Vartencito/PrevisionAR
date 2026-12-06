using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>Texto de todo un PDF: el de las páginas con texto y el que leyó el lector en las escaneadas (ADR 0019).</summary>
/// <param name="Lineas">Renglones de todas las páginas, en orden y sin interpretar.</param>
/// <param name="Problemas">Páginas que no se pudieron leer y por qué (quedan para cargar a mano).</param>
/// <param name="PaginasLeidasConElLector">Cuántas páginas eran imágenes y se leyeron con el lector.</param>
public sealed record DocumentoLeido(IReadOnlyList<string> Lineas, IReadOnlyList<string> Problemas, int PaginasLeidasConElLector)
{
    public string Texto => string.Join('\n', Lineas);
}

/// <summary>
/// Junta el texto de un PDF que puede mezclar páginas con texto y páginas escaneadas. Las escaneadas se leen con el lector
/// elegido (A por defecto). Solo produce texto: lo interpretan el cuadro de R009 o el importador (ADR 0019, decisión 1).
/// </summary>
public static class LectorDeDocumentos
{
    /// <param name="avance">Recibe (página que se está leyendo, total de páginas escaneadas), para mostrar el avance.</param>
    public static async Task<DocumentoLeido> Leer(
        LecturaDePdf pdf,
        ILectorDeImagenes lector,
        IProgress<(int Pagina, int Total)>? avance,
        CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(lector);
        var lineas = new List<string>();
        var problemas = new List<string>();
        var escaneadas = pdf.Paginas.Count(p => !p.TieneTexto);
        var leidas = 0;
        foreach (var pagina in pdf.Paginas)
        {
            if (pagina.TieneTexto)
            {
                lineas.AddRange(pagina.Lineas);
                continue;
            }

            leidas++;
            if (pagina.Imagen is not { } imagen)
            {
                problemas.Add($"La página {pagina.Numero} no tiene texto ni una imagen que se pueda leer.");
                continue;
            }

            avance?.Report((leidas, escaneadas));
            var leida = await lector.Leer(imagen, permiso: null, cancelacion).ConfigureAwait(false);
            if (leida.Problema is { } problema)
            {
                problemas.Add(problema);
            }

            lineas.AddRange(leida.Lineas);
        }

        return new DocumentoLeido(lineas, problemas, escaneadas);
    }
}
