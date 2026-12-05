using System.Globalization;

namespace PrevisionAR.Web.Reportes;

/// <summary>
/// La lista cerrada de datos no sensibles que se agregan al reporte (ADR 0016, decisión 1, aprobada por el
/// responsable): fecha y hora, versión del programa y pantalla de origen. Agregar otro dato es una decisión de
/// privacidad del responsable: no se suma un campo acá sin su sí.
/// </summary>
public sealed record DatosDelReporte
{
    private const int LargoMaximoDeLaPantalla = 60;

    public DatosDelReporte(string versionDelPrograma, DateTime fechaYHora, string? pantalla)
    {
        VersionDelPrograma = versionDelPrograma;
        FechaYHora = fechaYHora;
        Pantalla = SoloLaRuta(pantalla);
    }

    public string VersionDelPrograma { get; }

    /// <summary>Hora local de la PC. La pasa la pantalla: el armado del correo no lee el reloj.</summary>
    public DateTime FechaYHora { get; }

    /// <summary>Solo la ruta ("/mis-casos"), sin parámetros: "?caso=12" podría señalar un caso.</summary>
    public string Pantalla { get; }

    /// <summary>
    /// Enlace del menú a "Reportar un problema" desde la pantalla actual (ruta relativa como la da Blazor, por ejemplo
    /// "casos?x=1"): lleva solo la ruta, nunca los parámetros.
    /// </summary>
    public static string EnlaceParaReportar(string rutaRelativa)
    {
        var ruta = SoloLaRuta(rutaRelativa);
        return ruta.StartsWith("/reportar", StringComparison.Ordinal) ? "reportar" : $"reportar?desde={Uri.EscapeDataString(ruta)}";
    }

    public string FechaYHoraComoTexto => FechaYHora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    // Acepta lo que da Blazor ("mis-casos?caso=3", "/mis-casos#x" o una dirección completa) y deja solo la ruta.
    // Cualquier cosa rara (letras fuera de a-z, 0-9, "-" y "/", o muy larga) se reemplaza por "/".
    private static string SoloLaRuta(string? pantalla)
    {
        if (string.IsNullOrWhiteSpace(pantalla))
        {
            return "/";
        }

        var ruta = pantalla.Trim();
        if (Uri.TryCreate(ruta, UriKind.Absolute, out var absoluta) && (absoluta.Scheme == Uri.UriSchemeHttp || absoluta.Scheme == Uri.UriSchemeHttps))
        {
            ruta = absoluta.AbsolutePath;
        }

        var corte = ruta.IndexOfAny(['?', '#']);
        if (corte >= 0)
        {
            ruta = ruta[..corte];
        }

        ruta = "/" + ruta.TrimStart('/');
        var esSimple = ruta.Length <= LargoMaximoDeLaPantalla
            && ruta.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '-' or '/');
        return esSimple ? ruta : "/";
    }
}
