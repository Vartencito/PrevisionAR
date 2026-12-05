using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PrevisionAR.Asistente.Evidencia;

/// <summary>Resultado del control: si la respuesta se puede mostrar y, si no, qué no se encontró ("Ver por qué").</summary>
public sealed record ControlDeRespuesta(bool Aprobada, IReadOnlyList<string> NoEncontrados);

/// <summary>
/// Control determinístico de cada respuesta del modelo (ADR 0017, decisión 1). Puro.
///
/// Cada dato de la respuesta tiene que figurar en lo que armó el programa:
/// - normas y reglas (R002, Ley 24.241, Decreto 460/99, art. 19, Resolución, DNU, inc.): solo en los hechos, nunca
///   alcanza con que el abogado las haya nombrado en la pregunta;
/// - alias y otros códigos con letras y números (C12, E3): en los hechos, tal cual;
/// - fechas (con barra, guion, punto o "5 de marzo de 1990"), meses con año y años: en los hechos o en la pregunta;
/// - números con unidad (36 años, 7 meses, "dos años"): el mismo número con la misma unidad, en los hechos;
/// - números sueltos: el mismo número (miles, decimales y signo incluidos), en los hechos.
/// Así un cálculo propio de la IA, o una ley que el programa no usó, nunca llega a los ojos del abogado. No detecta un
/// razonamiento equivocado con números correctos: por eso el aviso fijo.
/// </summary>
public static partial class ControlDeLaRespuesta
{
    private static readonly string[] NombresDeMeses =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

    /// <param name="respuesta">Lo que respondió el modelo.</param>
    /// <param name="hechos">Lo que armó el programa con los resultados del motor.</param>
    /// <param name="pregunta">Lo que escribió el abogado: aporta solo fechas, meses y años; nunca cantidades, normas ni alias.</param>
    public static ControlDeRespuesta Controlar(string respuesta, string hechos, string pregunta = "")
    {
        ArgumentNullException.ThrowIfNull(respuesta);
        ArgumentNullException.ThrowIfNull(hechos);
        ArgumentNullException.ThrowIfNull(pregunta);

        var deLosHechos = Analizar(hechos, quitarListas: false);
        var deLaPregunta = Analizar(pregunta, quitarListas: false);
        var recibido = Analizar(respuesta, quitarListas: true);

        var noEncontrados = new List<string>();
        foreach (var dato in recibido.Datos)
        {
            var encontrado = dato.Clase switch
            {
                ClaseDeDato.Norma or ClaseDeDato.Codigo => deLosHechos.Contiene(dato),
                ClaseDeDato.Numero when EsAnio(dato.Normalizado) =>
                    deLosHechos.Contiene(dato) || deLosHechos.Anios.Contains(dato.Normalizado)
                    || deLaPregunta.Contiene(dato) || deLaPregunta.Anios.Contains(dato.Normalizado),
                ClaseDeDato.Fecha or ClaseDeDato.MesYAnio => deLosHechos.Contiene(dato) || deLaPregunta.Contiene(dato),
                // Cantidades, solo de los hechos: si el abogado pregunta "¿tiene 30 años?", el modelo no puede
                // confirmarlo repitiendo el número.
                _ => deLosHechos.Contiene(dato),
            };
            if (!encontrado)
            {
                noEncontrados.Add(dato.Original.Trim());
            }
        }

        var distintos = noEncontrados.Distinct(StringComparer.Ordinal).ToList();
        return new ControlDeRespuesta(distintos.Count == 0, distintos);
    }

    private enum ClaseDeDato
    {
        Norma,
        Codigo,
        Fecha,
        MesYAnio,
        ConUnidad,
        Numero,
    }

    private sealed record Dato(ClaseDeDato Clase, string Original, string Normalizado);

    private sealed class Analisis
    {
        public List<Dato> Datos { get; } = [];

        public HashSet<(ClaseDeDato, string)> Claves { get; } = [];

