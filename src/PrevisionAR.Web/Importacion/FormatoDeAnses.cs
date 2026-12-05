using System.Globalization;
using System.Text.RegularExpressions;
using PrevisionAR.Motor.Modelo;

namespace PrevisionAR.Web.Importacion;

/// <summary>
/// Lee la historia laboral con el formato del PDF de ANSES ("TODA LA HISTORIA LABORAL"), sección por sección (issue #75).
/// El formato se conoció con una muestra real que no está en el repo (regla 6); los tests usan una plantilla ficticia.
/// Igual que el importador genérico, solo propone: el abogado revisa antes de cargar (regla 5). Código puro.
/// </summary>
/// <remarks>
/// Cómo arma los períodos (A VALIDAR, preguntas 10 y 46):
/// - Un período por cada tramo de meses consecutivos con aportes de un mismo CUIT ("APORTES EN RELACIÓN DE DEPENDENCIA").
///   Así un trabajo nunca se repite por figurar también en el resumen o en "Relación laboral".
/// - El alta y la baja de "Relación laboral" dan el día exacto del primer y del último mes del tramo. Si no caen en esos
///   meses, se toma el mes completo y se avisa. No se usan los "días" declarados por mes: en la muestra, un mes con alta el
///   día 15 traía 30 días declarados.
/// - Una sección con contenido que todavía no se sabe leer (autónomos, monotributo, antes del 07/94...) no se ignora:
///   cada renglón se informa como no leído.
/// </remarks>
internal static partial class FormatoDeAnses
{
    private enum Seccion
    {
        Encabezado,
        Resumen,
        RelacionLaboral,
        Aportes,
        SinLeer,
    }

    // Secciones del PDF que todavía no se leen (en la muestra decían "NO REGISTRA"). Sin acentos y en minúsculas.
    private static readonly string[] SeccionesSinLeer =
    [
        "hasta 06/94", "historico de autonomos", "autonomos", "monotributo", "monotributo social/efector social",
        "casas particulares", "desempleo", "blanqueo", "provinciales", "seguro de capacitacion y empleo",
        "talleres protegidos", "acomp. social / p. trabajo", "reconocimiento de servicios", "plan de pagos",
        "reconocimientos provinciales",
    ];

    /// <summary>Verdadero si el texto tiene los títulos propios del PDF de ANSES.</summary>
    public static bool Reconoce(string texto)
    {
        var normalizado = ImportadorDeHistoriaLaboral.SinAcentos(texto);
        return normalizado.Contains("relacion laboral", StringComparison.Ordinal)
            && normalizado.Contains("aportes en relacion de dependencia", StringComparison.Ordinal);
    }

    /// <summary>Lee el texto (ya reconocido con <see cref="Reconoce"/>) y propone los períodos.</summary>
    public static ResultadoDeImportacion Leer(string texto)
    {
        var lectura = new Lectura();
        var seccion = Seccion.Encabezado;
        var nombreDeLaSeccion = "";
        var lineas = texto.Split('\n');
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = Espacios().Replace(lineas[i], " ").Trim();
            if (linea.Length == 0)
            {
                continue;
            }

            var clave = ImportadorDeHistoriaLaboral.SinAcentos(linea);
            if (TituloDeSeccion(clave) is { } nueva)
            {
                seccion = nueva;
                nombreDeLaSeccion = linea;
                lectura.Ignoradas++;
                continue;
            }

            if (EsRenglonSinDatos(clave))
            {
                lectura.Ignoradas++;
                continue;
            }

            LeerRenglon(seccion, nombreDeLaSeccion, linea, i + 1, lectura);
        }

