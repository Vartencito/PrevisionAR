namespace PrevisionAR.Asistente.Envios;

/// <summary>
/// Permiso del abogado para mandar un contenido concreto a un proveedor externo (ADR 0014, fase 4; ADR 0017, fase externa).
/// Todavía no se puede crear: el envío afuera no está habilitado. Existe para que la interfaz del proveedor no cambie
/// cuando llegue esa fase.
/// </summary>
public sealed class PermisoDeEnvio
{
    private PermisoDeEnvio()
    {
    }
}