        public HashSet<string> Anios { get; } = new(StringComparer.Ordinal);

        public void Agregar(ClaseDeDato clase, string original, string normalizado)
        {
            Datos.Add(new Dato(clase, original, normalizado));
            Claves.Add((clase, normalizado));
        }

        /// <summary>Solo para lo enviado: un dato que se acepta sin figurar como tal (por ejemplo, 03/1960 de 01/03/1960).</summary>
        public void Derivar(ClaseDeDato clase, string normalizado) => Claves.Add((clase, normalizado));

        public bool Contiene(Dato dato) => Claves.Contains((dato.Clase, dato.Normalizado));
    }

    /// <summary>
    /// Se sacan del texto, en este orden: normas, fechas, meses con año, números con unidad (en cifras o en palabras),
    /// códigos con letras y números, y por último los números sueltos. Así "Ley 27.705" no se controla dos veces y el
    /// día de una fecha no cuenta como número suelto.
    /// </summary>
    private static Analisis Analizar(string texto, bool quitarListas)
    {
        var analisis = new Analisis();
        var resto = Ordinales().Replace(texto.Replace('−', '-').Replace('–', '-'), " ");
        if (quitarListas)
        {
            resto = SinNumerosDeLista(resto);
        }

        resto = Regla().Replace(resto, m =>
        {
            analisis.Agregar(ClaseDeDato.Norma, m.Value, "R" + m.Groups["numero"].Value);
            return " ";
        });
        resto = Norma().Replace(resto, m =>
        {
            var numero = m.Groups["numero"].Value.Replace(".", string.Empty, StringComparison.Ordinal);
            var anio = m.Groups["anio"].Success ? "/" + AnioCompleto(m.Groups["anio"].Value) : string.Empty;
            analisis.Agregar(ClaseDeDato.Norma, m.Value, $"{TipoDeNorma(m.Groups["tipo"].Value)} {numero}{anio}");
            // El número de una norma de los hechos también vale suelto ("el 24.241 dice").
            analisis.Derivar(ClaseDeDato.Numero, numero);
            return " ";
        });
        resto = LeyConNombre().Replace(resto, m =>
        {
            analisis.Agregar(ClaseDeDato.Norma, m.Value, "ley " + CasosSinAcentos(m.Groups["nombre"].Value));
            return " ";
        });
        resto = Fecha().Replace(resto, m => AgregarFecha(analisis, m.Value, m.Groups["dia"].Value, Entero(m.Groups["mes"].Value), m.Groups["anio"].Value));
        resto = FechaEnPalabras().Replace(resto, m => AgregarFecha(analisis, m.Value, m.Groups["dia"].Value, Mes(m.Groups["mes"].Value), m.Groups["anio"].Value));
        resto = MesYAnio().Replace(resto, m => AgregarMesYAnio(analisis, m.Value, Entero(m.Groups["mes"].Value), m.Groups["anio"].Value));
        resto = MesYAnioEnPalabras().Replace(resto, m => AgregarMesYAnio(analisis, m.Value, Mes(m.Groups["mes"].Value), m.Groups["anio"].Value));
        resto = NumeroConUnidad().Replace(resto, m =>
        {
            var numero = NormalizarNumero(m.Groups["numero"].Value);
            analisis.Agregar(ClaseDeDato.ConUnidad, m.Value, $"{numero} {Unidad(m.Groups["unidad"].Value)}");
            // En lo enviado, "439 meses" también vale como 439 suelto ("439 de 360").
            analisis.Derivar(ClaseDeDato.Numero, numero);
            return " ";
        });
        resto = NumeroEnPalabras().Replace(resto, m =>
        {
            if (NumerosEnPalabras.Valor(m.Groups["numero"].Value) is not { } valor)
            {
                return m.Value;
            }

            analisis.Agregar(ClaseDeDato.ConUnidad, m.Value, $"{valor.ToString(CultureInfo.InvariantCulture)} {Unidad(m.Groups["unidad"].Value)}");
            return " ";
        });
        resto = Codigo().Replace(resto, m =>
        {
            analisis.Agregar(ClaseDeDato.Codigo, m.Value, m.Value.ToUpperInvariant());
            return " ";
        });
        foreach (Match m in Numero().Matches(resto))
        {
            analisis.Agregar(ClaseDeDato.Numero, m.Value, NormalizarNumero(m.Value));
        }

        return analisis;
    }

