using System.Text.RegularExpressions;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Lectura;

/// <summary>Qué documento se lee: cambia cómo se reconocen los renglones de la tabla.</summary>
public enum TipoDeDocumento
{
    /// <summary>Fechas "dd.mm.aaaa" (detalle de remuneraciones del PRPA).</summary>
    Prpa,

    /// <summary>Fechas "dd/mm/aaaa" (historia laboral de ANSES).</summary>
    HistoriaLaboral,
}

/// <summary>Rectángulo de la imagen, en píxeles.</summary>
public sealed record ZonaDeRecorte(int Izquierda, int Arriba, int Ancho, int Alto);

/// <summary>La zona a mandar, o por qué la página no se manda (y se lee con el lector de Windows, en la PC).</summary>
public sealed record RecorteCalculado(ZonaDeRecorte? Zona, string? MotivoParaNoMandar);

/// <summary>
/// Decide qué parte de la foto de una página puede salir de la PC con la opción C (ADR 0019, decisión 5): solo la tabla,
/// del primer al último renglón con fecha, con un margen chico. El encabezado (nombre, CUIL, beneficio) queda afuera.
/// Si dentro de la zona aparece algo con forma de CUIL de persona o de DNI, la página no se manda. Puro y sin IA.
/// Límite conocido: un nombre escrito dentro de la tabla no se detecta (por eso el abogado ve cada imagen antes).
/// </summary>
public static partial class RecorteParaEnvio
{
    /// <summary>Menos renglones que esto no es la tabla: puede ser una fecha suelta del encabezado.</summary>
    public const int RenglonesMinimos = 3;

    // Margen alrededor de la tabla, en alturas de letra: alcanza para no cortar letras y no llega al encabezado.
    private const double AlturasDeMargen = 0.8;

    public const string SinTabla = "No se encontró la tabla en la foto: la página se lee en esta PC.";

    public const string ConDatosPersonales = "Hay un CUIL o un DNI dentro de la tabla: la página se lee en esta PC.";

    public static RecorteCalculado Calcular(PalabrasDeLaImagen leidas, TipoDeDocumento tipo)
    {
        ArgumentNullException.ThrowIfNull(leidas);
        var fecha = tipo == TipoDeDocumento.Prpa ? FechaConPuntos() : FechaConBarras();
        var conFecha = leidas.Palabras.Where(p => fecha.IsMatch(p.Texto)).ToList();
        var renglones = conFecha.Select(p => Math.Round(p.Arriba / Math.Max(p.Alto, 1))).Distinct().Count();
        if (renglones < RenglonesMinimos)
        {
            return new RecorteCalculado(null, SinTabla);
        }

        var altura = conFecha.Select(p => p.Alto).Order().ElementAt(conFecha.Count / 2);
        var margen = altura * AlturasDeMargen;
        var arriba = Math.Max(0, conFecha.Min(p => p.Arriba) - margen);
        var abajo = Math.Min(leidas.Alto, conFecha.Max(p => p.Arriba + p.Alto) + margen);
        var zona = new ZonaDeRecorte(0, (int)Math.Floor(arriba), leidas.Ancho, (int)Math.Ceiling(abajo - arriba));

        // Las palabras que tocan la zona, en orden de lectura, se revisan como texto con el detector de datos personales.
        var dentro = leidas.Palabras.Where(p => p.Arriba + p.Alto > zona.Arriba && p.Arriba < zona.Arriba + zona.Alto);
        var texto = string.Join(' ', dentro.OrderBy(p => p.Arriba).ThenBy(p => p.Izquierda).Select(p => p.Texto));
        var personales = DetectorDeDatosPersonales.Buscar(texto).Any(EsDeUnaPersona);
        return personales ? new RecorteCalculado(null, ConDatosPersonales) : new RecorteCalculado(zona, null);
    }

    // El CUIT de una empresa (30, 33 o 34) es un dato del documento que se acepta mandar (ADR 0014); el de una persona
    // (20, 23, 24 o 27) y el DNI no. Los "teléfonos" no se miran: en una tabla de importes, dos números seguidos
    // ("000000 1250000") parecen uno y frenarían todas las páginas.
    private static bool EsDeUnaPersona(DatoPersonalDetectado dato)
    {
        if (dato.Tipo is TipoDeDatoPersonal.Telefono)
        {
            return false;
        }

        if (dato.Tipo != TipoDeDatoPersonal.CuilOCuit)
        {
            return true;
        }

        var digitos = new string(dato.Fragmento.Where(char.IsAsciiDigit).ToArray());
        return !(digitos.StartsWith("30", StringComparison.Ordinal)
            || digitos.StartsWith("33", StringComparison.Ordinal)
            || digitos.StartsWith("34", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"\b\d{2}\.\d{2}\.\d{4}\b")]
    private static partial Regex FechaConPuntos();

    [GeneratedRegex(@"\b\d{2}/\d{2}/\d{4}\b")]
    private static partial Regex FechaConBarras();
}
