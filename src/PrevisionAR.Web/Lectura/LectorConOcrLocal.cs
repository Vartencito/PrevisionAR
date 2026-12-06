using PrevisionAR.Asistente.Envios;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>
/// Opción A del ADR 0019 (la que viene por defecto): el lector de texto del sistema operativo, en la PC y sin red.
/// Rearma los renglones con <see cref="RenglonesDePalabras"/>.
/// </summary>
public sealed class LectorConOcrLocal(IOcrLocal ocr) : ILectorDeImagenes
{
    public string Descripcion => "lector de texto de Windows (en esta PC)";

    public bool EsExterno => false;

    public Task<EstadoDelLector> Comprobar(CancellationToken cancelacion) => Task.FromResult(ocr.Estado);

    public async Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(imagen);
        if (ocr.Estado is EstadoDelLector.NoDisponible noDisponible)
        {
            return new PaginaLeida(imagen.NumeroDePagina, [], noDisponible.Motivo);
        }

        try
        {
            var leidas = await ocr.LeerPalabras(imagen, cancelacion).ConfigureAwait(false);
            return new PaginaLeida(imagen.NumeroDePagina, RenglonesDePalabras.Armar(leidas.Palabras, leidas.AnguloDelTexto), null);
        }
        catch (OperationCanceledException) when (cancelacion.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Una imagen dañada o en un formato que Windows no abre: la página queda para cargar a mano.
            return new PaginaLeida(imagen.NumeroDePagina, [], $"No se pudo leer la imagen de la página {imagen.NumeroDePagina}.");
        }
    }
}