    private static string AgregarFecha(Analisis analisis, string original, string dia, string mes, string anio)
    {
        analisis.Agregar(ClaseDeDato.Fecha, original, $"{Entero(dia)}/{mes}/{anio}");
        analisis.Derivar(ClaseDeDato.MesYAnio, $"{mes}/{anio}");
        analisis.Anios.Add(anio);
        return " ";
    }

    private static string AgregarMesYAnio(Analisis analisis, string original, string mes, string anio)
    {
        analisis.Agregar(ClaseDeDato.MesYAnio, original, $"{mes}/{anio}");
        analisis.Anios.Add(anio);
        return " ";
    }

    /// <summary>
    /// "1. Primero..." o "2) Después...": el número de una lista no es un dato. Solo cuenta como lista si empieza en 1
    /// y sigue de a uno; un renglón que empieza con "15." suelto se controla como número.
    /// </summary>
    private static string SinNumerosDeLista(string texto)
    {
        var renglones = texto.Split('\n');
        var esperado = 1;
        for (var i = 0; i < renglones.Length; i++)
        {
            var lista = NumeroDeLista().Match(renglones[i]);
            if (!lista.Success)
            {
                continue;
            }

            var numero = int.Parse(lista.Groups["numero"].Value, CultureInfo.InvariantCulture);
            if (numero == 1 || numero == esperado)
            {
                renglones[i] = lista.Groups["sangria"].Value + renglones[i][lista.Length..];
                esperado = numero + 1;
            }
        }

        return string.Join('\n', renglones);
    }

    private static bool EsAnio(string numero) => numero.Length == 4 && numero.All(char.IsAsciiDigit);

    private static string TipoDeNorma(string tipo)
    {
        var limpio = CasosSinAcentos(tipo).TrimEnd('.');
        return limpio switch
        {
            "art" or "arts" or "articulo" or "articulos" => "articulo",
            "inc" or "inciso" => "inciso",
            "res" or "resolucion" => "resolucion",
            "leyes" => "ley",
            _ => limpio,
        };
    }

    /// <summary>"99" → "1999", "16" → "2016" (decretos y resoluciones citados con el año corto).</summary>
    private static string AnioCompleto(string anio) => anio.Length != 2
        ? anio
        : (int.Parse(anio, CultureInfo.InvariantCulture) >= 50 ? "19" : "20") + anio;

    private static string Mes(string nombre)
    {
        var mes = CasosSinAcentos(nombre);
        return (Array.IndexOf(NombresDeMeses, mes == "setiembre" ? "septiembre" : mes) + 1).ToString(CultureInfo.InvariantCulture);
    }

    private static string Unidad(string unidad) => CasosSinAcentos(unidad) switch
    {
        var u when u.StartsWith("an", StringComparison.Ordinal) => "anio",
        var u when u.StartsWith("mes", StringComparison.Ordinal) => "mes",
        var u when u.StartsWith("dia", StringComparison.Ordinal) => "dia",
        var u when u.StartsWith("semana", StringComparison.Ordinal) => "semana",
        var u when u.StartsWith("trimestre", StringComparison.Ordinal) => "trimestre",
        _ => "pesos",
    };

