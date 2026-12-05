namespace PrevisionAR.Web.Guardado;

/// <summary>
/// Copia de seguridad que eligió el abogado, ya revisada y guardada en un archivo de paso de la carpeta de datos, a la
/// espera de que confirme. La pantalla nunca ve la ruta: solo la revisión. Al descartarla (Dispose) o restaurarla, el
/// archivo de paso se borra; si el programa se cierra antes, lo borra <see cref="BaseDeCasos.BorrarTemporales"/>.
/// </summary>
public sealed class CopiaRecibida : IDisposable
{
    internal CopiaRecibida(string? ruta, RevisionDeRespaldo revision)
    {
        Ruta = ruta;
        Revision = revision;
    }

    public RevisionDeRespaldo Revision { get; }

    /// <summary>Archivo de paso; nulo si la copia no sirve o ya se usó.</summary>
    internal string? Ruta { get; private set; }

    public void Dispose()
    {
        if (Ruta is not null)
        {
            BaseDeCasos.BorrarSinFallar(Ruta);
            Ruta = null;
        }
    }
}
