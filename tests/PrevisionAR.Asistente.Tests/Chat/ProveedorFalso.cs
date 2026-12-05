using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Chat;

/// <summary>Responde con textos fijos por orden, cuenta los pedidos y guarda el último (ADR 0017, decisión 7).</summary>
internal sealed class ProveedorFalso(bool esExterno = false, params RespuestaDelModelo[] respuestas) : IProveedorDeIA
{
    private readonly Queue<RespuestaDelModelo> _respuestas = new(respuestas);

    public string Descripcion => esExterno ? "Externo: https://api.ejemplo.com/v1 (falso)" : "Local: http://127.0.0.1:11434/v1 (falso)";

    public bool EsExterno => esExterno;

    public int Pedidos { get; private set; }

    public PedidoAlModelo? UltimoPedido { get; private set; }

    public static ProveedorFalso Responde(params string[] textos) =>
        new(false, [.. textos.Select(t => new RespuestaDelModelo(t, "falso", 100))]);

    public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) =>
        Task.FromResult<EstadoDelProveedor>(new EstadoDelProveedor.Listo(["falso"]));

    public Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion)
    {
        Pedidos++;
        UltimoPedido = pedido;
        return Task.FromResult(_respuestas.Dequeue());
    }
}
