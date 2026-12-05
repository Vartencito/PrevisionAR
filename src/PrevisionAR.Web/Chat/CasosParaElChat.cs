using PrevisionAR.Motor.Computo;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Requisitos;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Chat;

/// <summary>
/// Un caso listo para el chat: lo cargado y lo que calculó el motor, o por qué no se pudo (ADR 0017).
/// </summary>
/// <param name="Id">Id en la base; nulo si el caso de la pantalla no está guardado.</param>
/// <param name="Alias">"C12" para el caso 12 de la base; "Actual" para uno sin guardar. Es lo que ve el modelo.</param>
/// <param name="Caso">Los datos que cargó el abogado.</param>
/// <param name="Resultado">El resultado del motor; nulo si no se pudo calcular.</param>
/// <param name="ErrorDeCalculo">Por qué no se pudo abrir o calcular; nulo si hay resultado.</param>
/// <param name="ModificadoEl">Último guardado (para ordenar los resúmenes); nulo en el caso de la pantalla.</param>
public sealed record CasoParaElChat(
    long? Id,
    string Alias,
    CasoEnEdicion? Caso,
    ResultadoEvaluacionDeDerecho? Resultado,
    string? ErrorDeCalculo,
    DateTimeOffset? ModificadoEl);

/// <summary>
/// Recalcula cada caso con el motor, como "Abrir" y "Calcular" (la base guarda solo datos, ADR 0012). Es uno de los dos
/// únicos lugares que llaman al motor (el otro es Home.razor) y solo recibe datos que cargó el abogado: nunca texto del
/// modelo (test de arquitectura).
/// </summary>
public static class CasosParaElChat
{
    public const string AliasDelCasoSinGuardar = "Actual";

    public static string AliasDe(long id) => $"C{id}";

    public static IReadOnlyList<CasoParaElChat> Calcular(IReadOnlyList<CasoActivo> casosDeLaBase)
    {
        ArgumentNullException.ThrowIfNull(casosDeLaBase);
        return [.. casosDeLaBase.Select(c => c.Apertura.Caso is { } caso
            ? Calcular(c.Id, caso, c.ModificadoEl)
            : new CasoParaElChat(c.Id, AliasDe(c.Id), null, null, c.Apertura.Error ?? "No se pudo abrir.", c.ModificadoEl))];
    }

    /// <summary>
    /// El caso de la pantalla con el último cálculo que el abogado tiene a la vista (no se recalcula: así cada número del
    /// chat está en el informe que ve).
    /// </summary>
    public static CasoParaElChat DeLaPantalla(long? id, CasoEnEdicion caso, ResultadoEvaluacionDeDerecho resultado)
    {
        ArgumentNullException.ThrowIfNull(caso);
        ArgumentNullException.ThrowIfNull(resultado);
        return new CasoParaElChat(id, id is { } i ? AliasDe(i) : AliasDelCasoSinGuardar, caso, resultado, null, null);
    }

    private static CasoParaElChat Calcular(long id, CasoEnEdicion caso, DateTimeOffset modificadoEl)
    {
        try
        {
            return new CasoParaElChat(id, AliasDe(id), caso, EvaluacionDeDerecho.Evaluar(caso.ADatosDelCaso()), null, modificadoEl);
        }
        catch (HistoriaLaboralInvalidaException ex)
        {
            return new CasoParaElChat(id, AliasDe(id), caso, null, ex.Message, modificadoEl);
        }
        catch (DatosPersonalesInvalidosException ex)
        {
            return new CasoParaElChat(id, AliasDe(id), caso, null, ex.Message, modificadoEl);
        }
    }
}
