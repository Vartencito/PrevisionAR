namespace PrevisionAR.Asistente.Proveedores;

/// <summary>
/// Decide si una dirección es de esta misma PC (ADR 0014). Solo cuentan 127.0.0.1, ::1 y localhost: cualquier otra,
/// incluso de la red de la oficina (192.168.x.x), es externa porque los datos salen de la PC del abogado.
/// </summary>
public static class DireccionesLocales
{
    public static bool EsLocal(Uri direccion)
    {
        ArgumentNullException.ThrowIfNull(direccion);
        if (!direccion.IsAbsoluteUri || (direccion.Scheme != Uri.UriSchemeHttp && direccion.Scheme != Uri.UriSchemeHttps))
        {
            return false;
        }

        return direccion.HostNameType switch
        {
            UriHostNameType.IPv4 => direccion.Host == "127.0.0.1",
            UriHostNameType.IPv6 => direccion.Host == "[::1]",
            UriHostNameType.Dns => string.Equals(direccion.Host, "localhost", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }
}
