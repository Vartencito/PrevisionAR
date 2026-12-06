using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Extraccion;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Lectura;

/// <summary>
/// Opción B del ADR 0019: un modelo de visión que corre en esta PC (por ejemplo, con Ollama) copia el texto de la foto.
/// Solo transcribe (<see cref="TranscripcionDeImagenes"/>); el texto lo leen los mismos lectores determinísticos.
/// Una dirección que no es de esta PC no recibe imágenes: para eso está la opción C, con su permiso.
/// </summary>
/// <param name="crearProveedor">Crea el proveedor de cada pedido (y se libera al terminar la página).</param>
public sealed class LectorConModeloDeVision(
    ConfiguracionDelProveedor configuracion,
    Func<ConfiguracionDelProveedor, IProveedorDeIA> crearProveedor) : ILectorDeImagenes
{
    private const string NoEsLocal = "La dirección del modelo de visión no es de esta PC: las fotos no se envían afuera con esta opción.";

    public string Descripcion => $"modelo de visión {configuracion.Modelo} (en esta PC)";

    public bool EsExterno => !DireccionesLocales.EsLocal(configuracion.Direccion);

    public async Task<EstadoDelLector> Comprobar(CancellationToken cancelacion)
    {
        if (EsExterno)
        {
            return new EstadoDelLector.NoDisponible(NoEsLocal, ["Escriba una dirección de esta PC, por ejemplo http://127.0.0.1:11434/v1."]);
        }

        var proveedor = crearProveedor(configuracion);
        try
        {
            return await proveedor.Comprobar(cancelacion).ConfigureAwait(false) switch
            {
                // Instalado no alcanza: un modelo solo de texto rechaza las fotos (o inventaría la transcripción).
                EstadoDelProveedor.Listo => await proveedor.LeeImagenes(cancelacion).ConfigureAwait(false) == false
                    ? new EstadoDelLector.NoDisponible(
                        ProveedorCompatibleConOpenAI.MensajeModeloSinVision(configuracion.Modelo),
                        ["Instale un modelo de visión (en la biblioteca de Ollama figuran con la etiqueta \"vision\"), escriba su nombre en Configuración y vuelva a probar."])
                    : new EstadoDelLector.Listo(),
                EstadoDelProveedor.FaltaElModelo falta => new EstadoDelLector.NoDisponible(
                    $"El modelo {falta.Modelo} no está instalado.",
                    [$"Abra una terminal y escriba: ollama pull {falta.Modelo}", "Cuando termine, vuelva a probar."]),
                EstadoDelProveedor.SinServidor sinServidor => new EstadoDelLector.NoDisponible(
                    sinServidor.Mensaje, ["Abra Ollama (o el programa que corre el modelo) y vuelva a probar."]),
                EstadoDelProveedor.ExternoNoHabilitado => new EstadoDelLector.NoDisponible(NoEsLocal, []),
                EstadoDelProveedor.Fallo fallo => new EstadoDelLector.NoDisponible(fallo.Mensaje, []),
                _ => new EstadoDelLector.NoDisponible("Estado del modelo desconocido.", []),
            };
        }
        finally
        {
            (proveedor as IDisposable)?.Dispose();
        }
    }

    public async Task<PaginaLeida> Leer(ImagenDePagina imagen, PermisoDeEnvio? permiso, CancellationToken cancelacion)
    {
        ArgumentNullException.ThrowIfNull(imagen);
        if (EsExterno)
        {
            return new PaginaLeida(imagen.NumeroDePagina, [], NoEsLocal);
        }

        var tipo = imagen.Formato == FormatoDeImagen.Png ? "image/png" : "image/jpeg";
        var pedido = TranscripcionDeImagenes.Pedido(new ImagenDelMensaje(tipo, imagen.Bytes));
        var proveedor = crearProveedor(configuracion);
        try
        {
            var respuesta = await proveedor.Pedir(pedido, permiso: null, cancelacion).ConfigureAwait(false);
            return respuesta.Problema is { } problema
                ? new PaginaLeida(imagen.NumeroDePagina, [], $"Página {imagen.NumeroDePagina}: {problema.Mensaje}")
                : new PaginaLeida(imagen.NumeroDePagina, TranscripcionDeImagenes.Renglones(respuesta.Texto), null);
        }
        finally
        {
            (proveedor as IDisposable)?.Dispose();
        }
    }
}
