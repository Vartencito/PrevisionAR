namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Lo cargado en "Control del detalle" mientras el programa está abierto, para que no se pierda al ir a otra pestaña y
/// volver (pedido del responsable, 12/12/2026). Vive solo en memoria, una por ventana del navegador (servicio "scoped"
/// de Blazor): nunca va a disco, y al cerrar la ventana o recargarla (F5) empieza vacía. Cada bloque guarda su estado
/// al salir de la pantalla y lo recupera al volver, con su propio tipo de clave.
/// </summary>
public sealed class MemoriaDeLaPantalla
{
    private readonly Dictionary<Type, object> _estados = [];

    public void Guardar<T>(T estado) where T : class
    {
        ArgumentNullException.ThrowIfNull(estado);
        _estados[typeof(T)] = estado;
    }

    /// <summary>El último estado guardado de ese tipo, o null si todavía no se guardó ninguno.</summary>
    public T? Recuperar<T>() where T : class => _estados.TryGetValue(typeof(T), out var estado) ? (T)estado : null;

    /// <summary>Olvida todo (por ejemplo, para empezar un caso nuevo).</summary>
    public void Vaciar() => _estados.Clear();
}
