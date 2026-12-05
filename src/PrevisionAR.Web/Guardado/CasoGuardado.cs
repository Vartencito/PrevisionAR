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

/// <summary>Resultado de guardar: el id y la nueva fecha de modificación, o un mensaje (nunca las dos cosas).</summary>
public sealed record GuardadoDeCaso(long? Id, DateTimeOffset? ModificadoEl, string? Error)
{
    public bool FueExitoso => Error is null;
}
