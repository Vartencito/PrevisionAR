namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Lo que muestran el aviso de arriba y la pantalla "Configuración" (ADR 0015, decisión 8). Inmutable.</summary>
public abstract record EstadoDeLaActualizacion
{
    private EstadoDeLaActualizacion()
    {
    }

    /// <summary>Todavía no se comprobó en este arranque (espera unos segundos después de abrir).</summary>
    public sealed record SinComprobar : EstadoDeLaActualizacion;

    public sealed record NoConsulta(string Motivo) : EstadoDeLaActualizacion;

    public sealed record Comprobando : EstadoDeLaActualizacion;

    public sealed record SinNovedades(DateTime ComprobadoEl) : EstadoDeLaActualizacion;

    public sealed record Descargando(VersionPublicada Version) : EstadoDeLaActualizacion;

    /// <summary>Descargada y con la huella correcta: se instala al cerrar el programa.</summary>
    public sealed record Pendiente(VersionPublicada Version, string PaginaDeLaVersion) : EstadoDeLaActualizacion;

    /// <param name="Aviso">Si se muestra arriba de todas las pantallas (huella distinta); si no, solo en "Configuración".</param>
    public sealed record Fallo(string Mensaje, DateTime ComprobadoEl, bool Aviso = false) : EstadoDeLaActualizacion;
}
