using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace PrevisionAR.Web.Importacion;

/// <summary>
/// Saca el texto de un PDF generado por computadora (como la historia laboral de Mi ANSES), página por página, para
/// pasarlo al importador determinístico (ADR 0011 y ADR 0014, fase 1). No usa IA ni envía nada. Código puro: recibe los
/// bytes y no toca el disco. No lee PDF escaneados (son imágenes): esas páginas se informan para que el abogado lo sepa.
/// </summary>
public static class LectorDePdf
{
    /// <summary>
    /// Un PDF de historia laboral pesa unos cientos de KB; 5 MB deja margen sin aceptar cualquier cosa (un PDF armado
    /// para inflarse al abrirlo puede ocupar mucha más memoria que su tamaño).
    /// </summary>
    public const long TamanioMaximoEnBytes = 5L * 1024 * 1024;

    /// <summary>Si el texto supera lo que acepta el importador, se deja de leer: no sirve y ocupa memoria.</summary>
    public const int MaximoDeCaracteres = ImportadorDeHistoriaLaboral.TamanioMaximoEnCaracteres;

    // Dos palabras van en el mismo renglón si sus líneas de base están a menos de esta fracción de la altura de letra.
    private const double FraccionDeAlturaParaElMismoRenglon = 0.5;

    // Un hueco mayor que esta cantidad de alturas de letra entre dos palabras es otra columna de la tabla.
    private const double AlturasParaOtraColumna = 1.5;

    // Altura de letra si ninguna palabra la informa (en puntos, la de un texto común).
    private const double AlturaPorDefecto = 10;

    public static readonly string MensajeDemasiadoGrande =
        $"El PDF es demasiado grande para ser una historia laboral (máximo {TamanioMaximoEnBytes / (1024 * 1024)} MB).";

    public const string MensajeTextoDemasiadoLargo = "El PDF tiene demasiado texto para ser una historia laboral.";

    /// <summary>Más páginas que esto no es una historia laboral: se corta para no demorar la pantalla.</summary>
    public const int MaximoDePaginas = 200;

    public const string MensajeNoEsPdf = "El archivo no es un PDF válido o está dañado.";

    public const string MensajeProtegido = "El PDF está protegido con contraseña: ábralo, guárdelo sin contraseña e intente de nuevo.";

    /// <summary>Lee el PDF. Nunca lanza por el contenido del archivo: los problemas vuelven en <see cref="LecturaDePdf.Error"/>.</summary>
    public static LecturaDePdf Leer(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length == 0 || bytes.Length > TamanioMaximoEnBytes)
        {
            return LecturaDePdf.Fallida(bytes.Length == 0 ? MensajeNoEsPdf : MensajeDemasiadoGrande);
        }

