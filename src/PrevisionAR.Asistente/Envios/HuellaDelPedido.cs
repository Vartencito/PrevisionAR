using System.Security.Cryptography;
using System.Text;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Envios;

/// <summary>
/// Huella SHA-256 de un pedido al modelo (ADR 0019, decisión 4): el permiso del abogado vale para estos bytes exactos y
/// no para otros. Cubre la versión, las instrucciones, cada mensaje y cada imagen, con largos delante para que dos
/// pedidos distintos nunca den la misma secuencia. No depende del modelo ni de la dirección: la dirección la controla el permiso; el modelo lo elige el abogado en
/// Configuración y queda en el registro de cada envío.
/// </summary>
public static class HuellaDelPedido
{
    public static string De(PedidoAlModelo pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Texto(hash, pedido.VersionDeLasInstrucciones);
        Texto(hash, pedido.Instrucciones);
        Numero(hash, pedido.MaximoDeTokensDeRespuesta);
        Numero(hash, pedido.Mensajes.Count);
        foreach (var mensaje in pedido.Mensajes)
        {
            Numero(hash, (int)mensaje.Rol);
            Texto(hash, mensaje.Texto);
            Numero(hash, mensaje.Imagenes.Count);
            foreach (var imagen in mensaje.Imagenes)
            {
                Texto(hash, imagen.TipoMime);
                Bytes(hash, imagen.Bytes);
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void Texto(IncrementalHash hash, string texto) => Bytes(hash, Encoding.UTF8.GetBytes(texto));

    private static void Bytes(IncrementalHash hash, byte[] bytes)
    {
        Numero(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    private static void Numero(IncrementalHash hash, int numero)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes, numero);
        hash.AppendData(bytes);
    }
}
