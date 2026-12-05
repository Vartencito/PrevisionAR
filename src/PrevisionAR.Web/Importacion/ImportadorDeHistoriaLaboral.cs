using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;

namespace PrevisionAR.Web.Importacion;

/// <summary>Un período que el programa propone a partir del texto pegado. El abogado lo revisa antes de cargarlo (regla 5).</summary>
/// <param name="Empleador">Empleador o actividad, con el CUIT si figuraba.</param>
/// <param name="Desde">Primer día del período.</param>
/// <param name="Hasta">Último día; nulo si la línea no traía fecha de fin (sigue trabajando).</param>
/// <param name="Tipo">Relación de dependencia, salvo que la línea diga autónomo o monotributo.</param>
/// <param name="Observacion">Algo que el abogado tiene que revisar, o nulo.</param>
public sealed record PeriodoPropuesto(string Empleador, DateOnly Desde, DateOnly? Hasta, TipoDeServicio Tipo, string? Observacion)
{
    /// <summary>Fila de la tabla de carga. Lo que figura en la historia laboral de ANSES se toma como con aportes.</summary>
    public FilaPeriodo AFila() => new()
    {
        Empleador = Empleador,
        Desde = Desde,
        Hasta = Hasta,
        Tipo = Tipo,
        Origen = OrigenDelServicio.ConAportes,
    };
}

/// <summary>Una línea con fechas que no se pudo convertir en período.</summary>
/// <param name="Linea">Número de línea en el texto leído, desde 1 (si era HTML, en el texto ya pasado a líneas).</param>
/// <param name="Texto">La línea tal cual.</param>
/// <param name="Motivo">Por qué no se propuso.</param>
public sealed record LineaNoLeida(int Linea, string Texto, string Motivo);

/// <summary>Lo que salió de leer el texto.</summary>
/// <param name="Periodos">Períodos propuestos, ordenados por fecha de inicio.</param>
/// <param name="NoLeidas">Líneas con fechas que no se pudieron usar.</param>
/// <param name="LineasSinFechas">Líneas sin ninguna fecha (encabezados, totales): se ignoran.</param>
public sealed record ResultadoDeImportacion(
    IReadOnlyList<PeriodoPropuesto> Periodos,
    IReadOnlyList<LineaNoLeida> NoLeidas,
    int LineasSinFechas);

/// <summary>
/// Lee el texto de una historia laboral (copiado de Mi ANSES o de su PDF, o un archivo .txt o .html) y propone períodos.
/// No decide nada jurídico: solo reconoce fechas, CUIT y nombres. El formato real de Mi ANSES no está confirmado
/// (A VALIDAR, pregunta 10): por eso la lectura es tolerante y todo lo dudoso se informa en vez de suponerse.
/// Código puro: sin disco, JavaScript ni Blazor (issue #55).
/// </summary>
public static partial class ImportadorDeHistoriaLaboral
{
    /// <summary>Máximo de caracteres que se leen (una historia laboral larga tiene bastante menos).</summary>
    public const int TamanioMaximoEnCaracteres = 1_000_000;

    private const int AnioMinimo = 1900;
    private const int AnioMaximo = 2100;

