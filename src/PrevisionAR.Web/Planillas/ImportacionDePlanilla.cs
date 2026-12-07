using System.Globalization;
using System.Text;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;

namespace PrevisionAR.Web.Planillas;

/// <summary>Lo que salió de leer la planilla: un caso (o su motivo) por cada N.º de caso, con sus avisos.</summary>
/// <param name="Casos">En el orden en que aparece cada N.º de caso.</param>
/// <param name="AvisosGenerales">Filas que no se usaron y no son de ningún caso (por ejemplo, sin N.º de caso).</param>
/// <param name="Error">Si el archivo entero no sirve (no se lee o le falta una columna obligatoria); entonces no hay casos.</param>
public sealed record PlanillaLeida(
    IReadOnlyList<(ArchivoParaImportar Archivo, IReadOnlyList<string> Avisos)> Casos,
    IReadOnlyList<string> AvisosGenerales,
    string? Error);

/// <summary>
/// Lee la plantilla de importación (ADR 0022, E2): las mismas columnas que la hoja "Períodos" de la exportación, una fila
/// por período, y los casos agrupados por "N.º de caso". Columnas en cualquier orden (se buscan por título, sin importar
/// mayúsculas ni tildes); las demás, como las de resultados, se ignoran: lo importado nunca trae resultados. Un valor que
/// no se entiende nunca se reemplaza por otro: el período se deja afuera con un aviso, o el caso entero no se abre si el
/// problema está en los datos de la persona. Código puro.
/// </summary>
public static class ImportacionDePlanilla
{
    public const string Numero = "N.º de caso";
    public const string Referencia = "Referencia";
    public const string Nacimiento = "Fecha de nacimiento";
    public const string Sexo = "Sexo";
    public const string Calculo = "Fecha de cálculo";
    public const string Regimen = "Régimen diferencial";
    public const string Empleador = "Empleador";
    public const string Desde = "Desde";
    public const string Hasta = "Hasta";
    public const string Tipo = "Tipo";
    public const string ConAportes = "Con aportes";

    /// <summary>Nombre de la plantilla vacía para descargar.</summary>
    public const string NombreDeLaPlantilla = "plantilla-de-casos.csv";

    private static readonly string[] Obligatorias = [Numero, Nacimiento, Sexo, Calculo, Empleador, Desde, Hasta, Tipo, ConAportes];

    private static readonly string[] FormatosDeFecha = ["d/M/yyyy", "yyyy-MM-dd"];

    // Fuera de este rango una fecha es casi seguro un error de tipeo (y el cómputo no puede pasar del año 9999).
    private const int AnioMinimo = 1900;
    private const int AnioMaximo = 2100;

    // Otras formas en que se escribe a mano el título del número de caso (ya sin tildes ni mayúsculas).
    private static readonly string[] AliasDelNumero = ["n° de caso", "nº de caso", "nro. de caso", "nro de caso", "numero de caso", "caso"];

    /// <summary>La plantilla vacía: solo los títulos de la hoja "Períodos", en CSV con BOM.</summary>
    public static byte[] Plantilla() =>
        EscritorDeCsv.ABytes(EscritorDeCsv.Escribir(new HojaDePlanilla(TablasDeCasos.HojaPeriodos, TablasDeCasos.ColumnasDePeriodos, [])));

    /// <summary>Lee el archivo. Nunca lanza por el contenido.</summary>
    public static PlanillaLeida Leer(string nombreDelArchivo, byte[] contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        var lectura = LectorDeCsv.Leer(contenido);
        if (lectura.Error is not null)
        {
            return Fallida(lectura.Error);
        }

        var columnas = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < lectura.Titulos.Count; i++)
        {
            var titulo = Normalizar(lectura.Titulos[i]);
            columnas.TryAdd(AliasDelNumero.Contains(titulo, StringComparer.Ordinal) ? Normalizar(Numero) : titulo, i);
        }

        var faltan = Obligatorias.Where(o => !columnas.ContainsKey(Normalizar(o))).ToList();
        if (faltan.Count > 0)
        {
            return Fallida($"Faltan columnas de la plantilla: {string.Join(", ", faltan)}. Descargue la plantilla y use sus títulos (la hoja \"Períodos\" de la exportación sirve tal cual).");
        }

