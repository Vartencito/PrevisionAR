namespace PrevisionAR.Web.Reportes;

/// <param name="EnlaceMailto">Abre el programa de correo de la PC con el mensaje armado.</param>
/// <param name="EnlaceGmail">Abre el mensaje armado en Gmail (formato no oficial: puede dejar de funcionar).</param>
/// <param name="EnlaceOutlook">Abre el mensaje armado en Outlook.com (formato no oficial: puede dejar de funcionar).</param>
/// <param name="EntraEnElEnlace">
/// Falso si el mensaje es demasiado largo para un enlace: entonces los enlaces llevan un cuerpo corto que pide pegar
/// el texto, y la pantalla copia <see cref="Cuerpo"/> completo antes de abrir el correo. Nunca se corta en silencio.
/// </param>
public sealed record CorreoArmado(string Asunto, string Cuerpo, string EnlaceMailto, string EnlaceGmail, string EnlaceOutlook, bool EntraEnElEnlace);

/// <summary>
/// Arma el correo de "Reportar un problema" (ADR 0016): lo que escribió el abogado y la lista cerrada de
/// <see cref="DatosDelReporte"/>, nada más. La firma no admite casos ni datos del sistema. Código puro.
/// </summary>
public static class CorreoDeReporte
{
    /// <summary>Largo máximo de cada enlace, ya codificado: los programas de correo de Windows cortan los largos.</summary>
    public const int LargoMaximoDelEnlace = 1800;

    public const int LargoMaximoDelTexto = 3000;

    public const string CuerpoCorto = "Pegue aquí el texto que copió desde Previsión AR.";

    public const string Pie = "Enviado desde \"Reportar un problema\" de Previsión AR. Incluye solo lo que usted escribió y los datos de arriba; nada de su computadora ni de sus casos.";

    public static CorreoArmado Armar(TipoDeReporte tipo, string texto, DatosDelReporte datos)
    {
        var limpio = texto.ReplaceLineEndings("\n").Trim();
        if (limpio.Length > LargoMaximoDelTexto)
        {
            throw new ArgumentOutOfRangeException(nameof(texto), $"El texto supera los {LargoMaximoDelTexto} caracteres.");
        }

        var asunto = $"[Previsión AR] {tipo} – v{datos.VersionDelPrograma}";
        var cuerpo = $"""
            Tipo: {tipo}
            Fecha y hora: {datos.FechaYHoraComoTexto}
            Versión del programa: {datos.VersionDelPrograma}
            Pantalla: {datos.Pantalla}

            {limpio}

            --
            {Pie}
            """.ReplaceLineEndings("\n");

        var completo = Enlaces(asunto, cuerpo);
        var entra = completo.All(e => e.Length <= LargoMaximoDelEnlace);
        var enlaces = entra ? completo : Enlaces(asunto, CuerpoCorto);
        return new CorreoArmado(asunto, cuerpo, enlaces[0], enlaces[1], enlaces[2], entra);
    }

    // RFC 6068: espacios como %20 (no "+") y saltos de línea como %0D%0A.
    private static string Codificar(string texto) => Uri.EscapeDataString(texto.ReplaceLineEndings("\r\n"));

    private static string[] Enlaces(string asunto, string cuerpo)
    {
        var para = Codificar(DestinoDeReportes.Direccion);
        var a = Codificar(asunto);
        var c = Codificar(cuerpo);
        return
        [
            $"mailto:{DestinoDeReportes.Direccion}?subject={a}&body={c}",
            $"https://mail.google.com/mail/?view=cm&fs=1&to={para}&su={a}&body={c}",
            $"https://outlook.live.com/mail/0/deeplink/compose?to={para}&subject={a}&body={c}",
        ];
    }
}