    /// <summary>Lee el texto y devuelve la propuesta. Si es HTML, primero lo pasa a líneas de texto.</summary>
    /// <exception cref="ArgumentException">Si el texto supera <see cref="TamanioMaximoEnCaracteres"/>.</exception>
    public static ResultadoDeImportacion Leer(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        if (texto.Length > TamanioMaximoEnCaracteres)
        {
            throw new ArgumentException("El texto es demasiado largo para ser una historia laboral.", nameof(texto));
        }

        if (PareceHtml().IsMatch(texto))
        {
            texto = HtmlATexto(texto);
        }

        var periodos = new List<PeriodoPropuesto>();
        var noLeidas = new List<LineaNoLeida>();
        var mesesSueltos = new Dictionary<(string Empleador, TipoDeServicio Tipo), List<DateOnly>>();
        var sinFechas = 0;

        var lineas = texto.Split('\n');
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (linea.Length == 0)
            {
                continue;
            }

            var lectura = LeerLinea(linea);
            switch (lectura)
            {
                case SinFechas:
                    sinFechas++;
                    break;
                case Error error:
                    noLeidas.Add(new LineaNoLeida(i + 1, linea, error.Motivo));
                    break;
                case Periodo p:
                    periodos.Add(p.Propuesto);
                    break;
                case MesSuelto m:
                    var clave = (m.Empleador, m.Tipo);
                    if (!mesesSueltos.TryGetValue(clave, out var meses))
                    {
                        meses = [];
                        mesesSueltos[clave] = meses;
                    }

                    meses.Add(m.PrimerDia);
                    break;
                default:
                    throw new InvalidOperationException("Lectura de línea no contemplada.");
            }
        }