    /// <summary>
    /// "24.241" → "24241" (miles); "36.5" o "36,50" → "36,5" (decimal); "005" → "5"; "-5" → "-5". Un punto que no
    /// separa grupos de tres cifras es decimal: "36.5 años" es un cálculo, no 36 y 5.
    /// </summary>
    private static string NormalizarNumero(string numero)
    {
        var signo = numero.StartsWith('-') ? "-" : string.Empty;
        var cifras = numero.TrimStart('-');
        string entero;
        string decimales;
        if (Miles().IsMatch(cifras))
        {
            var partes = cifras.Replace(".", string.Empty, StringComparison.Ordinal).Split(',');
            entero = partes[0];
            decimales = partes.Length > 1 ? partes[1] : string.Empty;
        }
        else
        {
            var partes = cifras.Split('.', ',');
            entero = partes[0];
            decimales = string.Concat(partes.Skip(1));
        }

        decimales = decimales.TrimEnd('0');
        return signo + Entero(entero) + (decimales.Length == 0 ? string.Empty : "," + decimales);
    }

    private static string Entero(string digitos)
    {
        var sinCeros = digitos.TrimStart('0');
        return sinCeros.Length == 0 ? "0" : sinCeros;
    }

    private static string CasosSinAcentos(string texto)
    {
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder(descompuesto.Length);
        foreach (var letra in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(char.IsWhiteSpace(letra) ? ' ' : char.ToLowerInvariant(letra));
            }
        }

