using Microsoft.AspNetCore.Components.Server.Circuits;
using PrevisionAR.Web.Registro;

namespace PrevisionAR.Web.Inicio;

/// <summary>Cuenta las pestañas conectadas para <see cref="ControlDeCierre"/> (cada pestaña de Blazor es un circuito).</summary>
public sealed class ContadorDePestanas(ControlDeCierre control) : CircuitHandler
{
    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        control.Conectada();
        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        control.Desconectada();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Una vez por minuto pregunta a <see cref="ControlDeCierre"/> y, si corresponde, cierra el programa como lo haría el
/// botón "Cerrar Previsión AR": el cierre ordenado lanza la actualización pendiente (ADR 0015 y 0028).
/// </summary>
public sealed class CierreSinPestanas(ControlDeCierre control, IHostApplicationLifetime vida, ILogger<CierreSinPestanas> registro, TimeProvider? reloj = null)
    : BackgroundService
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var cada = new PeriodicTimer(Intervalo, reloj ?? TimeProvider.System);
        try
        {
            while (await cada.WaitForNextTickAsync(stoppingToken))
            {
                if (control.Control())
                {
                    registro.CierreSinPestanas(control.ControlesSinPestanas);
                    vida.StopApplication();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // El programa se está cerrando por otro motivo.
        }
    }
}
