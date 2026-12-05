using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>Copia mínima del proveedor falso de Asistente.Tests, para la prueba de punta a punta (ADR 0017, decisión 7).</summary>
internal sealed class ProveedorFalso(string respuesta) : IProveedorDeIA
{
    public string Descripcion => "Local: falso";

    public bool EsExterno => false;

    public Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion) =>
        Task.FromResult<EstadoDelProveedor>(new EstadoDelProveedor.Listo(["falso"]));

    public Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion) =>
        Task.FromResult(new RespuestaDelModelo(respuesta, "falso", 100));
}
