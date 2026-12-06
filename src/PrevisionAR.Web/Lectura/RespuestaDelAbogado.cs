namespace PrevisionAR.Web.Lectura;

/// <summary>
/// La espera de la confirmación de la opción C (ADR 0019, decisión 4): qué páginas acepta mandar el abogado, o null si
/// cancela. Si se cancela la lectura con el cuadro abierto, cuenta como "Cancelar": nunca queda colgada ni manda nada.
/// Vale una sola respuesta; las siguientes se ignoran.
/// </summary>
public sealed class RespuestaDelAbogado
{
    private readonly TaskCompletionSource<IReadOnlyCollection<int>?> _respuesta = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Las páginas marcadas (puede estar vacío: "Leer todo en esta PC").</summary>
    public void Enviar(IEnumerable<int> paginas)
    {
        ArgumentNullException.ThrowIfNull(paginas);
        _respuesta.TrySetResult([.. paginas]);
    }

    public void Cancelar() => _respuesta.TrySetResult(null);

    public async Task<IReadOnlyCollection<int>?> Esperar(CancellationToken cancelacion)
    {
        await using var alCancelar = cancelacion.Register(Cancelar);
        return await _respuesta.Task.ConfigureAwait(false);
    }
}
