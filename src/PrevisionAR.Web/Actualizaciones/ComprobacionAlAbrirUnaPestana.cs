using Microsoft.AspNetCore.Components.Server.Circuits;

namespace PrevisionAR.Web.Actualizaciones;

/// <summary>
/// Cada pestaña nueva (un circuito de Blazor) le pide al <see cref="Actualizador"/> que vuelva a comprobar si pasó la
/// espera: así el abogado que deja el programa abierto también recibe las versiones nuevas (ADR 0015 y 0028).
/// No espera la consulta: la pestaña abre igual.
/// </summary>
public sealed class ComprobacionAlAbrirUnaPestana(Actualizador actualizador, IHostApplicationLifetime vida) : CircuitHandler
{
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _ = actualizador.VolverAComprobarSiCorresponde(vida.ApplicationStopping);
        return Task.CompletedTask;
    }
}
