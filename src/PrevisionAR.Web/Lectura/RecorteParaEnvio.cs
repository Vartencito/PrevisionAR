using System.Text.RegularExpressions;
using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Lectura;

/// <summary>Qué documento se lee: cambia cómo se reconocen los renglones de la tabla.</summary>
public enum TipoDeDocumento
{
    /// <summary>Renglones con fecha desde y hasta "dd.mm.aaaa" (detalle de remuneraciones del PRPA).</summary>
    Prpa,

    /// <summary>Renglones con alguna fecha "dd/mm/aaaa" (historia laboral de ANSES).</summary>
    HistoriaLaboral,
}

/// <summary>Rectángulo de la imagen, en píxeles.</summary>
public sealed record ZonaDeRecorte(int Izquierda, int Arriba, int Ancho, int Alto);

/// <summary>La zona a mandar, o por qué la página no se manda (y se lee con el lector de Windows, en la PC).</summary>
public sealed record RecorteCalculado(ZonaDeRecorte? Zona, string? MotivoParaNoMandar);

/// <summary>
/// Decide qué parte de la foto de una página puede salir de la PC con la opción C (ADR 0019, decisión 5). Puro y sin IA:
/// 1. Endereza las palabras con el ángulo de la hoja y arma los renglones.
/// 2. Busca el bloque más largo de renglones de tabla SEGUIDOS (sin otro renglón en el medio). Las fechas sueltas del
///    encabezado o del pie no cuentan: no forman un bloque largo.
/// 3. La zona es el rectángulo de ese bloque con un margen chico. Si alguna palabra de afuera del bloque cae dentro
///    (hoja muy girada, encabezado pegado a la tabla), la página no se manda.
/// 4. Si dentro hay un CUIL de persona o un DNI, la página no se manda.
/// Límite conocido: un nombre escrito dentro de la tabla no se detecta (por eso el abogado ve cada imagen antes).
/// </summary>
public static partial class RecorteParaEnvio
{
    /// <summary>
    /// Menos renglones seguidos que esto no es la tabla: un encabezado puede tener varias fechas en renglones vecinos
    /// (solicitud, nacimiento, cese), pero no una docena.
    /// </summary>
    public const int RenglonesMinimos = 6;

    // Dos palabras van en el mismo renglón si sus centros enderezados están a menos de esta fracción de la altura de letra.
    private const double FraccionDeAlturaParaElMismoRenglon = 0.6;

    // Dos renglones de tabla separados por más de esta cantidad de alturas de letra no son del mismo bloque: una fecha
    // del encabezado o del pie, aunque tenga el formato de la tabla, queda lejos.
    private const double AlturasDeSeparacionMaxima = 3;

    // Margen alrededor de la tabla, en alturas de letra: no corta letras y queda lejos del renglón vecino.
    private const double AlturasDeMargen = 0.3;

    public const string SinTabla = "No se encontró la tabla en la foto: la página se lee en esta PC.";

    public const string TablaNoSeparable = "La tabla no se puede separar del resto de la hoja (quizás está muy girada): la página se lee en esta PC.";

    public const string ConDatosPersonales = "Hay un CUIL o un DNI dentro de la tabla: la página se lee en esta PC.";

    public static RecorteCalculado Calcular(PalabrasDeLaImagen leidas, TipoDeDocumento tipo)
    {
        ArgumentNullException.ThrowIfNull(leidas);
        var renglones = Renglones(leidas);
        var bloque = BloqueMasLargo(renglones, tipo, Mediana(leidas.Palabras.Select(p => p.Alto)));
        if (bloque.Count < RenglonesMinimos)
        {
            return new RecorteCalculado(null, SinTabla);
        }

        var deLaTabla = bloque.SelectMany(r => r).ToList();
        var altura = Mediana(deLaTabla.Select(p => p.Alto));
        var margen = altura * AlturasDeMargen;
        var arriba = Math.Max(0, deLaTabla.Min(p => p.Arriba) - margen);
        var abajo = Math.Min(leidas.Alto, deLaTabla.Max(p => p.Arriba + p.Alto) + margen);
        var zona = new ZonaDeRecorte(0, (int)Math.Floor(arriba), leidas.Ancho, (int)Math.Ceiling(abajo - arriba));

        var enLaTabla = deLaTabla.ToHashSet();
        if (leidas.Palabras.Any(p => !enLaTabla.Contains(p) && !string.IsNullOrWhiteSpace(p.Texto) && p.Arriba + p.Alto > zona.Arriba && p.Arriba < zona.Arriba + zona.Alto))
        {
            return new RecorteCalculado(null, TablaNoSeparable);
        }

        // Se revisa renglón por renglón, con las palabras en orden; además, cada par de palabras vecinas pegado, para
        // que un CUIL partido en dos palabras ("20-1234" "5678-6") vuelva a quedar junto.
        var conDatos = bloque.Any(r => TextosParaRevisar(r).Any(t => DetectorDeDatosPersonales.Buscar(t).Any(EsDeUnaPersona)));
        return conDatos ? new RecorteCalculado(null, ConDatosPersonales) : new RecorteCalculado(zona, null);
    }

