using PrevisionAR.Web.Casos;

namespace PrevisionAR.Web.Guardado;

/// <summary>Una fila de "Mis casos" o de la papelera (ADR 0012). Las fechas, en UTC.</summary>
/// <param name="Id">Identificador del caso en la base.</param>
/// <param name="Referencia">Copia de la referencia del caso, para listar sin abrirlo.</param>
/// <param name="CreadoEl">Cuándo se guardó por primera vez.</param>
/// <param name="ModificadoEl">Cuándo se guardó por última vez. Se usa para no pisar cambios de otra ventana.</param>
/// <param name="BorradoEl">Desde cuándo está en la papelera; nulo si está activo.</param>
public sealed record CasoGuardado(long Id, string Referencia, DateTimeOffset CreadoEl, DateTimeOffset ModificadoEl, DateTimeOffset? BorradoEl);

/// <summary>Resultado de preparar la base al abrir la app: lista para usar, o el motivo para el abogado.</summary>
/// <param name="Error">Nulo si la base está lista.</param>
public sealed record PreparacionDeLaBase(string? Error)
{
    public bool EstaLista => Error is null;
}

/// <summary>Por qué no se pudo guardar: la pantalla ofrece una salida distinta en cada caso.</summary>
public enum MotivoDeFalla
{
    Ninguno,

    /// <summary>La base no está lista (más nueva o ajena): se puede exportar a archivo.</summary>
    BaseNoLista,

    /// <summary>Otra ventana guardó el caso después de abrirlo: se puede guardar como caso nuevo.</summary>
    OtraVentana,

    /// <summary>El caso se borró (está en la papelera o se eliminó): se puede guardar como caso nuevo.</summary>
    YaNoEsta,

    /// <summary>SQLite no pudo escribir (disco lleno, archivo tomado).</summary>
    ErrorDeLaBase,
}

/// <summary>Resultado de guardar: el id y la nueva fecha de modificación, o el motivo y un mensaje (nunca las dos cosas).</summary>
public sealed record GuardadoDeCaso(long? Id, DateTimeOffset? ModificadoEl, string? Error, MotivoDeFalla Motivo = MotivoDeFalla.Ninguno)
{
    public bool FueExitoso => Error is null;
}

/// <summary>Un caso activo abierto para el chat del asistente (ADR 0017): su id, su último guardado y su contenido.</summary>
public sealed record CasoActivo(long Id, DateTimeOffset ModificadoEl, AperturaDeCaso Apertura);

/// <summary>Un caso activo tal como está guardado, para exportarlo (ADR 0022). Las fechas, en UTC.</summary>
/// <param name="Id">Identificador del caso en la base.</param>
/// <param name="Referencia">Copia de la referencia, para nombrar el caso aunque su contenido no se pueda abrir.</param>
/// <param name="Contenido">El JSON del archivo de caso (ADR 0007), sin abrir ni volver a escribir.</param>
/// <param name="CreadoEl">Cuándo se guardó por primera vez.</param>
/// <param name="ModificadoEl">Cuándo se guardó por última vez.</param>
public sealed record CasoParaExportar(long Id, string Referencia, string Contenido, DateTimeOffset CreadoEl, DateTimeOffset ModificadoEl);

/// <summary>Los casos activos tal como están guardados, o por qué no se pudieron leer (entonces, ninguno).</summary>
public sealed record ContenidosDeLaBase(IReadOnlyList<CasoParaExportar> Casos, string? Error)
{
    public bool SePudoLeer => Error is null;
}

/// <summary>Un caso abierto desde la base, con la fecha de modificación leída en la misma consulta (control de otra ventana).</summary>
public sealed record CasoAbierto(AperturaDeCaso Apertura, DateTimeOffset? ModificadoEl);

/// <summary>
/// Lo que se sabe de una copia de seguridad antes de restaurarla: cuántos casos trae y cuántos hay hoy (nulo si la base
/// actual no se puede leer), o por qué no sirve. Se muestra en la confirmación.
/// </summary>
public sealed record RevisionDeRespaldo(int CasosDelRespaldo, int? CasosActuales, string? Error)
{
    public bool SePuedeRestaurar => Error is null;
}

/// <summary>Resultado de restaurar: dónde quedó la base anterior (para deshacer), o por qué no se restauró.</summary>
public sealed record RestauracionDeLaBase(string? RutaDeLaBaseAnterior, string? Error)
{
    public bool FueExitosa => Error is null;
}

/// <summary>Copia de seguridad lista para descargar: el flujo (que borra su archivo de paso al cerrarse) o por qué no se pudo.</summary>
public sealed record CopiaParaDescargar(Stream? Contenido, string NombreDeArchivo, string? Error);
