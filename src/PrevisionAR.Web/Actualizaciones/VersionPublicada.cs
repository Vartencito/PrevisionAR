using System.Globalization;
using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Actualizaciones;

/// <summary>
/// Versión publicada "vX.Y.Z" (ADR 0015, decisión 3). Solo números: las etiquetas con sufijo ("v0.5.0-rc.1") son el
/// canal de prueba del responsable y no se distribuyen; tampoco las versiones de prueba del CI ("0.0.0-prueba.12").
/// </summary>
public readonly partial record struct VersionPublicada(int Mayor, int Menor, int Parche) : IComparable<VersionPublicada>
{
    public static bool operator <(VersionPublicada a, VersionPublicada b) => a.CompareTo(b) < 0;

    public static bool operator >(VersionPublicada a, VersionPublicada b) => a.CompareTo(b) > 0;

    public static bool operator <=(VersionPublicada a, VersionPublicada b) => a.CompareTo(b) <= 0;

    public static bool operator >=(VersionPublicada a, VersionPublicada b) => a.CompareTo(b) >= 0;

    /// <summary>Lee "v0.4.0" o "0.4.0". Cualquier otra forma (sufijos, dos o cuatro números, texto) no es una versión publicada.</summary>
    public static bool TryLeer(string? etiquetaOVersion, out VersionPublicada version)
    {
        version = default;
        var coincidencia = Forma().Match(etiquetaOVersion ?? "");
        if (!coincidencia.Success)
        {
            return false;
        }

        version = new VersionPublicada(Numero(coincidencia, 1), Numero(coincidencia, 2), Numero(coincidencia, 3));
        return true;
    }

    /// <summary>La etiqueta de GitHub: "v0.4.0".</summary>
    public string Etiqueta => $"v{this}";

    public int CompareTo(VersionPublicada otra) =>
        Mayor != otra.Mayor ? Mayor.CompareTo(otra.Mayor)
        : Menor != otra.Menor ? Menor.CompareTo(otra.Menor)
        : Parche.CompareTo(otra.Parche);

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Mayor}.{Menor}.{Parche}");

    private static int Numero(Match coincidencia, int grupo) => int.Parse(coincidencia.Groups[grupo].Value, CultureInfo.InvariantCulture);

    // [0-9] y no \d: \d acepta dígitos de otros alfabetos ("٤") que int.Parse no lee. \z y no $: $ acepta un salto final.
    [GeneratedRegex(@"^v?([0-9]{1,6})\.([0-9]{1,6})\.([0-9]{1,6})\z", RegexOptions.None, 1000)]
    private static partial Regex Forma();
}
