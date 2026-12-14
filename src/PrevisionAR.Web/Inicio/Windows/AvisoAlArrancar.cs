using System.Runtime.InteropServices;

namespace PrevisionAR.Web.Inicio.Windows;

/// <summary>
/// Cuadro de mensaje de Windows para los problemas que impiden abrir el programa (ADR 0028, decisión 4). Sin la ventana
/// negra, es la única forma de que el abogado se entere. Única API de Windows fuera de Lectura/Windows/ (lo controla
/// PlataformaWindowsTests). Sin WinForms: una sola función de user32.dll.
/// </summary>
public static partial class AvisoAlArrancar
{
    private const uint Aceptar = 0x0;
    private const uint IconoDeError = 0x10;
    private const uint IconoDeInformacion = 0x40;

    public static void Error(string mensaje) => Mostrar(mensaje, IconoDeError);

    public static void Informacion(string mensaje) => Mostrar(mensaje, IconoDeInformacion);

    private static void Mostrar(string mensaje, uint icono)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            _ = MessageBoxW(IntPtr.Zero, mensaje, "Previsión AR", Aceptar | icono);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Sin escritorio (por ejemplo, en un servidor): el mensaje queda solo en el registro de actividad.
        }
    }

#pragma warning disable SYSLIB1054 // LibraryImport pediría AllowUnsafeBlocks en todo el proyecto por una sola función.
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(IntPtr ventana, string texto, string titulo, uint tipo);
#pragma warning restore SYSLIB1054
}
