namespace PrevisionAR.Web.Casos;

/// <summary>Qué pasa con cada caso de una importación si el abogado confirma.</summary>
public enum EstadoParaImportar
{
    /// <summary>Se agrega a "Mis casos" como caso nuevo.</summary>
    SeAgrega,

    /// <summary>Es idéntico a uno que ya está (o a otro de la misma importación): por defecto no se agrega.</summary>
    YaExiste,

    /// <summary>No se pudo abrir: se informa el motivo y no se agrega.</summary>
    NoSePuede,
}

/// <summary>Una fila de la vista previa de la importación (ADR 0022, decisión 4).</summary>
/// <param name="Origen">De dónde salió (nombre del archivo, o archivo y fila de la planilla).</param>
/// <param name="Caso">El caso listo para guardar; nulo si no se pudo abrir.</param>
/// <param name="Estado">Qué se propone hacer.</param>
/// <param name="Motivo">Por qué no se agrega, o nulo.</param>
/// <param name="Avisos">Lo que el abogado tiene que revisar aunque el caso se agregue (por ejemplo, una fila de la planilla que no se usó).</param>
public sealed record CasoParaImportar(string Origen, CasoEnEdicion? Caso, EstadoParaImportar Estado, string? Motivo, IReadOnlyList<string> Avisos)
{
    /// <summary>Referencia para mostrar en la vista previa.</summary>
    public string Referencia => Caso is null ? string.Empty : Caso.Referencia;
}

/// <summary>
/// Arma la vista previa de una importación (ADR 0022, decisión 4): nunca pisa nada (todo entra como caso nuevo) y marca
/// "ya existe" lo idéntico a un caso guardado, comparando el mismo JSON que escribe <see cref="ArchivoDeCasos.Guardar"/>
/// (exacto: no adivina parecidos). No guarda nada: guardar lo hace la pantalla con lo que el abogado confirme. Pura.
/// </summary>
public static class RevisionDeImportacion
{
    public const string MotivoYaEsta = "Ya está en \"Mis casos\" con los mismos datos.";

    public const string MotivoRepetido = "Está repetido en lo que eligió importar.";

    // Versión fija para comparar: el JSON guardado lleva la versión del programa, que no hace a los datos del caso.
    private const string VersionParaComparar = "comparacion";

    /// <summary>Revisa lo leído contra los casos guardados.</summary>
    /// <param name="leidos">Lo leído, en orden. Cada uno puede traer avisos para mostrar.</param>
    /// <param name="contenidosGuardados">El JSON de cada caso activo de la base (los que no se abren se ignoran).</param>
    public static IReadOnlyList<CasoParaImportar> Revisar(
        IReadOnlyList<(ArchivoParaImportar Archivo, IReadOnlyList<string> Avisos)> leidos,
        IReadOnlyList<string> contenidosGuardados)
    {
        ArgumentNullException.ThrowIfNull(leidos);
        ArgumentNullException.ThrowIfNull(contenidosGuardados);

        var guardados = contenidosGuardados
            .Select(ArchivoDeCasos.Abrir)
            .Where(a => a.Caso is not null)
            .Select(a => Huella(a.Caso!))
            .ToHashSet(StringComparer.Ordinal);
        var vistos = new HashSet<string>(StringComparer.Ordinal);

        var revision = new List<CasoParaImportar>(leidos.Count);
        foreach (var (archivo, avisos) in leidos)
        {
            if (archivo.Apertura.Caso is not { } caso)
            {
                revision.Add(new CasoParaImportar(archivo.Nombre, null, EstadoParaImportar.NoSePuede, archivo.Apertura.Error, avisos));
                continue;
            }

            var huella = Huella(caso);
            var (estado, motivo) = guardados.Contains(huella) ? (EstadoParaImportar.YaExiste, MotivoYaEsta)
                : !vistos.Add(huella) ? (EstadoParaImportar.YaExiste, MotivoRepetido)
                : (EstadoParaImportar.SeAgrega, (string?)null);
            revision.Add(new CasoParaImportar(archivo.Nombre, caso, estado, motivo, avisos));
        }

        return revision;
    }

    /// <summary>Atajo para archivos de caso, que no traen avisos.</summary>
    public static IReadOnlyList<CasoParaImportar> Revisar(IReadOnlyList<ArchivoParaImportar> archivos, IReadOnlyList<string> contenidosGuardados)
    {
        ArgumentNullException.ThrowIfNull(archivos);
        return Revisar([.. archivos.Select(a => (a, (IReadOnlyList<string>)[]))], contenidosGuardados);
    }

    private static string Huella(CasoEnEdicion caso) => ArchivoDeCasos.Guardar(caso, VersionParaComparar);
}
