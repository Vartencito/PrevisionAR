using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Extraccion;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>Una página lista para mandar: la imagen recortada (la que ve el abogado y la única que sale) y el pedido exacto.</summary>
/// <param name="Original">La foto entera: se lee en la PC si el abogado desmarca la página. Nunca se manda.</param>
public sealed record PaginaParaEnviar(int NumeroDePagina, ImagenDePagina Original, ImagenDePagina Recortada, PedidoAlModelo Pedido);

/// <summary>Una página que no sale de la PC y por qué; se lee con el lector de Windows.</summary>
public sealed record PaginaQueNoSeManda(int NumeroDePagina, ImagenDePagina Original, string Motivo);

/// <summary>Lo que se le muestra al abogado antes de pedirle permiso (ADR 0019, decisión 4). Todavía no salió nada.</summary>
public sealed record EnvioPreparado(IReadOnlyList<PaginaParaEnviar> ParaEnviar, IReadOnlyList<PaginaQueNoSeManda> NoSeMandan);

/// <summary>
/// Opción C del ADR 0019, en dos pasos separados por la confirmación del abogado:
/// <see cref="Preparar"/> recorta cada foto en la PC (sin red) y arma los pedidos; <see cref="Enviar"/> manda solo los
/// pedidos que cubre el permiso y lee el resto con el lector de Windows. El modelo solo transcribe.
/// </summary>
public static class LecturaEnLaNube
{
    public const string SinLectorLocal = "Sin el lector de texto de Windows no se puede recortar la foto: la página no se manda.";

    public const string NoSePudoPreparar = "No se pudo preparar la imagen para enviarla: la página se lee en esta PC.";

    public const string DemasiadoGrande = "La imagen recortada es demasiado grande para mandarla: la página se lee en esta PC.";

    /// <summary>Tope de la imagen a mandar (8 MB): una página recortada normal pesa mucho menos.</summary>
    public const int TamanoMaximoParaEnviar = 8 * 1024 * 1024;

    public const string NoMarcada = "Usted la desmarcó: se lee en esta PC.";

    /// <param name="avance">Recibe (página, total) mientras recorta: el lector de Windows tarda unos segundos por foto.</param>
    public static async Task<EnvioPreparado> Preparar(
        IEnumerable<ImagenDePagina> imagenes, TipoDeDocumento tipo, IOcrLocal ocr, CancellationToken cancelacion, IProgress<(int Pagina, int Total)>? avance = null)
    {
        ArgumentNullException.ThrowIfNull(imagenes);
        ArgumentNullException.ThrowIfNull(ocr);
        var paraEnviar = new List<PaginaParaEnviar>();
        var noSeMandan = new List<PaginaQueNoSeManda>();
        var lista = imagenes.ToList();
        for (var i = 0; i < lista.Count; i++)
        {
            var imagen = lista[i];
            cancelacion.ThrowIfCancellationRequested();
            avance?.Report((i + 1, lista.Count));
            if (ocr.Estado is not EstadoDelLector.Listo)
            {
                noSeMandan.Add(new PaginaQueNoSeManda(imagen.NumeroDePagina, imagen, SinLectorLocal));
                continue;
            }

            try
            {
                var palabras = await ocr.LeerPalabras(imagen, cancelacion).ConfigureAwait(false);
                var recorte = RecorteParaEnvio.Calcular(palabras, tipo);
                if (recorte.Zona is not { } zona)
                {
                    noSeMandan.Add(new PaginaQueNoSeManda(imagen.NumeroDePagina, imagen, recorte.MotivoParaNoMandar!));
                    continue;
                }

                var recortada = await ocr.Recortar(imagen, zona, palabras.Ancho, palabras.Alto, cancelacion).ConfigureAwait(false);
                if (recortada.Bytes.Length > TamanoMaximoParaEnviar)
                {
                    noSeMandan.Add(new PaginaQueNoSeManda(imagen.NumeroDePagina, imagen, DemasiadoGrande));
                    continue;
                }

                var pedido = TranscripcionDeImagenes.Pedido(new ImagenDelMensaje("image/png", recortada.Bytes));
                paraEnviar.Add(new PaginaParaEnviar(imagen.NumeroDePagina, imagen, recortada, pedido));
            }
            catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                noSeMandan.Add(new PaginaQueNoSeManda(imagen.NumeroDePagina, imagen, NoSePudoPreparar));
            }
        }

        return new EnvioPreparado(paraEnviar, noSeMandan);
    }

    /// <summary>
    /// Manda las páginas que el permiso cubre y lee las demás (las que no se podían mandar y las que el abogado
    /// desmarcó) con el lector de Windows. Devuelve las páginas en orden. Sin permiso no manda nada.
    /// </summary>
    public static async Task<IReadOnlyList<PaginaLeida>> Enviar(
        EnvioPreparado preparado,
        PermisoDeEnvio? permiso,
        Uri destino,
        IProveedorDeIA proveedor,
        ILectorDeImagenes lectorLocal,
        CancellationToken cancelacion,
        IProgress<(int Pagina, int Total)>? avance = null)
    {
        ArgumentNullException.ThrowIfNull(preparado);
        ArgumentNullException.ThrowIfNull(proveedor);
        ArgumentNullException.ThrowIfNull(lectorLocal);
        ArgumentNullException.ThrowIfNull(destino);
        // Antes de mandar nada: el permiso tiene que ser para la dirección configurada. Si no, es un error del programa.
        if (permiso is not null && !MismaDireccion(permiso.Destino, destino))
        {
            throw new InvalidOperationException("El permiso del abogado es para otra dirección: no se manda nada.");
        }

        var leidas = new List<PaginaLeida>();
        var total = preparado.ParaEnviar.Count + preparado.NoSeMandan.Count;
        foreach (var pagina in preparado.ParaEnviar)
        {
            cancelacion.ThrowIfCancellationRequested();
            avance?.Report((leidas.Count + 1, total));
            if (permiso is null || !permiso.Cubre(destino, pagina.Pedido))
            {
                var original = new PaginaQueNoSeManda(pagina.NumeroDePagina, pagina.Original, NoMarcada);
                leidas.Add(await LeerEnLaPc(original, lectorLocal, cancelacion).ConfigureAwait(false));
                continue;
            }

            var respuesta = await proveedor.Pedir(pagina.Pedido, permiso, cancelacion).ConfigureAwait(false);
            leidas.Add(respuesta.Problema is { } problema
                ? new PaginaLeida(pagina.NumeroDePagina, [], $"Página {pagina.NumeroDePagina}: {problema.Mensaje}")
                : new PaginaLeida(pagina.NumeroDePagina, TranscripcionDeImagenes.Renglones(respuesta.Texto), null));
        }

        foreach (var pagina in preparado.NoSeMandan)
        {
            cancelacion.ThrowIfCancellationRequested();
            avance?.Report((leidas.Count + 1, total));
            leidas.Add(await LeerEnLaPc(pagina, lectorLocal, cancelacion).ConfigureAwait(false));
        }

        return [.. leidas.OrderBy(p => p.NumeroDePagina)];
    }

    private static bool MismaDireccion(Uri a, Uri b) =>
        Uri.Compare(a, b, UriComponents.AbsoluteUri, UriFormat.UriEscaped, StringComparison.Ordinal) == 0;

    private static Task<PaginaLeida> LeerEnLaPc(PaginaQueNoSeManda pagina, ILectorDeImagenes lectorLocal, CancellationToken cancelacion) =>
        lectorLocal.Leer(pagina.Original, permiso: null, cancelacion);
}
