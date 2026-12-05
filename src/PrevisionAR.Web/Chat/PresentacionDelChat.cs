using System.Globalization;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Chat;

/// <summary>Un pedazo de una respuesta: texto suelto o un alias de caso que la pantalla muestra con su referencia.</summary>
/// <param name="Texto">Lo que se ve tal cual ("C12" o un tramo de texto).</param>
/// <param name="EsAlias">Si es un alias de la tabla de esa pregunta.</param>
/// <param name="Referencia">La referencia del caso ("carpeta 123"); nula en el texto suelto o si el caso no tiene referencia.</param>
/// <param name="Enlace">"/?caso=12" para abrir el caso guardado; nulo en el texto suelto y en el caso sin guardar.</param>
public sealed record SegmentoDeRespuesta(string Texto, bool EsAlias, string? Referencia, string? Enlace);

/// <summary>
/// Textos y armado de lo que se ve en el chat (ADR 0017, decisiones 1 y 4). Puro: lo usa ChatDelAsistente.razor y se
/// prueba sin pantalla.
/// </summary>
public static partial class PresentacionDelChat
{
    public const string AvisoDeDescarte =
        "La respuesta del asistente mencionaba números o normas que no figuran en los resultados del programa (por ejemplo, un cálculo propio). Por seguridad no se muestra. Reformule la pregunta o consulte el informe.";

    public const string TocarCalcular =
        "Toque Calcular antes de preguntar, para que el asistente vea los mismos resultados que usted.";

    public const string Pensando =
        "El asistente está pensando. En una PC sin placa de video puede tardar uno o dos minutos.";

    public const string Cancelado = "Pregunta cancelada. No se mostró ninguna respuesta.";

    /// <summary>La pregunta del atajo "Explicar este informe". Sin números: así no habilita ninguno en el control.</summary>
    public const string ExplicarEsteInforme =
        "Explique este informe en lenguaje claro: qué servicios se computaron, si cumple los requisitos de la PBU y qué avisos tiene.";

    public static string PieDeRespuesta(string? modelo) =>
        $"Respuesta de IA ({(string.IsNullOrWhiteSpace(modelo) ? "modelo desconocido" : modelo)}). Sus números y normas figuran en los resultados del programa. No es un criterio jurídico.";

    /// <summary>"Usando: Local: http://127.0.0.1:11434/v1 (llama3.2:3b)".</summary>
    public static string Usando(string descripcionDelProveedor) => $"Usando: {descripcionDelProveedor}";

    /// <summary>"Se usó: detalle de C12, índice de 42 casos y resumen de 30 de 41 casos."</summary>
    public static string SeUso(IReadOnlyList<string> incluido)
    {
        ArgumentNullException.ThrowIfNull(incluido);
        if (incluido.Count == 0)
        {
            return "Se usó: ningún caso (no hay casos guardados ni caso calculado en pantalla).";
        }

        var partes = incluido.Select(MinusculaInicial).ToList();
        var lista = partes.Count == 1 ? partes[0] : $"{string.Join(", ", partes.Take(partes.Count - 1))} y {partes[^1]}";
        return $"Se usó: {lista}.";
    }

    /// <summary>Tiempo de espera como "0:07" o "1:42".</summary>
    public static string TiempoTranscurrido(TimeSpan tiempo)
    {
        var total = (int)Math.Max(0, Math.Floor(tiempo.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:00}");
    }

    /// <summary>
    /// Parte la respuesta en texto suelto y alias de casos ("C12", "Actual") que figuran en la tabla de alias de esa
    /// pregunta. La tabla nunca va al modelo: los nombres se ponen solo en pantalla (ADR 0017, decisión 5).
    /// </summary>
    public static IReadOnlyList<SegmentoDeRespuesta> Segmentos(string texto, IReadOnlyDictionary<string, string> alias)
    {
        ArgumentNullException.ThrowIfNull(texto);
        ArgumentNullException.ThrowIfNull(alias);
        var segmentos = new List<SegmentoDeRespuesta>();
        var desde = 0;
        foreach (Match m in AliasDeCaso().Matches(texto))
        {
            if (!alias.TryGetValue(m.Value, out var referencia))
            {
                continue;
            }

            if (m.Index > desde)
            {
                segmentos.Add(new SegmentoDeRespuesta(texto[desde..m.Index], false, null, null));
            }

            var enlace = m.Groups["id"].Success ? $"/?caso={m.Groups["id"].Value}" : null;
            segmentos.Add(new SegmentoDeRespuesta(m.Value, true, string.IsNullOrWhiteSpace(referencia) ? null : referencia, enlace));
            desde = m.Index + m.Length;
        }

        if (desde < texto.Length)
        {
            segmentos.Add(new SegmentoDeRespuesta(texto[desde..], false, null, null));
        }

        return segmentos;
    }

    private static string MinusculaInicial(string texto) =>
        texto.Length > 1 && char.IsUpper(texto[0]) && !char.IsUpper(texto[1]) ? char.ToLowerInvariant(texto[0]) + texto[1..] : texto;

    // "C" y cifras pegadas (alias de un caso guardado) o "Actual" (el caso sin guardar), como palabra entera.
    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:C(?<id>\d+)|Actual)(?![\p{L}\p{N}])", RegexOptions.CultureInvariant)]
    private static partial Regex AliasDeCaso();
}
