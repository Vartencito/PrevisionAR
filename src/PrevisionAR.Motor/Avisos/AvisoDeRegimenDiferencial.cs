using System.Diagnostics;
using PrevisionAR.Motor.Requisitos;

namespace PrevisionAR.Motor.Avisos;

/// <summary>
/// R008 — Aviso de posible régimen diferencial o especial. No calcula ningún régimen: solo avisa al abogado
/// que puede corresponder uno y no cambia el resultado de R002.
/// Ficha: docs/normativa/R008-aviso-regimen-diferencial-o-especial.md
/// </summary>
public static class AvisoDeRegimenDiferencial
{
    /// <summary>
    /// Edad desde la que se avisa sin que el abogado marque la actividad: 50 años, la menor de los regímenes
    /// nacionales verificados (Decreto 4257/68, arts. 2 y 3). A VALIDAR (pregunta R008-3): es una decisión de uso.
    /// </summary>
    public const int EdadMinimaParaAvisarMeses = 50 * 12;

    /// <summary>Texto del aviso (ficha R008, enunciado).</summary>
    public const string Texto =
        "Puede corresponder un régimen diferencial o especial. Este programa no lo calcula: verificá la actividad con la certificación de servicios.";

    /// <summary>Aclaración sobre la lista de referencia (criterio 7).</summary>
    public const string AclaracionDeLaLista =
        "La lista es de referencia y no es completa. Edad y años son informativos: el programa no los usa para calcular.";

    /// <summary>Evalúa si corresponde el aviso.</summary>
    /// <param name="actividadIndicada">El abogado marcó que la persona trabajó en una actividad con régimen diferencial o especial.</param>
    /// <param name="pbu">Resultado de R002 para la misma persona y fecha.</param>
    public static ResultadoAvisoRegimenDiferencial Evaluar(bool actividadIndicada, ResultadoRequisitosPbu pbu)
    {
        ArgumentNullException.ThrowIfNull(pbu);

        MotivoDelAviso? motivo = actividadIndicada
            ? MotivoDelAviso.ActividadIndicada
            : NoCumpleRegimenGeneral(pbu) && pbu.EdadCumplidaMeses >= EdadMinimaParaAvisarMeses
                ? MotivoDelAviso.NoCumpleRegimenGeneral
                : null;

        return new ResultadoAvisoRegimenDiferencial(motivo, motivo is null ? [] : RegimenesDeReferencia.Todos);
    }

    /// <summary>Edad mínima para avisar, en años, para los textos.</summary>
    public static int EdadMinimaParaAvisarAnios => EdadMinimaParaAvisarMeses / 12;

    /// <summary>
    /// Se avisa si R002 dice "no tiene derecho" por cualquier motivo (falta edad, faltan servicios o ambas).
    /// A VALIDAR (ficha R008, Convenciones, "Qué falta del régimen general").
    /// </summary>
    private static bool NoCumpleRegimenGeneral(ResultadoRequisitosPbu pbu) => !pbu.TieneDerecho;
}

/// <summary>Por qué se mostró el aviso (criterio 8).</summary>
public enum MotivoDelAviso
{
    /// <summary>El abogado indicó una actividad con régimen diferencial o especial.</summary>
    ActividadIndicada,

    /// <summary>No cumple el régimen general (R002) y tiene la edad mínima para avisar o más.</summary>
    NoCumpleRegimenGeneral,
}

/// <summary>Resultado de R008.</summary>
/// <param name="Motivo">Motivo del aviso; nulo si no corresponde avisar.</param>
/// <param name="Regimenes">Lista de referencia que acompaña el aviso (vacía si no se avisa).</param>
public sealed record ResultadoAvisoRegimenDiferencial(MotivoDelAviso? Motivo, IReadOnlyList<RegimenDeReferencia> Regimenes)
{
    public bool Avisa => Motivo is not null;

    /// <summary>Texto del aviso, o nulo si no corresponde.</summary>
    public string? Texto => Avisa ? AvisoDeRegimenDiferencial.Texto : null;

    /// <summary>Por qué se avisó, en lenguaje claro.</summary>
    public string? Explicacion => Motivo switch
    {
        MotivoDelAviso.ActividadIndicada => "Se indicó que la persona trabajó en una actividad con régimen diferencial o especial.",
        MotivoDelAviso.NoCumpleRegimenGeneral =>
            $"No cumple los requisitos del régimen general y tiene {AvisoDeRegimenDiferencial.EdadMinimaParaAvisarAnios} años o más: puede cumplirlos en un régimen con menos edad o menos años.",
        null => null,
        _ => throw new UnreachableException($"Motivo de aviso no contemplado: {Motivo}."),
    };

    /// <summary>Ficha normativa con la que se evaluó.</summary>
    public string Regla { get; init; } = Reglas.AvisoRegimenDiferencial;
}
