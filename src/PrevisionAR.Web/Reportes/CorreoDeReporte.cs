namespace PrevisionAR.Web.Reportes;

/// <param name="Mailto">Abre el programa de correo de la PC con el mensaje armado.</param>
/// <param name="Gmail">Abre el mensaje armado en Gmail (formato no oficial: puede dejar de funcionar).</param>
/// <param name="Outlook">Abre el mensaje armado en Outlook.com (formato no oficial: puede dejar de funcionar).</param>
public sealed record EnlacesDelCorreo(string Mailto, string Gmail, string Outlook)
{
    public bool EntranEn(int largoMaximo) => Mailto.Length <= largoMaximo && Gmail.Length <= largoMaximo && Outlook.Length <= largoMaximo;
}

/// <param name="EntraEnElEnlace">
/// Falso si el mensaje es demasiado largo para un enlace: entonces los enlaces llevan un cuerpo corto que pide pegar
/// el texto, y la pantalla copia <see cref="Cuerpo"/> completo antes de abrir el correo. Nunca se corta en silencio.
/// </param>
public sealed record CorreoArmado(string Asunto, string Cuerpo, EnlacesDelCorreo Enlaces, bool EntraEnElEnlace);

/// <summary>
/// Arma el correo de "Reportar un problema" (ADR 0016): lo que escribió el abogado y la lista cerrada de
/// <see cref="DatosDelReporte"/>, nada más. La firma no admite casos ni datos del sistema. Código puro.
/// </summary>
public static class CorreoDeReporte
{
    /// <summary>Largo máximo de cada enlace, ya codificado: los programas de correo de Windows cortan los largos.</summary>
    public const int LargoMaximoDelEnlace = 1800;

    /// <summary>
    /// Lo que deja escribir la pantalla. <see cref="Armar"/> no lo exige: "Tapar y continuar" puede alargar un poco el
    /// texto ("[dato quitado]" ocupa más que un DNI corto) y eso no tiene que impedir el envío.
    /// </summary>
    public const int LargoMaximoDelTexto = 3000;

    public const string CuerpoCorto = "Pegue aquí el texto que copió desde Previsión AR.";

    public const string Pie = "Enviado desde \"Reportar un problema\" de Previsión AR. Incluye solo lo que usted escribió y los datos de arriba; nada de su computadora ni de sus casos.";

    public static CorreoArmado Armar(TipoDeReporte tipo, string texto, DatosDelReporte datos)
    {
        var limpio = texto.ReplaceLineEndings("\n").Trim();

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

        var completos = ArmarEnlaces(asunto, cuerpo);
        var entra = completos.EntranEn(LargoMaximoDelEnlace);
        return new CorreoArmado(asunto, cuerpo, entra ? completos : ArmarEnlaces(asunto, CuerpoCorto), entra);
    }

    // RFC 6068: espacios como %20 (no "+") y saltos de línea como %0D%0A.
    private static string Codificar(string texto) => Uri.EscapeDataString(texto.ReplaceLineEndings("\r\n"));

    private static EnlacesDelCorreo ArmarEnlaces(string asunto, string cuerpo)
    {
        var destinatario = Codificar(DestinoDeReportes.Direccion);
        var asuntoCodificado = Codificar(asunto);
        var cuerpoCodificado = Codificar(cuerpo);
        return new EnlacesDelCorreo(
            Mailto: $"mailto:{DestinoDeReportes.Direccion}?subject={asuntoCodificado}&body={cuerpoCodificado}",
            Gmail: $"https://mail.google.com/mail/?view=cm&fs=1&to={destinatario}&su={asuntoCodificado}&body={cuerpoCodificado}",
            Outlook: $"https://outlook.live.com/mail/0/deeplink/compose?to={destinatario}&subject={asuntoCodificado}&body={cuerpoCodificado}");
    }
}
