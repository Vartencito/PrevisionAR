using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Proveedores;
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

    /// <summary>
    /// Opción C (ADR 0019, decisión 4): recorta las fotos en la PC, le muestra al abogado qué se mandaría y espera su
    /// respuesta (<paramref name="confirmar"/>: los números de página que acepta mandar, o null si cancela). Manda solo
    /// esas, con un permiso para esos pedidos exactos; el resto se lee con el lector de Windows. Anota el envío antes de
    /// mandarlo. Es el único lugar de la Web que concede un permiso (test de arquitectura).
    /// </summary>
    /// <param name="registrar">
    /// Anota las huellas de lo que va a salir (sin imágenes) y devuelve null, o el motivo por el que no pudo. Si no
    /// pudo anotar, no se manda nada: todo se lee en la PC y se avisa.
    /// </param>
    public static async Task<DocumentoLeido> LeerConLaNube(
        LecturaDePdf pdf,
        TipoDeDocumento tipo,
        IOcrLocal ocr,
        IProveedorDeIA proveedor,
        Uri destino,
        ILectorDeImagenes lectorLocal,
        Func<EnvioPreparado, Task<IReadOnlyCollection<int>?>> confirmar,
        Func<IReadOnlyList<string>, string?> registrar,
        CancellationToken cancelacion,
        IProgress<(int Pagina, int Total)>? avance = null)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(confirmar);
        ArgumentNullException.ThrowIfNull(registrar);
        var escaneadas = pdf.Paginas.Where(p => !p.TieneTexto).ToList();
        var problemas = escaneadas.Where(p => p.Imagen is null)
            .Select(p => $"La página {p.Numero} no tiene texto ni una imagen que se pueda leer.").ToList();
        var preparado = await LecturaEnLaNube.Preparar(escaneadas.Where(p => p.Imagen is not null).Select(p => p.Imagen!), tipo, ocr, cancelacion, avance)
            .ConfigureAwait(false);

        // Nada salió todavía. Si no hay nada para ofrecer, no se pregunta: todo se lee en la PC. Si el abogado cancela, no
        // se manda nada y no se carga nada.
        var marcadas = preparado.ParaEnviar.Count == 0
            ? []
            : await confirmar(preparado).ConfigureAwait(false) ?? throw new OperationCanceledException("El abogado canceló el envío.");
        cancelacion.ThrowIfCancellationRequested();
        var aMandar = preparado.ParaEnviar.Where(p => marcadas.Contains(p.NumeroDePagina)).ToList();
        var permiso = aMandar.Count > 0 ? PermisoDeEnvio.Conceder(destino, aMandar.Select(p => p.Pedido)) : null;
        if (permiso is not null && registrar([.. aMandar.Select(p => HuellaDelPedido.De(p.Pedido))]) is { } errorAlAnotar)
        {
            // Se anota ANTES de mandar: el registro puede tener de más (si la lectura se corta), nunca de menos.
            permiso = null;
            problemas.Add($"No se pudo anotar el envío ({errorAlAnotar}): no se mandó ninguna imagen y las páginas se leyeron en esta PC.");
        }

        var leidas = await LecturaEnLaNube.Enviar(preparado, permiso, destino, proveedor, lectorLocal, cancelacion, avance).ConfigureAwait(false);

        var porPagina = leidas.ToDictionary(p => p.NumeroDePagina);
        var lineas = new List<string>();
        foreach (var pagina in pdf.Paginas)
        {
            if (pagina.TieneTexto)
            {
                lineas.AddRange(pagina.Lineas);
            }
            else if (porPagina.TryGetValue(pagina.Numero, out var leida))
            {
                lineas.AddRange(leida.Lineas);
                if (leida.Problema is { } problema)
                {
                    problemas.Add(problema);
                }
            }
        }

        return new DocumentoLeido(lineas, problemas, escaneadas.Count, leidas.Count(p => p.Problema is null));
    }
}
