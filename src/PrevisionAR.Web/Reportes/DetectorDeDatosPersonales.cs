using System.Text.RegularExpressions;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Reportes;

public enum TipoDeDatoPersonal
{
    CuilOCuit,
    Dni,
    Correo,
    Telefono,
}

/// <param name="Inicio">Posición en el texto, para mostrar y tapar el fragmento.</param>
public sealed record DatoPersonalDetectado(TipoDeDatoPersonal Tipo, int Inicio, int Largo, string Fragmento);

/// <summary>
/// Busca en el texto de un reporte cosas que parecen datos personales de clientes (ADR 0016, decisión 2), para
/// advertir antes de enviar. No detecta nombres (no hay forma confiable): eso lo cubre el aviso de la pantalla.
/// Prefiere no molestar: importes, fechas, rangos de años y números de normas no avisan. Código puro.
/// </summary>
public static partial class DetectorDeDatosPersonales
{
    public const string Reemplazo = "[dato quitado]";

    // Un celular o fijo argentino completo tiene 10 dígitos (11 1234-5678, 0351 423-4567 sin el 0). Con "tel" o
    // "cel" delante alcanza con 8: es claramente un teléfono aunque esté incompleto.
    private const int DigitosDeUnTelefono = 10;
    private const int DigitosDeUnTelefonoConPalabra = 8;

    public static IReadOnlyList<DatoPersonalDetectado> Buscar(string texto)
    {
        var encontrados = new List<DatoPersonalDetectado>();

        // El orden importa: lo que ya se tomó como correo o CUIL no se vuelve a tomar como teléfono o DNI.
        Agregar(encontrados, Correo().Matches(texto).Select(m => Dato(TipoDeDatoPersonal.Correo, m)));
        Agregar(encontrados, Cuil().Matches(texto)
            .Where(m => ValidacionDeCuit.EsValido(SoloDigitos(m.Value)))
            .Select(m => Dato(TipoDeDatoPersonal.CuilOCuit, m)));
        Agregar(encontrados, DniConPalabra().Matches(texto).Select(m => Dato(TipoDeDatoPersonal.Dni, m.Groups["numero"])));
        Agregar(encontrados, DniConPuntos().Matches(texto).Select(m => Dato(TipoDeDatoPersonal.Dni, m)));
        Agregar(encontrados, Telefono().Matches(texto)
            .Where(m => EsTelefono(texto, m))
            .Select(m => Dato(TipoDeDatoPersonal.Telefono, m)));

        return encontrados.OrderBy(d => d.Inicio).ToList();
    }

    /// <summary>Reemplaza cada fragmento detectado por "[dato quitado]" y deja el resto idéntico.</summary>
    public static string Tapar(string texto, IReadOnlyList<DatoPersonalDetectado> detectados)
    {
        var resultado = texto;
        foreach (var dato in detectados.OrderByDescending(d => d.Inicio))
        {
            resultado = resultado.Remove(dato.Inicio, dato.Largo).Insert(dato.Inicio, Reemplazo);
        }

        return resultado;
    }

    private static void Agregar(List<DatoPersonalDetectado> encontrados, IEnumerable<DatoPersonalDetectado> nuevos)
    {
        foreach (var nuevo in nuevos)
        {
            var seSuperpone = encontrados.Any(d => nuevo.Inicio < d.Inicio + d.Largo && d.Inicio < nuevo.Inicio + nuevo.Largo);
            if (!seSuperpone)
            {
                encontrados.Add(nuevo);
            }
        }
    }

    private static DatoPersonalDetectado Dato(TipoDeDatoPersonal tipo, Capture captura) =>
        new(tipo, captura.Index, captura.Length, captura.Value);

    private static string SoloDigitos(string texto) => new(texto.Where(char.IsAsciiDigit).ToArray());

    // Un teléfono: 10 o más dígitos que empiezan como un número argentino (+54, 0, 11, 15), o 8 o más después de
    // "tel", "cel", "celular" o "whatsapp". No cuentan las fechas ("01-02-2020"), los rangos de fechas o de años
    // ("2010-2015", "11 2020 2021") ni los números seguidos de "pesos".
    private static bool EsTelefono(string texto, Match candidato)
    {
        var valor = candidato.Value;
        if (FechaDentro().IsMatch(valor) || AniosDentro().Count(valor) >= 2 || SiguenPesos().IsMatch(texto[(candidato.Index + candidato.Length)..]))
        {
            return false;
        }

        var digitos = SoloDigitos(valor).Length;
        if (PalabraDeTelefonoAlFinal().IsMatch(texto[..candidato.Index]))
        {
            return digitos >= DigitosDeUnTelefonoConPalabra;
        }

        var sinParentesis = valor.TrimStart('(', ' ');
        var empiezaComoTelefono = sinParentesis.StartsWith("+54", StringComparison.Ordinal)
            || sinParentesis.StartsWith('0')
            || sinParentesis.StartsWith("11", StringComparison.Ordinal)
            || sinParentesis.StartsWith("15", StringComparison.Ordinal);
        return empiezaComoTelefono && digitos >= DigitosDeUnTelefono;
    }

    [GeneratedRegex(@"[\w.+\-]+@[\w\-]+(\.[\w\-]+)+", RegexOptions.None, 1000)]
    private static partial Regex Correo();

    // 11 dígitos, con guiones, espacios o puntos opcionales: 20-12345678-6, 20123456786, 20-12.345.678-6.
    [GeneratedRegex(@"(?<![\d.,])\d{2}[\- ]?\d{2}\.?\d{3}\.?\d{3}[\- ]?\d(?!\d|[.,]\d)", RegexOptions.None, 1000)]
    private static partial Regex Cuil();

    // "LE" y "LC" solo en mayúsculas: en minúsculas "le" es una palabra común ("se le 12345678").
    [GeneratedRegex(@"\b(DNI|D\.N\.I\.?|documento|(?-i:LE|LC)|L\.E\.|L\.C\.)\s*(n[°º.]?|nro\.?|n[uú]mero)?\s*:?\s*(?<numero>\d{1,2}\.?\d{3}\.?\d{3})(?!\d|[.,]\d)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex DniConPalabra();

    // 12.345.678 o 7.654.321 sueltos, salvo que sean importes: "$ 1.234.567", "1.234.567,89" o "1.500.000 pesos".
    [GeneratedRegex(@"(?<![\d.,]|\$\s{0,2})\d{1,2}\.\d{3}\.\d{3}(?!\d|[.,]\d|\s*(?i:pesos|ars)\b)", RegexOptions.None, 1000)]
    private static partial Regex DniConPuntos();

    [GeneratedRegex(@"(?<![\w+])\+?\(?\d[\d \-()]{6,}\d(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex Telefono();

    [GeneratedRegex(@"(?<!\d)(\d{1,2}-\d{1,2}-\d{4}|\d{4}-\d{1,2}-\d{1,2})(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex FechaDentro();

    [GeneratedRegex(@"(?<!\d)(19|20)\d{2}(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex AniosDentro();

    [GeneratedRegex(@"^\s*(pesos|ars)\b", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex SiguenPesos();

    [GeneratedRegex(@"\b(tel|tel[eé]fono|cel|celular|whatsapp|wsp)\b\.?\s*:?\s*$", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex PalabraDeTelefonoAlFinal();
}