        return Espacios().Replace(resultado.ToString(), " ").Trim();
    }

    // "1º", "2ª", "N°": el signo se vuelve espacio, así "47º" se controla como 47.
    [GeneratedRegex("[ºª°]")]
    private static partial Regex Ordinales();

    // Un código de regla del programa: R002, R-002, R 002. Con otra cantidad de cifras (R04, R0045) también se
    // controla, y como no existe en los hechos se descarta.
    [GeneratedRegex(@"(?<![\p{L}\d])[Rr][\s-]?(?<numero>\d+)(?![\p{L}\d])")]
    private static partial Regex Regla();

    // Una norma con su número: Ley 24.241, ley N 24241, Leyes, Decreto 460/99, Decreto-Ley, DNU 70/2023, Resolución,
    // Res., art. 19, arts., artículo, inc. c.
    [GeneratedRegex(@"(?<![\p{L}\d])(?<tipo>leyes|ley|decreto-ley|decreto|dnu|resoluci[oó]n|res\.|art[ií]culos|art[ií]culo|arts\.?|art\.?|incisos?|inc\.?)\s*(?:(?:n|nro|n[uú]mero|num)\.?\s*)?(?<numero>\d[\d.]*\d|\d)(?:/(?<anio>\d{2,4}))?(?![\p{L}\d])", RegexOptions.IgnoreCase)]
    private static partial Regex Norma();

    // Una ley nombrada sin número: "Ley Bases", "la ley de moratoria". Tiene que figurar en los hechos.
    // Sin distinguir mayúsculas ("ley bases", "LEY BASES"); no cuentan los adjetivos comunes ("la ley vigente").
    [GeneratedRegex(@"(?<![\p{L}])ley\s+(?!(?:vigente|aplicable|previsional|actual|general|anterior|nueva|citada|mencionada|que|y|o|para|la|lo|no|se)(?![\p{L}]))(?<nombre>de\s+(?:la\s+|los\s+|las\s+)?[\p{L}]{4,}|[\p{L}]{3,})", RegexOptions.IgnoreCase)]
    private static partial Regex LeyConNombre();

    // Fechas con el mismo separador (/, - o .) en las dos posiciones: 5/12/2026, 05-12-2026, 11.05.1990. Un guion
    // antes o después es un rango ("01/03/1988-30/06/1994").
    [GeneratedRegex(@"(?<![\p{L}\d/.])(?<dia>\d{1,2})(?<sep>[/.-])(?<mes>\d{1,2})\k<sep>(?<anio>\d{4})(?![/.]?\d)")]
    private static partial Regex Fecha();

    [GeneratedRegex(@"(?<![\p{L}\d])(?<dia>\d{1,2})\s+de\s+(?<mes>enero|febrero|marzo|abril|mayo|junio|julio|agosto|se?ptiembre|octubre|noviembre|diciembre)\s+(?:de\s+|del\s+)?(?<anio>\d{4})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex FechaEnPalabras();

    [GeneratedRegex(@"(?<![\p{L}\d/.])(?<mes>\d{1,2})[/.-](?<anio>\d{4})(?![/.]?\d)")]
    private static partial Regex MesYAnio();

    [GeneratedRegex(@"(?<![\p{L}])(?<mes>enero|febrero|marzo|abril|mayo|junio|julio|agosto|se?ptiembre|octubre|noviembre|diciembre)\s+(?:de\s+|del\s+)?(?<anio>\d{4})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex MesYAnioEnPalabras();

    // Un número en cifras con unidad de tiempo: tiene que figurar el mismo par ("5 años" no vale porque haya "5 días").
    [GeneratedRegex(@"(?<![\p{L}\d.,])(?<numero>-?\d+(?:[.,]\d+)*)\s*(?<unidad>años?|mes(?:es)?|d[ií]as?|semanas?|trimestres?)(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex NumeroConUnidad();

    // Números en palabras solo con una unidad de tiempo o de dinero: "dos años", "treinta y cinco meses",
    // "un millón de pesos". "Dos casos" no se controla. El vocabulario está en NumerosEnPalabras.
    [GeneratedRegex(@"(?<![\p{L}])(?<numero>(?:un|uno|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|trece|catorce|quince|diecis[eé]is|diecisiete|dieciocho|diecinueve|veinte|veinti[uú]n|veintiuno|veintiuna|veintid[oó]s|veintitr[eé]s|veinticuatro|veinticinco|veintis[eé]is|veintisiete|veintiocho|veintinueve|treinta|cuarenta|cincuenta|sesenta|setenta|ochenta|noventa|cien|ciento|doscientos|trescientos|cuatrocientos|quinientos|seiscientos|setecientos|ochocientos|novecientos|mil|mill[oó]n|millones)(?:\s+(?:y\s+)?(?:un|uno|una|dos|tres|cuatro|cinco|seis|siete|ocho|nueve|diez|once|doce|trece|catorce|quince|diecis[eé]is|diecisiete|dieciocho|diecinueve|veinte|veinti[uú]n|veintiuno|veintiuna|veintid[oó]s|veintitr[eé]s|veinticuatro|veinticinco|veintis[eé]is|veintisiete|veintiocho|veintinueve|treinta|cuarenta|cincuenta|sesenta|setenta|ochenta|noventa|cien|ciento|doscientos|trescientos|cuatrocientos|quinientos|seiscientos|setecientos|ochocientos|novecientos|mil|mill[oó]n|millones))*)\s+(?:de\s+)?(?<unidad>años?|mes(?:es)?|d[ií]as?|semanas?|trimestres?|pesos)(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex NumeroEnPalabras();

    // Letras y cifras pegadas (C12, E3, 443meses, 1ro): tienen que figurar tal cual en los hechos.
    [GeneratedRegex(@"(?<![\p{L}\d])(?:[\p{L}]+\d[\p{L}\d]*|\d+[\p{L}][\p{L}\d]*)(?![\p{L}\d])")]
    private static partial Regex Codigo();

    // Un número suelto, con signo opcional (no el guion de un rango como 1990-2009), miles y decimales.
    [GeneratedRegex(@"(?<![\p{L}\d.,-])-?\d+(?:[.,]\d+)*(?![\p{L}\d])|(?<=[\p{L}\d]-)\d+(?:[.,]\d+)*(?![\p{L}\d])")]
    private static partial Regex Numero();

    [GeneratedRegex(@"^\d{1,3}(?:\.\d{3})+(?:,\d+)?$")]
    private static partial Regex Miles();

    [GeneratedRegex(@"^(?<sangria>[ \t]*)(?<numero>\d{1,2})[.)](?=\s)")]
    private static partial Regex NumeroDeLista();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();
}
