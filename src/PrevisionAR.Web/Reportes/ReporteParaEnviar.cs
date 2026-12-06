using System.Text.Json;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Reportes;

/// <summary>
/// Lo que viaja al buzón de reportes (ADR 0018): el mismo asunto y el mismo cuerpo de la vista previa, más el correo
/// para responder si el abogado lo dejó. Nada más: la firma no admite casos ni datos del sistema. Código puro.
/// </summary>
/// <param name="ResponderA">Correo del abogado para contestarle, ya validado; null si no lo dejó.</param>
public sealed record ReporteParaEnviar(string Asunto, string Cuerpo, string? ResponderA)
{
    public const int LargoMaximoDelCorreo = 254;

    /// <summary>
    /// Registros de actividad que el abogado eligió adjuntar (ADR 0020), ya tapados y recortados con
    /// <see cref="RegistrosParaElReporte.Preparar"/>. Vacío si no los adjuntó: entonces el JSON es el de siempre.
    /// </summary>
    public IReadOnlyList<RegistroAdjunto> Registros { get; init; } = [];

    // Forma mínima de un correo (algo, arroba, dominio con punto), sin comas, punto y coma, comillas ni <>, que harían
    // de "Responder a" una lista de direcciones. La comprobación real es que la respuesta llegue. Igual en Codigo.gs.
    private static readonly Regex FormaDeCorreo = new(@"^[^@\s,;<>""]+@[^@\s,;<>""]+\.[^@\s,;<>""]+$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Arma el reporte desde el correo de la vista previa. Lanza ArgumentException si el correo para responder no es
    /// válido: la pantalla lo valida antes con <see cref="ValidarCorreo"/>.
    /// </summary>
    public static ReporteParaEnviar Desde(CorreoArmado correo, string? responderA)
    {
        ArgumentNullException.ThrowIfNull(correo);
        if (ValidarCorreo(responderA, out var limpio) is { } error)
        {
            throw new ArgumentException(error, nameof(responderA));
        }

        return new ReporteParaEnviar(correo.Asunto, correo.Cuerpo, limpio);
    }

    /// <summary>
    /// Valida el correo para responder. Vacío es válido (el reporte llega igual, sin forma de contestar). Devuelve el
    /// mensaje para mostrar, o null y el correo sin espacios (null si vino vacío).
    /// </summary>
    public static string? ValidarCorreo(string? correo, out string? limpio)
    {
        limpio = null;
        if (string.IsNullOrWhiteSpace(correo))
        {
            return null;
        }

        var recortado = correo.Trim();
        if (recortado.Length > LargoMaximoDelCorreo || !FormaDeCorreo.IsMatch(recortado))
        {
            return "Revise su correo: le falta algo (la arroba o el dominio, por ejemplo). Si no quiere dejarlo, borre el campo.";
        }

        limpio = recortado;
        return null;
    }

    /// <summary>El JSON que se envía: solo "asunto", "cuerpo" y, si hay, "responderA" y "registros" (ADR 0020).</summary>
    public string ComoJson()
    {
        var campos = new Dictionary<string, object> { ["asunto"] = Asunto, ["cuerpo"] = Cuerpo };
        if (ResponderA is not null)
        {
            campos["responderA"] = ResponderA;
        }

        if (Registros.Count > 0)
        {
            campos["registros"] = Registros.Select(r => new Dictionary<string, string> { ["nombre"] = r.Nombre, ["contenido"] = r.Contenido }).ToList();
        }

        return JsonSerializer.Serialize(campos);
    }
}
