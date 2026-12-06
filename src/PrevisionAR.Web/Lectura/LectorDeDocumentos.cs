using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>Texto de todo un PDF: el de las páginas con texto y el que leyó el lector en las escaneadas (ADR 0019).</summary>
/// <param name="Lineas">Renglones de todas las páginas, en orden y sin interpretar.</param>
/// <param name="Problemas">Páginas que no se pudieron leer y por qué (quedan para cargar a mano).</param>
/// <param name="PaginasEscaneadas">Cuántas páginas eran imágenes (sin texto).</param>
/// <param name="PaginasLeidasConElLector">De esas, cuántas leyó el lector sin problema.</param>
public sealed record DocumentoLeido(IReadOnlyList<string> Lineas, IReadOnlyList<string> Problemas, int PaginasEscaneadas, int PaginasLeidasConElLector)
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
    /// <param name="cancelacion">El abogado tocó "Cancelar" o cerró la pantalla: lanza OperationCanceledException.</param>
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

        // Si el lector no se puede usar (falta el idioma, Ollama cerrado), se dice una vez y no página por página.
        var disponible = true;
        if (escaneadas > 0 && await lector.Comprobar(cancelacion).ConfigureAwait(false) is EstadoDelLector.NoDisponible noDisponible)
        {
            disponible = false;
            var pasos = noDisponible.Pasos.Count > 0 ? " " + string.Join(" ", noDisponible.Pasos) : string.Empty;
            problemas.Add($"No se pudieron leer las {escaneadas} páginas escaneadas: {noDisponible.Motivo}{pasos}");
        }

        var numero = 0;
        var leidas = 0;
        foreach (var pagina in pdf.Paginas)
        {
            if (pagina.TieneTexto)
            {
                lineas.AddRange(pagina.Lineas);
                continue;
            }

            numero++;
            if (!disponible)
            {
                continue;
            }

            if (pagina.Imagen is not { } imagen)
            {
                problemas.Add($"La página {pagina.Numero} no tiene texto ni una imagen que se pueda leer.");
                continue;
            }

            cancelacion.ThrowIfCancellationRequested();
            avance?.Report((numero, escaneadas));
            var leida = await lector.Leer(imagen, permiso: null, cancelacion).ConfigureAwait(false);
            if (leida.Problema is { } problema)
            {
                problemas.Add(problema);
            }
            else
            {
                leidas++;
            }

            lineas.AddRange(leida.Lineas);
        }

        return new DocumentoLeido(lineas, problemas, escaneadas, leidas);
    }
}
