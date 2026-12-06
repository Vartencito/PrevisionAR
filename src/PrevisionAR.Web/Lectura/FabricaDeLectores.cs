using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Web.Lectura;

/// <summary>Cuál lector de imágenes usar (ADR 0019).</summary>
public enum LectorElegido
{
    /// <summary>Lector de texto de Windows, en la PC (por defecto).</summary>
    A,

    /// <summary>Modelo de visión en esta PC (por ejemplo, Ollama).</summary>
    B,

    /// <summary>Modelo de visión en internet: las imágenes recortadas salen de la PC, con permiso en cada envío.</summary>
    C,
}

/// <summary>Lo que el abogado eligió en "Configuración" para leer PDF escaneados.</summary>
/// <param name="ModeloB">Vacío hasta que el abogado lo elija: no se supone un modelo que quizás no tenga instalado.</param>
/// <param name="MinutosPorPaginaB">Tiempo máximo por página del modelo de visión (en CPU puede tardar varios minutos).</param>
public sealed record PreferenciaDeLectura(LectorElegido Lector, Uri DireccionB, string ModeloB, int MinutosPorPaginaB)
{
    /// <summary>Dirección del proveedor en la nube (https y externa). Null si no se configuró C.</summary>
    public Uri? DireccionC { get; init; }

    public string ModeloC { get; init; } = string.Empty;

    /// <summary>La clave, cifrada con la cuenta de Windows (nunca en claro en el archivo).</summary>
    public string? ClaveCifradaC { get; init; }

    /// <summary>El abogado marcó el aviso de que las imágenes salen de la PC (ADR 0014 y 0019).</summary>
    public bool AvisoAceptadoC { get; init; }

    /// <summary>Si C está completa: sin todo esto, nunca se manda nada.</summary>
    public bool NubeConfigurada => DireccionC is not null && !string.IsNullOrWhiteSpace(ModeloC) && ClaveCifradaC is not null && AvisoAceptadoC;

    /// <summary>Lo que necesita el proveedor externo, con la clave ya descifrada.</summary>
    public ConfiguracionDelProveedor ConfiguracionC(string clave) => new(
        DireccionC ?? throw new InvalidOperationException("La opción C no está configurada."),
        ModeloC, clave, ConfiguracionDelProveedor.VentanaPorDefecto, TimeSpan.FromMinutes(MinutosPorPaginaB))
    {
        ExternoAceptado = AvisoAceptadoC,
    };

    public static PreferenciaDeLectura PorDefecto { get; } =
        new(LectorElegido.A, ConfiguracionDelProveedor.DireccionPorDefecto, string.Empty, 10);

    /// <summary>Lo que necesita el proveedor para hablar con el modelo de visión.</summary>
    public ConfiguracionDelProveedor ConfiguracionB => new(
        DireccionB, ModeloB, Clave: null, ConfiguracionDelProveedor.VentanaPorDefecto, TimeSpan.FromMinutes(MinutosPorPaginaB));
}

/// <summary>
/// Arma el lector elegido. Si B no tiene modelo, se usa A: nunca queda la carga sin lector. Con C, el lector de cada
/// página es A (para las que no se mandan); el envío lo hace <see cref="LecturaEnLaNube"/> con permiso.
/// </summary>
public sealed class FabricaDeLectores(IOcrLocal ocr, Func<ConfiguracionDelProveedor, IProveedorDeIA> crearProveedor)
{
    /// <summary>El proveedor en la nube para la opción C (con el aviso aceptado). Lo libera quien lo pide.</summary>
    public IProveedorDeIA ProveedorEnLaNube(PreferenciaDeLectura preferencia, string clave)
    {
        ArgumentNullException.ThrowIfNull(preferencia);
        if (!preferencia.NubeConfigurada)
        {
            throw new InvalidOperationException("La opción C no está configurada.");
        }

        return crearProveedor(preferencia.ConfiguracionC(clave));
    }

    public IOcrLocal OcrLocal => ocr;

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