        return lectura.Resultado();
    }

    private static Seccion? TituloDeSeccion(string clave)
    {
        if (clave == "resumen historia laboral")
        {
            return Seccion.Resumen;
        }

        if (clave == "relacion laboral")
        {
            return Seccion.RelacionLaboral;
        }

        if (clave.StartsWith("aportes en relacion de dependencia", StringComparison.Ordinal))
        {
            return Seccion.Aportes;
        }

        return SeccionesSinLeer.Contains(clave) ? Seccion.SinLeer : null;
    }

    // Encabezado de página, títulos sin datos, "NO REGISTRA", números de página y renglones sin ningún dígito
    // (títulos de columnas, o partes del nombre de un empleador en "Relación laboral", que se toma del resumen).
    private static bool EsRenglonSinDatos(string clave) =>
        clave.StartsWith("apellido y nombre", StringComparison.Ordinal)
        || clave.StartsWith("nro de documento", StringComparison.Ordinal)
        || clave.StartsWith("cuit/l", StringComparison.Ordinal)
        || clave is "no registra" or "toda la historia laboral" or "desde 07/94"
        || NumeroDePagina().IsMatch(clave)
        || !clave.Any(char.IsAsciiDigit);

    private static void LeerRenglon(Seccion seccion, string nombreDeLaSeccion, string linea, int numero, Lectura lectura)
    {
        switch (seccion)
        {
            case Seccion.Resumen when FilaDelResumen().Match(linea) is { Success: true } fila:
                var desde = AMes(fila.Groups["desde"].Value);
                var hasta = fila.Groups["hasta"].Success ? AMes(fila.Groups["hasta"].Value) : null;
                if (desde is null || (fila.Groups["hasta"].Success && hasta is null))
                {
                    lectura.NoLeidas.Add(new LineaNoLeida(numero, linea, "Mes imposible en el resumen: revise este empleador a mano."));
                    return;
                }

                lectura.Resumen.Add(new FilaDeResumen(fila.Groups["cuit"].Value, fila.Groups["nombre"].Value.Trim(), desde.Value, hasta, numero, linea));
                return;

            case Seccion.RelacionLaboral when FilaDeRelacionLaboral().Match(linea) is { Success: true } fila:
                var alta = AFecha(fila.Groups["alta"].Value);
                var baja = fila.Groups["baja"].Success ? AFecha(fila.Groups["baja"].Value) : null;
                if (alta is null || (fila.Groups["baja"].Success && baja is null))
                {
                    lectura.NoLeidas.Add(new LineaNoLeida(numero, linea, "Fecha imposible en la relación laboral: revise este empleador a mano."));
                    return;
                }

                lectura.Relaciones.Add(new FilaDeRelacion(fila.Groups["cuit"].Value, alta.Value, baja, numero, linea));
                return;

            case Seccion.Aportes when FilaDeAportes().Match(linea) is { Success: true } fila:
                var mes = AMes(fila.Groups["mes"].Value);
                if (mes is null)
                {
                    lectura.NoLeidas.Add(new LineaNoLeida(numero, linea, "Mes imposible en los aportes: revise este renglón a mano."));
                    return;
                }

                lectura.AgregarMes(fila.Groups["cuit"].Value, fila.Groups["nombre"].Value.Trim(), mes.Value);
                return;

            case Seccion.SinLeer:
                lectura.NoLeidas.Add(new LineaNoLeida(numero, linea, $"La sección \"{nombreDeLaSeccion}\" todavía no se lee: cargue estos períodos a mano."));
                return;

            default:
                lectura.NoLeidas.Add(new LineaNoLeida(numero, linea, "Renglón con un formato no reconocido: revíselo a mano."));
                return;
        }
    }

    private sealed record FilaDeResumen(string Cuit, string Nombre, DateOnly Desde, DateOnly? Hasta, int Numero, string Linea);

    private sealed record FilaDeRelacion(string Cuit, DateOnly Alta, DateOnly? Baja, int Numero, string Linea);

    // Lo que se va juntando al recorrer el texto; al final se arman los períodos.
    private sealed class Lectura
    {
        public List<FilaDeResumen> Resumen { get; } = [];

        public List<FilaDeRelacion> Relaciones { get; } = [];

        public List<LineaNoLeida> NoLeidas { get; } = [];

        public int Ignoradas { get; set; }

        private readonly Dictionary<string, SortedSet<DateOnly>> _meses = [];
        private readonly Dictionary<string, string> _nombresDeAportes = [];

        public void AgregarMes(string cuit, string nombre, DateOnly mes)
        {
            if (!_meses.TryGetValue(cuit, out var meses))
            {
                meses = [];
                _meses[cuit] = meses;
                _nombresDeAportes[cuit] = nombre;
            }

            meses.Add(mes);
        }

        public ResultadoDeImportacion Resultado()
        {
            var periodos = new List<PeriodoPropuesto>();
            foreach (var (cuit, meses) in _meses)
            {
                periodos.AddRange(PeriodosDelEmpleador(Empleador(cuit, _nombresDeAportes[cuit]), meses, Relaciones.Where(r => r.Cuit == cuit).ToList()));
            }

            foreach (var fila in Resumen.Where(f => !_meses.ContainsKey(f.Cuit)))
            {
                periodos.Add(new PeriodoPropuesto(
                    Empleador(fila.Cuit, fila.Nombre),
                    fila.Desde,
                    fila.Hasta is { } hasta ? UltimoDia(hasta) : null,
                    TipoDeServicio.RelacionDeDependencia,
                    "Figura en el resumen pero no tiene aportes mes a mes: se toman los meses del resumen, completos. Revisar."));
            }

            foreach (var relacion in Relaciones.Where(r => !_meses.ContainsKey(r.Cuit) && Resumen.All(f => f.Cuit != r.Cuit)))
            {
                NoLeidas.Add(new LineaNoLeida(relacion.Numero, relacion.Linea, "Relación laboral sin aportes registrados: revísela y cárguela a mano si corresponde."));
            }

            var ordenados = periodos.OrderBy(p => p.Desde).ThenBy(p => p.Empleador, StringComparer.Ordinal).ToList();
            return new ResultadoDeImportacion(ordenados, NoLeidas.OrderBy(n => n.Linea).ToList(), Ignoradas);
        }

        // El resumen trae el nombre completo; la fila de aportes, recortado.
        private string Empleador(string cuit, string nombreDeRespaldo)
        {
            var nombre = Resumen.FirstOrDefault(f => f.Cuit == cuit)?.Nombre ?? nombreDeRespaldo;
            return $"{nombre} (CUIT {cuit})";
        }
    }

    private static IEnumerable<PeriodoPropuesto> PeriodosDelEmpleador(string empleador, SortedSet<DateOnly> meses, List<FilaDeRelacion> relaciones)
    {
        var tramos = Tramos(meses);
        var sinBaja = relaciones.Any(r => r.Baja is null);
        for (var t = 0; t < tramos.Count; t++)
        {
            var (primero, ultimo) = tramos[t];
            string? observacion = null;

            var alta = relaciones.Select(r => (DateOnly?)r.Alta).FirstOrDefault(a => MismoMes(a!.Value, primero));
            var desde = alta ?? primero;
            if (t > 0)
            {
                observacion = Unir(observacion, Hueco(tramos[t - 1].Ultimo, primero));
            }
            else if (alta is null)
            {
                observacion = Unir(observacion, $"No hay un alta registrada en {Mes(primero)}: se toma el mes completo. Revisar.");
            }

            var baja = relaciones.Select(r => r.Baja).FirstOrDefault(b => b is { } valor && MismoMes(valor, ultimo));
            DateOnly? hasta = baja ?? UltimoDia(ultimo);
            if (t < tramos.Count - 1)
            {
                observacion = Unir(observacion, Hueco(ultimo, tramos[t + 1].Primero));
            }
            else if (baja is null && sinBaja)
            {
                hasta = null;
                observacion = Unir(observacion, "Sin baja registrada: se toma como que sigue trabajando. Revisar.");
            }
            else if (baja is null)
            {
                observacion = Unir(observacion, $"No hay una baja registrada en {Mes(ultimo)}: se toma el mes completo. Revisar.");
            }

            yield return new PeriodoPropuesto(empleador, desde, hasta, TipoDeServicio.RelacionDeDependencia, observacion);
        }
    }

    private static List<(DateOnly Primero, DateOnly Ultimo)> Tramos(SortedSet<DateOnly> meses)
    {
        var tramos = new List<(DateOnly Primero, DateOnly Ultimo)>();
        foreach (var mes in meses)
        {
            if (tramos.Count > 0 && tramos[^1].Ultimo.AddMonths(1) == mes)
            {
                tramos[^1] = (tramos[^1].Primero, mes);
            }
            else
            {
                tramos.Add((mes, mes));
            }
        }

        return tramos;
    }

    private static string Hueco(DateOnly ultimoConAportes, DateOnly siguienteConAportes)
    {
        var desde = ultimoConAportes.AddMonths(1);
        var hasta = siguienteConAportes.AddMonths(-1);
        var meses = desde == hasta ? $"en {Mes(desde)}" : $"de {Mes(desde)} a {Mes(hasta)}";
        return $"No hay aportes de este empleador {meses}: el período se corta ahí. Revisar.";
    }

    private static bool MismoMes(DateOnly fecha, DateOnly primerDiaDelMes) =>
        fecha.Year == primerDiaDelMes.Year && fecha.Month == primerDiaDelMes.Month;

    private static DateOnly UltimoDia(DateOnly primerDiaDelMes) => primerDiaDelMes.AddMonths(1).AddDays(-1);

    private static string Mes(DateOnly primerDiaDelMes) => primerDiaDelMes.ToString("MM'/'yyyy", CultureInfo.InvariantCulture);

    private static string? Unir(string? a, string b) => a is null ? b : $"{a} {b}";

    private static DateOnly? AFecha(string ddMmAaaa) =>
        DateOnly.TryParseExact(ddMmAaaa, "dd'/'MM'/'yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;

    private static DateOnly? AMes(string mmAaaa) =>
        DateOnly.TryParseExact("01/" + mmAaaa, "dd'/'MM'/'yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes) ? mes : null;

    // Resumen: razón social, CUIT, desde mm/aaaa y, si terminó, hasta mm/aaaa.
    [GeneratedRegex(@"^(?<nombre>.+?) (?<cuit>\d{2}-\d{8}-\d) (?<desde>\d{2}/\d{4})(?: (?<hasta>\d{2}/\d{4}))?$", RegexOptions.None, 1000)]
    private static partial Regex FilaDelResumen();

    // Relación laboral: [parte del nombre] CUIT, fecha y código del movimiento, alta, [baja], modalidad de contratación...
    [GeneratedRegex(@"(?<cuit>\d{2}-\d{8}-\d) \d{2}/\d{2}/\d{4}(?: [A-Z]{1,3})? (?<alta>\d{2}/\d{2}/\d{4})(?: (?<baja>\d{2}/\d{2}/\d{4}))? \d{3}\b", RegexOptions.None, 1000)]
    private static partial Regex FilaDeRelacionLaboral();

    // Aportes: razón social, CUIT, columnas P y T.R. (cortas o vacías), período mm/aaaa, días, horas e importes.
    [GeneratedRegex(@"^(?<nombre>.+?) (?<cuit>\d{2}-\d{8}-\d)(?: [A-Z0-9]{1,3}){0,2} (?<mes>\d{2}/\d{4}) \d{1,3} \d+ ", RegexOptions.None, 1000)]
    private static partial Regex FilaDeAportes();

    [GeneratedRegex(@"^\d+ ?/ ?\d+$", RegexOptions.None, 1000)]
    private static partial Regex NumeroDePagina();

    [GeneratedRegex(@"\s+", RegexOptions.None, 1000)]
    private static partial Regex Espacios();
}
