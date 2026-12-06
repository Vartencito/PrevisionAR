using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Envios;

/// <summary>
/// Permiso del abogado para mandar contenidos concretos a un proveedor externo (ADR 0014 fase 4, ADR 0019 decisión 4).
/// Lo crea la pantalla de confirmación cuando el abogado toca "Enviar", con los pedidos que vio. Vale solo para ese
/// destino y esos pedidos (por su huella), y solo mientras dura esa lectura: no se guarda ni se reutiliza. La próxima
/// lectura vuelve a preguntar.
/// </summary>
public sealed class PermisoDeEnvio
{
    private readonly HashSet<string> _huellas;

    private PermisoDeEnvio(Uri destino, HashSet<string> huellas)
    {
        Destino = destino;
        _huellas = huellas;
    }

    /// <summary>La dirección a la que el abogado aceptó mandar.</summary>
    public Uri Destino { get; }

    public int CantidadDePedidos => _huellas.Count;

    /// <summary>Solo lo llama la confirmación del abogado. Sin pedidos no hay permiso.</summary>
    public static PermisoDeEnvio Conceder(Uri destino, IEnumerable<PedidoAlModelo> pedidos)
    {
        ArgumentNullException.ThrowIfNull(destino);
        ArgumentNullException.ThrowIfNull(pedidos);
        var huellas = pedidos.Select(HuellaDelPedido.De).ToHashSet(StringComparer.Ordinal);
        if (huellas.Count == 0)
        {
            throw new ArgumentException("Un permiso necesita al menos un pedido.", nameof(pedidos));
        }

        return new PermisoDeEnvio(destino, huellas);
    }

    /// <summary>Si este permiso cubre ese pedido para ese destino (misma dirección, mismos bytes).</summary>
    public bool Cubre(Uri destino, PedidoAlModelo pedido)
    {
        ArgumentNullException.ThrowIfNull(destino);
        ArgumentNullException.ThrowIfNull(pedido);
        return Uri.Compare(destino, Destino, UriComponents.AbsoluteUri, UriFormat.UriEscaped, StringComparison.Ordinal) == 0
            && _huellas.Contains(HuellaDelPedido.De(pedido));
    }
}
