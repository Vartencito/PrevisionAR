using System.Text.RegularExpressions;

namespace PrevisionAR.Web.Importacion;

/// <summary>
/// Rearma renglones con las palabras sueltas que devuelve un lector de imágenes (ADR 0019). Los lectores devuelven
/// palabras o columnas, no renglones, y la foto de una hoja suele estar algo girada: primero se endereza y después se
/// agrupan las palabras que quedan a la misma altura, de izquierda a derecha. Puro y determinístico.
/// </summary>
public static partial class RenglonesDePalabras
{
    // Dos palabras van en el mismo renglón si sus centros, ya enderezados, están a menos de esta fracción de la altura de letra.
    private const double FraccionDeAlturaParaElMismoRenglon = 0.6;

    /// <summary>Arma los renglones de arriba hacia abajo.</summary>
    /// <param name="palabras">Palabras con su lugar en la imagen (eje vertical hacia abajo).</param>
    /// <param name="anguloDelTexto">
    /// Grados que está girada la hoja; positivo si el texto baja hacia la derecha (como lo informa el lector de Windows).
    /// </param>
    public static IReadOnlyList<string> Armar(IReadOnlyList<PalabraUbicada> palabras, double anguloDelTexto)
    {
        ArgumentNullException.ThrowIfNull(palabras);
        var validas = palabras.Where(p => !string.IsNullOrWhiteSpace(p.Texto)).ToList();
        if (validas.Count == 0)
        {
            return [];
        }

        var radianes = anguloDelTexto * Math.PI / 180;
        var (seno, coseno) = Math.SinCos(radianes);
        var enderezadas = validas
            .Select(p =>
            {
                var x = p.Izquierda + (p.Ancho / 2);
                var y = p.Arriba + (p.Alto / 2);
                return (Palabra: p, X: (x * coseno) + (y * seno), Y: (y * coseno) - (x * seno));
            })
            .OrderBy(p => p.Y)
            .ToList();

        var altura = Mediana(validas.Select(p => p.Alto).Where(a => a > 0).DefaultIfEmpty(10));
        var tolerancia = Math.Max(altura * FraccionDeAlturaParaElMismoRenglon, 1);
        var renglones = new List<List<(PalabraUbicada Palabra, double X, double Y)>>();
        foreach (var palabra in enderezadas)
        {
            var renglon = renglones.LastOrDefault();
            if (renglon is not null && Math.Abs(renglon.Average(p => p.Y) - palabra.Y) <= tolerancia)
            {
                renglon.Add(palabra);
            }
            else
            {
                renglones.Add([palabra]);
            }
        }

        return renglones
            .Select(r => UnirNumerosPartidos(string.Join(' ', r.OrderBy(p => p.X).Select(p => p.Palabra.Texto.Trim()))))
            .ToList();
    }

    /// <summary>
    /// El lector a veces separa un número en su punto o su coma: "46561, 110000" o "01.03 .2016". Se vuelven a unir
    /// solo cuando hay cifras a los dos lados del signo. No cambia ninguna cifra.
    /// </summary>
    public static string UnirNumerosPartidos(string renglon) => NumeroPartido().Replace(renglon, "$1$2$3");

    private static double Mediana(IEnumerable<double> valores)
    {
        var ordenados = valores.Order().ToArray();
        return ordenados[ordenados.Length / 2];
    }

    [GeneratedRegex(@"(\d) ?([.,]) ?(\d)")]
    private static partial Regex NumeroPartido();
}