        string Valor(FilaDeCsv fila, string columna) =>
            columnas.TryGetValue(Normalizar(columna), out var i) && i < fila.Valores.Count ? SinApostrofo(fila.Valores[i].Trim()) : string.Empty;

        var avisosGenerales = new List<string>();
        var grupos = new List<(string Numero, List<FilaDeCsv> Filas)>();
        var indiceDeGrupo = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var fila in lectura.Filas)
        {
            var numero = Valor(fila, Numero);
            if (numero.Length == 0)
            {
                avisosGenerales.Add($"Fila {fila.Numero}: no tiene N.º de caso; no se usó.");
                continue;
            }

            if (!indiceDeGrupo.TryGetValue(numero, out var grupo))
            {
                indiceDeGrupo[numero] = grupos.Count;
                grupos.Add((numero, [fila]));
            }
            else
            {
                grupos[grupo].Filas.Add(fila);
            }
        }

        var casos = grupos.Select(g => ArmarCaso(nombreDelArchivo, g.Numero, g.Filas, Valor)).ToList();
        return new PlanillaLeida(casos, avisosGenerales, null);
    }

    private static (ArchivoParaImportar Archivo, IReadOnlyList<string> Avisos) ArmarCaso(
        string nombreDelArchivo, string numero, List<FilaDeCsv> filas, Func<FilaDeCsv, string, string> valor)
    {
        var origen = $"{nombreDelArchivo} › caso N.º {numero}";
        IReadOnlyList<string> sinAvisos = [];
        (ArchivoParaImportar, IReadOnlyList<string>) Fallido(string motivo) => (new ArchivoParaImportar(origen, AperturaDeCaso.Fallida(motivo)), sinAvisos);

        // Los datos de la persona tienen que coincidir en todas las filas del caso: no se elige uno al azar.
        string[] deLaPersona = [Referencia, Nacimiento, Sexo, Calculo, Regimen];
        var primera = filas[0];
        foreach (var fila in filas.Skip(1))
        {
            var distinta = deLaPersona.FirstOrDefault(c => !string.Equals(Normalizar(valor(fila, c)), Normalizar(valor(primera, c)), StringComparison.Ordinal));
            if (distinta is not null)
            {
                return Fallido($"\"{distinta}\" es distinto en la fila {primera.Numero} y en la fila {fila.Numero}. Corrija la planilla.");
            }
        }

        if (Fecha(valor(primera, Nacimiento)) is not { } nacimiento)
        {
            return Fallido($"Fila {primera.Numero}: la fecha de nacimiento \"{Recortar(valor(primera, Nacimiento))}\" no es una fecha válida (use dd/mm/aaaa).");
        }

        if (ASexo(valor(primera, Sexo)) is not { } sexo)
        {
            return Fallido($"Fila {primera.Numero}: el sexo \"{Recortar(valor(primera, Sexo))}\" no es válido (Hombre o Mujer).");
        }

        if (Fecha(valor(primera, Calculo)) is not { } calculo)
        {
            return Fallido($"Fila {primera.Numero}: la fecha de cálculo \"{Recortar(valor(primera, Calculo))}\" no es una fecha válida (use dd/mm/aaaa).");
        }

        var regimenTexto = valor(primera, Regimen);
        if ((regimenTexto.Length == 0 ? false : SiNo(regimenTexto)) is not { } regimen)
        {
            return Fallido($"Fila {primera.Numero}: el régimen diferencial \"{Recortar(regimenTexto)}\" no es válido (Sí o No).");
        }

        var caso = new CasoEnEdicion
        {
            Referencia = valor(primera, Referencia),
            FechaDeNacimiento = nacimiento,
            Sexo = sexo,
            FechaDeCalculo = calculo,
            TrabajoEnRegimenDiferencial = regimen,
        };

        var avisos = new List<string>();
        foreach (var fila in filas)
        {
            string[] delPeriodo = [valor(fila, Empleador), valor(fila, Desde), valor(fila, Hasta), valor(fila, Tipo), valor(fila, ConAportes)];
            if (delPeriodo.All(v => v.Length == 0))
            {
                continue; // Caso sin períodos: la fila solo trae los datos de la persona.
            }

            var problema = Periodo(fila, valor, out var periodo);
            if (problema is null)
            {
                caso.Filas.Add(periodo!);
                if (periodo!.Hasta is { } hasta && hasta < periodo.Desde)
                {
                    // No se corrige: el motor lo va a rechazar al calcular y el abogado tiene que verlo antes.
                    avisos.Add($"Fila {fila.Numero}: la fecha hasta es anterior a la fecha desde. Revise ese período antes de calcular.");
                }
            }
            else
            {
                avisos.Add($"Fila {fila.Numero}: {problema} Ese período no se cargó: corrija la planilla o agréguelo a mano.");
            }
        }

        return (new ArchivoParaImportar(origen, AperturaDeCaso.Exitosa(caso)), avisos);
    }

    private static string? Periodo(FilaDeCsv fila, Func<FilaDeCsv, string, string> valor, out FilaPeriodo? periodo)
    {
        periodo = null;
        if (Fecha(valor(fila, Desde)) is not { } desde)
        {
            return $"la fecha desde \"{Recortar(valor(fila, Desde))}\" no es una fecha válida.";
        }

        var hastaTexto = valor(fila, Hasta);
        DateOnly? hasta = null;
        if (hastaTexto.Length > 0)
        {
            if (Fecha(hastaTexto) is not { } h)
            {
                return $"la fecha hasta \"{Recortar(hastaTexto)}\" no es una fecha válida (si sigue trabajando, déjela vacía).";
            }

            hasta = h;
        }

        if (ATipo(valor(fila, Tipo)) is not { } tipo)
        {
            return $"el tipo \"{Recortar(valor(fila, Tipo))}\" no es válido (Relación de dependencia o Autónomo).";
        }

        if (SiNo(valor(fila, ConAportes)) is not { } conAportes)
        {
            return $"\"Con aportes\" vale \"{Recortar(valor(fila, ConAportes))}\" y tiene que ser Sí o No.";
        }

        periodo = new FilaPeriodo
        {
            Empleador = valor(fila, Empleador),
            Desde = desde,
            Hasta = hasta,
            Tipo = tipo,
            Origen = conAportes ? OrigenDelServicio.ConAportes : OrigenDelServicio.SinAportes,
        };
        return null;
    }

    private static DateOnly? Fecha(string texto) =>
        DateOnly.TryParseExact(texto, FormatosDeFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
        && fecha.Year is >= AnioMinimo and <= AnioMaximo ? fecha : null;

    private static Sexo? ASexo(string texto) => Normalizar(texto) switch
    {
        "hombre" => Motor.Modelo.Sexo.Hombre,
        "mujer" => Motor.Modelo.Sexo.Mujer,
        _ => null,
    };

    private static TipoDeServicio? ATipo(string texto) => Normalizar(texto) switch
    {
        "relacion de dependencia" => TipoDeServicio.RelacionDeDependencia,
        "autonomo" => TipoDeServicio.Autonomo,
        _ => null,
    };

    private static bool? SiNo(string texto) => Normalizar(texto) switch
    {
        "si" => true,
        "no" => false,
        _ => null,
    };

    // El escritor de CSV antepone ' a los textos que Excel tomaría como fórmula; acá se quita para recuperar el original.
    private static string SinApostrofo(string valor) =>
        valor.Length > 1 && valor[0] == '\'' && "=+-@\t\r".Contains(valor[1], StringComparison.Ordinal) ? valor[1..] : valor;

    /// <summary>Minúsculas, sin tildes y con espacios simples: "Relación  de Dependencia" → "relacion de dependencia".</summary>
    private static string Normalizar(string texto)
    {
        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var limpio = new StringBuilder(descompuesto.Length);
        var espacio = false;
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                espacio = true;
                continue;
            }

            if (espacio && limpio.Length > 0)
            {
                limpio.Append(' ');
            }

            espacio = false;
            limpio.Append(c);
        }

        return limpio.ToString();
    }

    private static string Recortar(string valor) =>
        valor.Length == 0 ? "(vacío)" : valor.Length <= 40 ? valor : string.Concat(valor.AsSpan(0, 40), "…");

    private static PlanillaLeida Fallida(string error) => new([], [], error);
}