        try
        {
            using var documento = PdfDocument.Open(bytes);
            if (documento.NumberOfPages > MaximoDePaginas)
            {
                return LecturaDePdf.Fallida($"El PDF tiene {documento.NumberOfPages} páginas; una historia laboral tiene muchas menos (máximo {MaximoDePaginas}).");
            }

            var paginas = new List<PaginaDePdf>();
            var caracteres = 0;
            foreach (var pagina in documento.GetPages())
            {
                var lineas = Lineas(pagina);
                caracteres += lineas.Sum(l => l.Length + 1);
                if (caracteres > MaximoDeCaracteres)
                {
                    return LecturaDePdf.Fallida(MensajeTextoDemasiadoLargo);
                }

                paginas.Add(new PaginaDePdf(pagina.Number, lineas));
            }

            return new LecturaDePdf(paginas, null);
        }
        catch (UglyToad.PdfPig.Exceptions.PdfDocumentEncryptedException)
        {
            return LecturaDePdf.Fallida(MensajeProtegido);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Un PDF roto o hecho a mano puede hacer fallar a PdfPig de muchas formas (formato, fuentes, compresión):
            // para el abogado todas son lo mismo, y la pantalla no se cae. Ojo: también tapa un error del propio lector
            // (por ejemplo en Lineas); por eso los tests cubren los PDF válidos con resultados exactos.
            return LecturaDePdf.Fallida(MensajeNoEsPdf);
        }
    }

    // Arma renglones agrupando las palabras que están a la misma altura, de izquierda a derecha: el importador lee por
    // renglón (fecha desde, fecha hasta, empleador), y el orden interno del PDF no siempre es el de lectura.
    // Límites conocidos: el texto girado (vertical) queda mal agrupado, y una página a dos columnas de texto corrido
    // mezcla las columnas en el mismo renglón. La historia laboral de Mi ANSES es una tabla horizontal: no le afecta.
    private static List<string> Lineas(Page pagina)
    {
        var palabras = pagina.GetWords().Where(p => !string.IsNullOrWhiteSpace(p.Text)).ToList();
        if (palabras.Count == 0)
        {
            return [];
        }

        var altura = Mediana(palabras.Select(p => p.BoundingBox.Height).Where(h => h > 0).DefaultIfEmpty(AlturaPorDefecto));
        var tolerancia = Math.Max(altura * FraccionDeAlturaParaElMismoRenglon, 1);
        var renglones = new List<List<Word>>();
        foreach (var palabra in palabras.OrderByDescending(Base).ThenBy(p => p.BoundingBox.Left))
        {
            var renglon = renglones.LastOrDefault();
            if (renglon is not null && Math.Abs(Base(renglon[0]) - Base(palabra)) <= tolerancia)
            {
                renglon.Add(palabra);
            }
            else
            {
                renglones.Add([palabra]);
            }
        }

        return renglones.Select(r => Unir(r.OrderBy(p => p.BoundingBox.Left).ToList(), altura)).ToList();
    }

    // La línea de base de la primera letra (no el borde inferior, que baja con la "g" o la "p").
    private static double Base(Word palabra) =>
        palabra.Letters.Count > 0 ? palabra.Letters[0].StartBaseLine.Y : palabra.BoundingBox.Bottom;

    // Un hueco grande entre palabras (otra columna de la tabla) se marca con varios espacios, como al copiar de la pantalla.
    private static string Unir(List<Word> palabras, double altura)
    {
        var texto = new StringBuilder(palabras[0].Text);
        for (var i = 1; i < palabras.Count; i++)
        {
            var hueco = palabras[i].BoundingBox.Left - palabras[i - 1].BoundingBox.Right;
            texto.Append(hueco > altura * AlturasParaOtraColumna ? "    " : " ").Append(palabras[i].Text);
        }

        return texto.ToString();
    }

    private static double Mediana(IEnumerable<double> valores)
    {
        var ordenados = valores.Order().ToArray();
        return ordenados[ordenados.Length / 2];
    }
}

/// <summary>El texto de una página, en renglones. Sin renglones: página escaneada (una imagen) o en blanco.</summary>
public sealed record PaginaDePdf(int Numero, IReadOnlyList<string> Lineas)
{
    public bool TieneTexto => Lineas.Count > 0;
}

/// <summary>Resultado de leer un PDF: sus páginas, o por qué no se pudo.</summary>
public sealed record LecturaDePdf(IReadOnlyList<PaginaDePdf> Paginas, string? Error)
{
    public static LecturaDePdf Fallida(string error) => new([], error);

    /// <summary>Todo el texto, página tras página, listo para el importador.</summary>
    public string Texto => string.Join('\n', Paginas.SelectMany(p => p.Lineas));

    /// <summary>Números de página sin texto (posiblemente escaneadas): se informan al abogado.</summary>
    public IReadOnlyList<int> PaginasSinTexto => Paginas.Where(p => !p.TieneTexto).Select(p => p.Numero).ToList();

    /// <summary>
    /// Aviso para el abogado si hay páginas sin texto: suelen ser escaneos (imágenes), que todavía no se leen. Nulo si
    /// todas tienen texto.
    /// </summary>
    public string? AvisoDePaginasSinTexto
    {
        get
        {
            var sinTexto = PaginasSinTexto;
            if (sinTexto.Count == 0)
            {
                return null;
            }

            if (sinTexto.Count == Paginas.Count)
            {
                return "El PDF no tiene texto: parece escaneado (una imagen) y todavía no se puede leer. Cargue los períodos a mano.";
            }

            return sinTexto.Count == 1
                ? $"La página {sinTexto[0]} del PDF no tiene texto (parece escaneada) y no se leyó: revísela a mano."
                : $"Las páginas {string.Join(", ", sinTexto)} del PDF no tienen texto (parecen escaneadas) y no se leyeron: revíselas a mano.";
        }
    }
}
