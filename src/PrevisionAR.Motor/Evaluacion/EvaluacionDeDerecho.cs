using PrevisionAR.Motor.Avisos;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.Requisitos;

namespace PrevisionAR.Motor.Evaluacion;

/// <summary>Datos de entrada de una evaluación completa (ADR 0008). Sin datos identificatorios.</summary>
/// <param name="Persona">Fecha de nacimiento y sexo.</param>
/// <param name="Historia">Historia laboral.</param>
/// <param name="FechaDeCalculo">Fecha a la que se evalúa (normalmente, la de solicitud).</param>
/// <param name="TrabajoEnRegimenDiferencial">El abogado indicó una actividad con régimen diferencial o especial (R008).</param>
public sealed record DatosDelCaso(Persona Persona, HistoriaLaboral Historia, DateOnly FechaDeCalculo, bool TrabajoEnRegimenDiferencial);

/// <summary>Todo lo evaluado para un caso, con las reglas en el orden en que se aplicaron.</summary>
/// <param name="Pbu">Requisitos de la PBU (R002, que usa el cómputo de R001).</param>
/// <param name="AvisoRegimenDiferencial">Aviso de posible régimen diferencial o especial (R008).</param>
/// <param name="ReglasAplicadas">Códigos de ficha en el orden en que se aplicaron.</param>
public sealed record ResultadoEvaluacionDeDerecho(
    ResultadoRequisitosPbu Pbu,
    ResultadoAvisoRegimenDiferencial AvisoRegimenDiferencial,
    IReadOnlyList<string> ReglasAplicadas);

/// <summary>
/// Orquestador del ADR 0008: aplica las reglas en un orden fijo. Código directo a propósito: el orden es una decisión
/// jurídica y tiene que leerse de corrido. No calcula nada propio. Hoy: R001 → R002 → R008. Con R003 y R004 se suman
/// <c>ServiciosAcreditados</c> y, si no cumple la PBU, R006.
/// </summary>
public static class EvaluacionDeDerecho
{
    /// <summary>Evalúa el caso.</summary>
    /// <exception cref="DatosPersonalesInvalidosException">Si los datos personales no permiten verificar requisitos.</exception>
    /// <exception cref="Computo.HistoriaLaboralInvalidaException">Si la historia laboral es inválida.</exception>
    public static ResultadoEvaluacionDeDerecho Evaluar(DatosDelCaso datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        // 1 y 2. R002 verifica edad y servicios; adentro computa los servicios con R001.
        var pbu = RequisitosPbu.Verificar(datos.Persona, datos.Historia, datos.FechaDeCalculo);

        // 3. R008 se evalúa después de R002 y según su resultado. Nunca lo cambia.
        var aviso = AvisoDeRegimenDiferencial.Evaluar(datos.TrabajoEnRegimenDiferencial, pbu);

        return new ResultadoEvaluacionDeDerecho(pbu, aviso, [pbu.ComputoDeServicios.Regla, pbu.Regla, aviso.Regla]);
    }
}
