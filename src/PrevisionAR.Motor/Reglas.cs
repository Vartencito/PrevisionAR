namespace PrevisionAR.Motor;

/// <summary>
/// Códigos de las fichas normativas (docs/normativa/). Cada resultado del motor indica con cuál se calculó.
/// </summary>
public static class Reglas
{
    /// <summary>R001 — Cómputo de servicios con aportes (régimen general).</summary>
    public const string ComputoDeServicios = "R001";

    /// <summary>R002 — Requisitos de edad y servicios para la PBU (régimen general).</summary>
    public const string RequisitosPbu = "R002";

    /// <summary>R007 — Control del detalle del beneficio: PC y PAP.</summary>
    public const string ControlDelDetalle = "R007";

    /// <summary>R008 — Aviso de posible régimen diferencial o especial.</summary>
    public const string AvisoRegimenDiferencial = "R008";

    /// <summary>R009 — Promedio de las 120 remuneraciones actualizadas (prueba contra ANSES).</summary>
    public const string PromedioDeRemuneraciones = "R009";

    /// <summary>R010 — Valores mensuales de movilidad (haber mínimo, máximo, PBU y bases imponibles).</summary>
    public const string ValoresMensuales = "R010";

    /// <summary>R011 — Actualización de las remuneraciones con el índice oficial.</summary>
    public const string ActualizacionDeRemuneraciones = "R011";

    /// <summary>R012 — Haber mensual al pago: mínimo, zona austral y haber máximo.</summary>
    public const string HaberMensual = "R012";

    /// <summary>R013 — Movilidad mensual del haber.</summary>
    public const string MovilidadDelHaber = "R013";

    /// <summary>R014 — Reajuste: remuneraciones actualizadas con una cadena de índices elegida por el abogado.</summary>
    public const string ReajusteConCadenaDeIndices = "R014";

    /// <summary>R015 — Diferencias de haberes: haber reclamado contra haber percibido, mes a mes (capital).</summary>
    public const string DiferenciasDeHaberes = "R015";

    /// <summary>R016 — Intereses del retroactivo con la tasa que elija el abogado.</summary>
    public const string InteresesDelRetroactivo = "R016";

    /// <summary>R017 — Aguinaldo (prestación anual complementaria) del haber percibido, del reclamado y de la diferencia.</summary>
    public const string AguinaldoDelRetroactivo = "R017";

    /// <summary>R018 — Prescripción de las diferencias: dos años antes del reclamo.</summary>
    public const string PrescripcionDelRetroactivo = "R018";

    /// <summary>R019 — Pagos a cuenta del retroactivo.</summary>
    public const string PagosACuenta = "R019";

    /// <summary>R022 — Rentas de autónomos del PRPA y tope proporcional de los meses simultáneos.</summary>
    public const string MesesSimultaneos = "R022";
}