    private static IEnumerable<string> TextosParaRevisar(List<PalabraUbicada> renglon)
    {
        yield return Texto(renglon);
        for (var i = 0; i + 1 < renglon.Count; i++)
        {
            yield return renglon[i].Texto.Trim() + renglon[i + 1].Texto.Trim();
        }
    }

    private static string Texto(List<PalabraUbicada> renglon) => string.Join(' ', renglon.Select(p => p.Texto.Trim()));

    // Renglones de arriba hacia abajo, cada uno con sus palabras de izquierda a derecha, en la hoja enderezada.
    private static List<List<PalabraUbicada>> Renglones(PalabrasDeLaImagen leidas)
    {
        var (seno, coseno) = Math.SinCos(leidas.AnguloDelTexto * Math.PI / 180);
        var validas = leidas.Palabras.Where(p => !string.IsNullOrWhiteSpace(p.Texto)).ToList();
        if (validas.Count == 0)
        {
            return [];
        }

        var tolerancia = Math.Max(Mediana(validas.Select(p => p.Alto)) * FraccionDeAlturaParaElMismoRenglon, 1);
        var enderezadas = validas.Select(p =>
        {
            var x = p.Izquierda + (p.Ancho / 2);
            var y = p.Arriba + (p.Alto / 2);
            return (Palabra: p, X: (x * coseno) + (y * seno), Y: (y * coseno) - (x * seno));
        }).OrderBy(p => p.Y);

        var renglones = new List<List<(PalabraUbicada Palabra, double X, double Y)>>();
        foreach (var palabra in enderezadas)
        {
            var ultimo = renglones.LastOrDefault();
            if (ultimo is not null && Math.Abs(ultimo.Average(p => p.Y) - palabra.Y) <= tolerancia)
            {
                ultimo.Add(palabra);
            }
            else
            {
                renglones.Add([palabra]);
            }
        }

        return [.. renglones.Select(r => r.OrderBy(p => p.X).Select(p => p.Palabra).ToList())];
    }

    // El bloque más largo de renglones de tabla seguidos. Un renglón que no es de tabla, o un hueco grande, corta el bloque.
    private static List<List<PalabraUbicada>> BloqueMasLargo(List<List<PalabraUbicada>> renglones, TipoDeDocumento tipo, double altura)
    {
        var mejor = new List<List<PalabraUbicada>>();
        var actual = new List<List<PalabraUbicada>>();
        foreach (var renglon in renglones)
        {
            if (!EsDeTabla(renglon, tipo))
            {
                actual = [];
                continue;
            }

            if (actual.Count > 0 && Centro(renglon) - Centro(actual[^1]) > altura * AlturasDeSeparacionMaxima)
            {
                actual = [];
            }

            actual.Add(renglon);
            if (actual.Count > mejor.Count)
            {
                mejor = [.. actual];
            }
        }

        return mejor;
    }

    private static double Centro(List<PalabraUbicada> renglon) => renglon.Average(p => p.Arriba + (p.Alto / 2));

    // PRPA: el renglón de un mes tiene fecha desde y fecha hasta. Historia laboral: alta (y baja, si terminó).
    private static bool EsDeTabla(List<PalabraUbicada> renglon, TipoDeDocumento tipo) => tipo switch
    {
        TipoDeDocumento.Prpa => FechaConPuntos().Count(Texto(renglon)) >= 2,
        TipoDeDocumento.HistoriaLaboral => FechaConBarras().IsMatch(Texto(renglon)),
        _ => false,
    };

    // El CUIT de una empresa (30, 33 o 34) es un dato del documento que se acepta mandar (ADR 0014); el de una persona
    // (20, 23, 24 o 27) y el DNI no. Los "teléfonos" no se miran: en una tabla de importes, dos números seguidos
    // ("000000 1250000") parecen uno y frenarían todas las páginas. En la historia laboral, un empleador persona física
    // (CUIT 20, 23 o 27) también frena la página: falla segura, se lee en la PC.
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

    private static double Mediana(IEnumerable<double> valores)
    {
        var ordenados = valores.Where(v => v > 0).Order().ToArray();
        return ordenados.Length == 0 ? 10 : ordenados[ordenados.Length / 2];
    }

    [GeneratedRegex(@"\b\d{2}\.\d{2}\.\d{4}\b")]
    private static partial Regex FechaConPuntos();

    [GeneratedRegex(@"\b\d{2}/\d{2}/\d{4}\b")]
    private static partial Regex FechaConBarras();
}
