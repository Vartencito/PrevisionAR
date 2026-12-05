namespace PrevisionAR.Web.Reportes;

/// <summary>
/// Casilla a la que llegan los reportes (ADR 0016, decisión 3). Es una casilla dedicada que eligió el responsable
/// (no la personal) y queda a la vista en el código público. Es el ÚNICO lugar de la Web con una dirección de correo
/// (lo controla un test de arquitectura). Si cambia, conviene que la vieja siga recibiendo un tiempo.
/// </summary>
public static class DestinoDeReportes
{
    public const string Direccion = "tyeeuwialzxcmn@gmail.com";
}