        periodos.AddRange(AgruparMesesSueltos(mesesSueltos));
        var ordenados = periodos.OrderBy(p => p.Desde).ThenBy(p => p.Empleador, StringComparer.Ordinal).ToList();
        return new ResultadoDeImportacion(ordenados, noLeidas, sinFechas);
    }

    private abstract record Lectura;

    private sealed record SinFechas : Lectura;

    private sealed record Error(string Motivo) : Lectura;

    private sealed record Periodo(PeriodoPropuesto Propuesto) : Lectura;

    private sealed record MesSuelto(string Empleador, TipoDeServicio Tipo, DateOnly PrimerDia) : Lectura;

    private static Lectura LeerLinea(string linea)
    {
        var fechas = FechaCompleta().Matches(linea);
        var resto = FechaCompleta().Replace(linea, " ");
        var meses = MesYAnio().Matches(resto);
        resto = MesYAnio().Replace(resto, " ");
        if (fechas.Count == 0 && meses.Count == 0)
        {
            // Una fecha en otro formato (aaaa-mm-dd, dd/mm/aa, "ene 2010") no se adivina, pero se informa.
            return FechaEnOtroFormato().IsMatch(SinAcentos(linea))
                ? new Error("Formato de fecha no reconocido: cargue este período a mano.")
                : new SinFechas();
        }

        var (empleador, tipo, observacionDelTipo) = EmpleadorYTipo(resto, linea);
        var tieneEmpleador = empleador != SinNombre;

        if (fechas.Count > 0)
        {
            var desde = AFecha(fechas[0]);
            if (desde is null)
            {
                return new Error($"Fecha imposible: {fechas[0].Value}.");
            }

            if (fechas.Count == 1)
            {
                // Una fecha sola sin empleador, o con un rótulo de encabezado ("Fecha de nacimiento", "Emisión"),
                // no es un período: proponerla cargaría décadas inventadas.
                if (!tieneEmpleador || RotuloDeEncabezado().IsMatch(SinAcentos(linea)))
                {
                    return new Error("Una sola fecha, sin empleador o con rótulo de encabezado (nacimiento, emisión): no se toma como período.");
                }

                return new Periodo(new PeriodoPropuesto(empleador, desde.Value, null, tipo,
                    Unir(Unir("Sin fecha de fin: se toma como que sigue trabajando. Revisar.", AvisoDeMesesIgnorados(meses)), observacionDelTipo)));
            }

            // Un rango de encabezado ("Período consultado: 01/01/1990 al 05/12/2026") tampoco es un período trabajado.
            if (RotuloDeEncabezado().IsMatch(SinAcentos(linea)))
            {
                return new Error("Fechas con rótulo de encabezado (consultado, emisión, nacimiento): no se toman como período.");
            }

            var hasta = AFecha(fechas[1]);
            if (hasta is null)
            {
                return new Error($"Fecha imposible: {fechas[1].Value}.");
            }

            return ArmarPeriodo(empleador, desde.Value, hasta.Value, tipo,
                Unir(Unir(fechas.Count > 2 ? "Tenía más de dos fechas: se tomaron las dos primeras. Revisar." : null, AvisoDeMesesIgnorados(meses)),
                    observacionDelTipo));
        }

        var primerMes = AMes(meses[0]);
        if (primerMes is null)
        {
            return new Error($"Mes imposible: {meses[0].Value}.");
        }

        if (meses.Count == 1)
        {
            return new MesSuelto(empleador, tipo, primerMes.Value);
        }

        var ultimoMes = AMes(meses[1]);
        if (ultimoMes is null)
        {
            return new Error($"Mes imposible: {meses[1].Value}.");
        }

        return ArmarPeriodo(empleador, primerMes.Value, UltimoDiaDelMes(ultimoMes.Value), tipo,
            Unir(meses.Count > 2 ? "Tenía más de dos meses: se tomaron los dos primeros. Revisar." : null, observacionDelTipo));
    }

    private static string? AvisoDeMesesIgnorados(MatchCollection meses) =>
        meses.Count > 0 ? "La línea también tenía meses (mm/aaaa) que no se usaron. Revisar." : null;

    private static Lectura ArmarPeriodo(string empleador, DateOnly desde, DateOnly hasta, TipoDeServicio tipo, string? observacion) =>
        desde > hasta
            ? new Error($"El inicio ({Texto(desde)}) es posterior al fin ({Texto(hasta)}).")
            : new Periodo(new PeriodoPropuesto(empleador, desde, hasta, tipo, observacion));

    // Meses sueltos del mismo empleador y tipo: cada tramo de meses consecutivos es un período, del primer día
    // del primer mes al último día del último. A VALIDAR (issue #55): un mes declarado se toma completo.
    private static IEnumerable<PeriodoPropuesto> AgruparMesesSueltos(Dictionary<(string Empleador, TipoDeServicio Tipo), List<DateOnly>> mesesSueltos)
    {
        foreach (var ((empleador, tipo), meses) in mesesSueltos)
        {
            var ordenados = meses.Distinct().Order().ToList();
            var inicio = 0;
            for (var i = 1; i <= ordenados.Count; i++)
            {
                if (i < ordenados.Count && ordenados[i] == ordenados[i - 1].AddMonths(1))
                {
                    continue;
                }

                var cantidad = i - inicio;
                var observacion = Unir(
                    $"Armado con {cantidad} {(cantidad == 1 ? "mes declarado" : "meses declarados")}: cada mes se toma completo.",
                    ObservacionDelTipo(empleador));
                yield return new PeriodoPropuesto(empleador, ordenados[inicio], UltimoDiaDelMes(ordenados[i - 1]), tipo, observacion);
                inicio = i;
            }
        }
    }

    private const string SinNombre = "(sin nombre)";

    // Lo que queda de la línea sin fechas: CUIT, nombre e importes.
    private static (string Empleador, TipoDeServicio Tipo, string? Observacion) EmpleadorYTipo(string restoSinFechas, string lineaCompleta)
    {
        // Solo se toma como CUIT un número con dígito verificador correcto: un teléfono o un número de beneficio no.
        var cuit = Cuit().Matches(restoSinFechas).FirstOrDefault(EsCuitValido);
        var sinCuit = cuit is null ? restoSinFechas : restoSinFechas.Remove(cuit.Index, cuit.Length).Insert(cuit.Index, " ");
        var palabras = sinCuit.Split((char[])[' ', '\t', '|', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !EsImporteOSigno().IsMatch(p))
            .ToList();

        // Números enteros en los bordes (número de renglón, cantidad de meses) no son parte del nombre;
        // en el medio sí pueden serlo ("EMPRESA 2000 SA").
        while (palabras.Count > 0 && EsEntero().IsMatch(palabras[0]))
        {
            palabras.RemoveAt(0);
        }

        while (palabras.Count > 0 && EsEntero().IsMatch(palabras[^1]))
        {
            palabras.RemoveAt(palabras.Count - 1);
        }

        var nombre = string.Join(' ', palabras).Trim(' ', '-', ',', ':');
        var textoCuit = cuit is not null ? $"CUIT {cuit.Groups[1].Value}-{cuit.Groups[2].Value}-{cuit.Groups[3].Value}" : null;
        var empleador = (nombre.Length > 0, textoCuit) switch
        {
            (true, not null) => $"{nombre} ({textoCuit})",
            (true, null) => nombre,
            (false, not null) => textoCuit,
            (false, null) => SinNombre,
        };

        // Palabra entera: "Ciudad Autónoma de Buenos Aires" o "Universidad Autónoma" son empleadores, no autónomos.
        var normalizada = SinAcentos(lineaCompleta);
        var tipo = PalabraAutonomo().IsMatch(normalizada) ? TipoDeServicio.Autonomo : TipoDeServicio.RelacionDeDependencia;
        return (empleador, tipo, ObservacionDelTipo(lineaCompleta));
    }

    // Módulo 11 con los pesos de AFIP/ARCA (5, 4, 3, 2, 7, 6, 5, 4, 3, 2). Resto 0 → 0; resto 1 → 9 (casos especiales).
    private static bool EsCuitValido(Match cuit)
    {
        var digitos = cuit.Groups[1].Value + cuit.Groups[2].Value + cuit.Groups[3].Value;
        int[] pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        var suma = 0;
        for (var i = 0; i < pesos.Length; i++)
        {
            suma += (digitos[i] - '0') * pesos[i];
        }

        var verificador = 11 - (suma % 11);
        verificador = verificador switch { 11 => 0, 10 => 9, _ => verificador };
        return verificador == digitos[10] - '0';
    }

    // Avisos sobre lo que la normativa todavía no deja claro: no cambian la propuesta, solo piden revisión.
    private static string? ObservacionDelTipo(string texto)
    {
        var normalizado = SinAcentos(texto);
        if (normalizado.Contains("monotrib", StringComparison.Ordinal))
        {
            return "Monotributo: se propone como autónomo; revisar si cuenta para el haber (pregunta 44).";
        }

        if (PalabraAutonomo().IsMatch(normalizado))
        {
            return "Se propone como autónomo porque la línea lo dice. Revisar.";
        }

        if (normalizado.Contains("casas particulares", StringComparison.Ordinal) || normalizado.Contains("domestic", StringComparison.Ordinal))
        {
            return "Personal de casas particulares: revisar (pregunta R006-8).";
        }

        return null;
    }

    private static DateOnly? AFecha(Match fecha)
    {
        var dia = int.Parse(fecha.Groups[1].Value, CultureInfo.InvariantCulture);
        var mes = int.Parse(fecha.Groups[2].Value, CultureInfo.InvariantCulture);
        var anio = int.Parse(fecha.Groups[3].Value, CultureInfo.InvariantCulture);
        return anio is >= AnioMinimo and <= AnioMaximo && mes is >= 1 and <= 12 && dia >= 1 && dia <= DateTime.DaysInMonth(anio, mes)
            ? new DateOnly(anio, mes, dia)
            : null;
    }

    private static DateOnly? AMes(Match mesYAnio)
    {
        var mes = int.Parse(mesYAnio.Groups[1].Value, CultureInfo.InvariantCulture);
        var anio = int.Parse(mesYAnio.Groups[2].Value, CultureInfo.InvariantCulture);
        return anio is >= AnioMinimo and <= AnioMaximo && mes is >= 1 and <= 12 ? new DateOnly(anio, mes, 1) : null;
    }

    private static DateOnly UltimoDiaDelMes(DateOnly primerDia) => primerDia.AddMonths(1).AddDays(-1);

    private static string Texto(DateOnly fecha) => fecha.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);

    private static string? Unir(string? a, string? b) => (a, b) switch
    {
        (null, null) => null,
        (null, _) => b,
        (_, null) => a,
        _ => $"{a} {b}",
    };

    private static string SinAcentos(string texto)
    {
        var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    // Filas y párrafos pasan a ser líneas; celdas, espacios. Se descartan scripts y estilos.
    private static string HtmlATexto(string html)
    {
        var sinScripts = ScriptsYEstilos().Replace(html, " ");
        var conSaltos = FinDeBloque().Replace(sinScripts, "\n");
        var conEspacios = Celda().Replace(conSaltos, " ");
        var sinEtiquetas = Etiqueta().Replace(conEspacios, " ");
        // &nbsp; se decodifica como espacio duro: se pasa a espacio común para separar palabras.
        return WebUtility.HtmlDecode(sinEtiquetas).Replace('\u00A0', ' ');
    }

    // dd/mm/aaaa (también con - o .), sin dígitos pegados.
    [GeneratedRegex(@"(?<!\d)(\d{1,2})[/.\-](\d{1,2})[/.\-](\d{4})(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex FechaCompleta();

    // mm/aaaa, una vez quitadas las fechas completas.
    [GeneratedRegex(@"(?<![\d/.\-])(\d{1,2})[/.\-](\d{4})(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex MesYAnio();

    // CUIT o CUIL: 11 dígitos, con o sin guiones (xx-xxxxxxxx-x).
    [GeneratedRegex(@"(?<!\d)(\d{2})-?(\d{8})-?(\d)(?!\d)", RegexOptions.None, 1000)]
    private static partial Regex Cuit();

    // Palabras que son importes o signos: no forman parte del nombre. Un número entero solo ("EMPRESA 2000 SA") se deja.
    [GeneratedRegex(@"^(?:[\$\-+()%:/.,]+|\$?[\d.,]*[.,][\d.,]*|\$[\d.,]+)$", RegexOptions.None, 1000)]
    private static partial Regex EsImporteOSigno();

    [GeneratedRegex(@"^\d+$", RegexOptions.None, 1000)]
    private static partial Regex EsEntero();

    // "autonomo/s" como palabra entera, o monotributo/monotributista (texto en minúsculas y sin acentos).
    [GeneratedRegex(@"\b(autonomos?|monotribut\w*)\b", RegexOptions.None, 1000)]
    private static partial Regex PalabraAutonomo();

    // Rótulos de una fecha que no es de un período (texto sin acentos).
    [GeneratedRegex(@"\b(nacimiento|nacid[oa]|emision|emitid[oa]|impresion|impres[oa]|generad[oa]|consultad[oa])\b", RegexOptions.None, 1000)]
    private static partial Regex RotuloDeEncabezado();

    // Fechas en formatos que no se leen: aaaa-mm-dd, dd/mm/aa, mes con nombre y año (texto sin acentos).
    [GeneratedRegex(@"(?<!\d)\d{4}[/.\-]\d{1,2}[/.\-]\d{1,2}(?!\d)|(?<!\d)\d{1,2}[/.\-]\d{1,2}[/.\-]\d{2}(?!\d)|\b(ene|enero|feb|febrero|mar|marzo|abr|abril|may|mayo|jun|junio|jul|julio|ago|agosto|sep|sept|set|septiembre|setiembre|oct|octubre|nov|noviembre|dic|diciembre)\.?[\s/\-]*(de\s+)?(\d{4}|\d{2})\b", RegexOptions.None, 1000)]
    private static partial Regex FechaEnOtroFormato();

    [GeneratedRegex(@"<\s*(html|body|table|tr|td|div|p|br)\b", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex PareceHtml();

    [GeneratedRegex(@"<\s*(script|style)\b.*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline, 1000)]
    private static partial Regex ScriptsYEstilos();

    // Se corta al abrir y al cerrar filas e ítems: en HTML válido el cierre </tr> puede faltar.
    [GeneratedRegex(@"<\s*(br|tr|/tr|li|/li|/p|/div|/h\d|/table)\b[^>]*>", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex FinDeBloque();

    [GeneratedRegex(@"<\s*/?\s*(td|th)\b[^>]*>", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex Celda();

    [GeneratedRegex(@"<[^>]+>", RegexOptions.None, 1000)]
    private static partial Regex Etiqueta();
}
