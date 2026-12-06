using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Web.Lectura;

/// <summary>Cuál lector de imágenes usar (ADR 0019). La opción C (en la nube, con permiso) llega en un PR posterior.</summary>
public enum LectorElegido
{
    /// <summary>Lector de texto de Windows, en la PC (por defecto).</summary>
    A,

    /// <summary>Modelo de visión en esta PC (por ejemplo, Ollama).</summary>
    B,
}

/// <summary>Lo que el abogado eligió en "Configuración" para leer PDF escaneados.</summary>
/// <param name="ModeloB">Vacío hasta que el abogado lo elija: no se supone un modelo que quizás no tenga instalado.</param>
/// <param name="MinutosPorPaginaB">Tiempo máximo por página del modelo de visión (en CPU puede tardar varios minutos).</param>
public sealed record PreferenciaDeLectura(LectorElegido Lector, Uri DireccionB, string ModeloB, int MinutosPorPaginaB)
{
    public static PreferenciaDeLectura PorDefecto { get; } =
        new(LectorElegido.A, ConfiguracionDelProveedor.DireccionPorDefecto, string.Empty, 10);

    /// <summary>Lo que necesita el proveedor para hablar con el modelo de visión.</summary>
    public ConfiguracionDelProveedor ConfiguracionB => new(
        DireccionB, ModeloB, Clave: null, ConfiguracionDelProveedor.VentanaPorDefecto, TimeSpan.FromMinutes(MinutosPorPaginaB));
}

/// <summary>Arma el lector elegido. Si B no tiene modelo, se usa A: nunca queda la carga sin lector.</summary>
public sealed class FabricaDeLectores(IOcrLocal ocr, Func<ConfiguracionDelProveedor, IProveedorDeIA> crearProveedor)
{
    public ILectorDeImagenes Crear(PreferenciaDeLectura preferencia)
    {
        ArgumentNullException.ThrowIfNull(preferencia);
        return preferencia.Lector switch
        {
            LectorElegido.B when !string.IsNullOrWhiteSpace(preferencia.ModeloB) =>
                new LectorConModeloDeVision(preferencia.ConfiguracionB, crearProveedor),
            _ => new LectorConOcrLocal(ocr),
        };
    }
}
