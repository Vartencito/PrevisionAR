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

    /// <summary>Si la próxima lectura usaría el proveedor en internet (opción C, con su permiso en cada envío).</summary>
    public bool UsaInternet => Lector == LectorElegido.C && NubeConfigurada;

    /// <summary>Para los mensajes de la pantalla ("con el ..."). C sin configurar se muestra como A, que es lo que se usa.</summary>
    public string Descripcion => Lector switch
    {
        LectorElegido.B when !string.IsNullOrWhiteSpace(ModeloB) => $"modelo de visión {ModeloB} (en esta PC)",
        LectorElegido.C when NubeConfigurada => $"modelo {ModeloC} en internet (con su permiso)",
        _ => "lector de texto de Windows (en esta PC)",
    };

    /// <summary>Si C está completa: sin todo esto, nunca se manda nada.</summary>
    public bool NubeConfigurada => DireccionC is not null && !string.IsNullOrWhiteSpace(ModeloC) && ClaveCifradaC is not null && AvisoAceptadoC;

    /// <summary>
    /// Lo que necesita el proveedor externo, con la clave ya descifrada. El tiempo máximo por página es el mismo que el
    /// de B (Configuración tiene un solo campo de minutos): un proveedor en internet suele responder mucho antes.
    /// </summary>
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

    /// <summary>
    /// "Probar" de la opción C: pide la lista de modelos al proveedor (con la clave, sin imágenes ni datos) y revisa que
    /// el lector de Windows esté, porque sin él no se puede recortar y no se manda nada.
    /// </summary>
    public async Task<EstadoDelLector> ComprobarLaNube(PreferenciaDeLectura preferencia, string clave, CancellationToken cancelacion)
    {
        if (ocr.Estado is EstadoDelLector.NoDisponible sinOcr)
        {
            return new EstadoDelLector.NoDisponible(
                "La opción C necesita el lector de texto de Windows para recortar las fotos antes de mandarlas. " + sinOcr.Motivo, sinOcr.Pasos);
        }

        // Para probar antes de guardar: alcanza con dirección, modelo y aviso (la clave cifrada todavía no existe).
        if (preferencia.DireccionC is null || string.IsNullOrWhiteSpace(preferencia.ModeloC) || !preferencia.AvisoAceptadoC)
        {
            return new EstadoDelLector.NoDisponible("Complete la dirección, el modelo y el aviso de la opción C.", []);
        }

        var proveedor = crearProveedor(preferencia.ConfiguracionC(clave));
        try
        {
            return EstadoDeLaNube(await proveedor.Comprobar(cancelacion).ConfigureAwait(false));
        }
        finally
        {
            (proveedor as IDisposable)?.Dispose();
        }
    }

    /// <summary>Traduce lo que respondió el proveedor en internet a palabras para el abogado.</summary>
    public static EstadoDelLector EstadoDeLaNube(EstadoDelProveedor estado) => estado switch
    {
        EstadoDelProveedor.Listo => new EstadoDelLector.Listo(),
        EstadoDelProveedor.FaltaElModelo falta => new EstadoDelLector.NoDisponible(
            $"El proveedor no tiene un modelo llamado {falta.Modelo}.", ["Revise el nombre exacto del modelo en la página del proveedor."]),
        EstadoDelProveedor.SinServidor => new EstadoDelLector.NoDisponible(
            "No se pudo conectar con el proveedor.", ["Revise la dirección y su conexión a internet, y vuelva a probar."]),
        EstadoDelProveedor.ExternoNoHabilitado => new EstadoDelLector.NoDisponible("Falta marcar el aviso del proveedor en internet.", []),
        EstadoDelProveedor.Fallo fallo => new EstadoDelLector.NoDisponible(fallo.Mensaje, ["Si el proveedor rechazó la clave, revísela y vuelva a escribirla."]),
        _ => new EstadoDelLector.NoDisponible("Estado del proveedor desconocido.", []),
    };

    /// <summary>
    /// El lector para leer ahora. Si eligió B y no se puede usar (Ollama cerrado, el modelo no lee imágenes), lee con
    /// A, que también trabaja en la PC, y devuelve el aviso: así el PRPA se lee "a la primera" (pedido del responsable,
    /// 12/12/2026). Con C no se cambia nunca solo: ahí las imágenes salen de la PC y rige su propio permiso.
    /// </summary>
    public async Task<(ILectorDeImagenes Lector, string? Aviso)> CrearParaLeer(PreferenciaDeLectura preferencia, CancellationToken cancelacion)
    {
        var elegido = Crear(preferencia);
        if (preferencia.Lector != LectorElegido.B || elegido is LectorConOcrLocal || ocr.Estado is not EstadoDelLector.Listo)
        {
            return (elegido, null);
        }

        if (await elegido.Comprobar(cancelacion).ConfigureAwait(false) is not EstadoDelLector.NoDisponible problema)
        {
            return (elegido, null);
        }

        var deWindows = new LectorConOcrLocal(ocr);
        return (deWindows, $"No se pudo usar el {elegido.Descripcion}: {problema.Motivo.TrimEnd('.')}. Se leyó con el {deWindows.Descripcion}. " +
                           "Si no va a usar el modelo de visión, elija la opción A en Configuración y este aviso no aparece más.");
    }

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
