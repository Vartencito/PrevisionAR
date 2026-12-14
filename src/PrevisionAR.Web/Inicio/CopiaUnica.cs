namespace PrevisionAR.Web.Inicio;

/// <summary>
/// Nombres de las marcas de Windows ("mutex") que comparten el programa y su instalador (ADR 0015 y 0028). Tienen que
/// coincidir con instalador/PrevisionAR.iss (lo controla InstaladorTests).
/// </summary>
public static class CopiaUnica
{
    /// <summary>Existe mientras haya una copia del programa abierta. El instalador silencioso espera a que desaparezca.</summary>
    public const string MutexDelPrograma = @"Local\PrevisionAR-programa";

    /// <summary>Existe mientras corre el instalador (SetupMutex). El programa no arranca encima de una instalación.</summary>
    public const string MutexDelInstalador = "PrevisionAR-instalador";

    /// <summary>Señal que enciende la copia única cuando su servidor ya atiende (la espera una segunda copia).</summary>
    public const string SenalYaAtiende = @"Local\PrevisionAR-ya-atiende";
}
