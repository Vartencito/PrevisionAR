using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Chat;

/// <summary>
/// Encuentra, sin IA, los casos que el abogado nombra en la pregunta (ADR 0017, decisión 2): por alias ("C7") o por
/// referencia ("¿qué pasa con Perez?" encuentra "Pérez"). Sin mayúsculas ni acentos, palabra completa y solo
/// referencias de 4 letras o más (con menos, "Ana" aparecería en cualquier pregunta). En el orden en que aparecen.
/// </summary>
public static partial class CasosNombrados
{
    public const int LetrasMinimasDeLaReferencia = 4;

    public static IReadOnlyList<long> Buscar(string pregunta, IReadOnlyList<CasoParaElChat> casos)
    {
        ArgumentNullException.ThrowIfNull(pregunta);
        ArgumentNullException.ThrowIfNull(casos);
        var texto = $" {Normalizar(pregunta)} ";
        var encontrados = new List<(int Posicion, long Id)>();
        foreach (var caso in casos.Where(c => c.Id is not null))
        {
            var posiciones = new List<int>();
            var alias = Regex.Match(texto, $@"(?<![\p{{L}}\d]){Regex.Escape(Normalizar(caso.Alias))}(?![\p{{L}}\d])", RegexOptions.None, TimeSpan.FromSeconds(1));
            if (alias.Success)
            {
                posiciones.Add(alias.Index);
            }

            var referencia = Normalizar(caso.Caso?.Referencia ?? string.Empty);
            if (referencia.Count(char.IsLetter) >= LetrasMinimasDeLaReferencia)
            {
                var indice = texto.IndexOf($" {referencia} ", StringComparison.Ordinal);
                if (indice >= 0)
                {
                    posiciones.Add(indice);
                }
            }

            if (posiciones.Count > 0)
            {
                encontrados.Add((posiciones.Min(), caso.Id!.Value));
            }
        }

        return [.. encontrados.OrderBy(e => e.Posicion).ThenBy(e => e.Id).Select(e => e.Id)];
    }

    /// <summary>Minúsculas, sin acentos, con la puntuación como espacio y los espacios juntados en uno.</summary>
    public static string Normalizar(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        foreach (var letra in descompuesto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(letra);
            if (categoria == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            resultado.Append(char.IsLetterOrDigit(letra) ? char.ToLowerInvariant(letra) : ' ');
        }

        return Espacios().Replace(resultado.ToString(), " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();
}
