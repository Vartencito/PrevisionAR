namespace PrevisionAR.Web.Inicio;

/// <summary>
/// Decide cuándo cerrar solo el programa (ADR 0028, decisión 8). Sin la ventana negra, el abogado deja de usarlo
/// cerrando el navegador: si pasan <see cref="ControlesSinPestanas"/> controles seguidos (uno por minuto) sin ninguna
/// pestaña conectada, el programa se cierra y, si hay una actualización pendiente, se instala.
/// Cuenta controles y no minutos de reloj: al despertar la PC de una suspensión, el primer control no cierra nada
/// aunque hayan pasado horas, y el navegador tiene tiempo de reconectarse. Código puro: no sabe de Blazor ni de relojes.
/// </summary>
public sealed class ControlDeCierre
{
    public const int ControlesPorDefecto = 10;

    private readonly Lock _cerrojo = new();
    private int _conectadas;
    private int _seguidosSinPestanas;

    public ControlDeCierre(int controlesSinPestanas = ControlesPorDefecto)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(controlesSinPestanas, 1);
        ControlesSinPestanas = controlesSinPestanas;
    }

    public int ControlesSinPestanas { get; }

    /// <summary>Se conectó (o reconectó) una pestaña: la cuenta vuelve a cero.</summary>
    public void Conectada()
    {
        lock (_cerrojo)
        {
            _conectadas++;
            _seguidosSinPestanas = 0;
        }
    }

    public void Desconectada()
    {
        lock (_cerrojo)
        {
            _conectadas = Math.Max(0, _conectadas - 1);
        }
    }

    /// <summary>Un control (uno por minuto). Devuelve true cuando corresponde cerrar el programa.</summary>
    public bool Control()
    {
        lock (_cerrojo)
        {
            if (_conectadas > 0)
            {
                _seguidosSinPestanas = 0;
                return false;
            }

            _seguidosSinPestanas++;
            return _seguidosSinPestanas >= ControlesSinPestanas;
        }
    }
}
