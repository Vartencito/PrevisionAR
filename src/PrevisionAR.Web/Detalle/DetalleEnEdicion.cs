using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Lo que el abogado copia del "detalle del beneficio" de ANSES (R007). Solo traslada datos al motor: no calcula nada.
/// Los campos vacíos de tiempo valen cero; los importes vacíos quedan sin informar.
/// </summary>
public sealed class DetalleEnEdicion
{
    public DateOnly FechaDeSolicitud { get; set; }

    public TramoEnEdicion HastaJunio1994 { get; } = new();

    public TramoEnEdicion DesdeJulio1994 { get; } = new();

    /// <summary>"Haber Rel. Dep." del detalle.</summary>
    public decimal? PromedioDependencia { get; set; }

    /// <summary>"Haber Autónomos" del detalle.</summary>
    public decimal? PromedioAutonomos { get; set; }

    public decimal? PcLiquidada { get; set; }

    public decimal? PapLiquidada { get; set; }

    /// <summary>Haber mínimo vigente a la solicitud (opcional: sin él no se controla el tope de la PC).</summary>
    public decimal? HaberMinimo { get; set; }

    /// <summary>Sumatoria de dependencia del detalle (la del campo de la pantalla). Ficha R007, criterio 13.</summary>
    public decimal? SumatoriaDependencia { get; set; }

    /// <summary>Sumatoria de autónomos leída del PRPA. Ficha R007, criterio 13.</summary>
    public decimal? SumatoriaAutonomos { get; set; }

    public DetalleDelBeneficio ADetalle() => new(
        FechaDeSolicitud,
        HastaJunio1994.ATiempo(),
        DesdeJulio1994.ATiempo(),
        PromedioDependencia,
        PromedioAutonomos)
    {
        PcLiquidada = PcLiquidada,
        PapLiquidada = PapLiquidada,
        HaberMinimo = HaberMinimo,
        SumatoriaDependencia = SumatoriaDependencia,
        SumatoriaAutonomos = SumatoriaAutonomos,
    };
}

/// <summary>Tiempo tomado de un tramo, por clase de servicio, en años y meses.</summary>
public sealed class TramoEnEdicion
{
    public int? DependenciaAnios { get; set; }

    public int? DependenciaMeses { get; set; }

    public int? AutonomosAnios { get; set; }

    public int? AutonomosMeses { get; set; }

    public int? SimultaneosAnios { get; set; }

    public int? SimultaneosMeses { get; set; }

    public TiempoDelDetalle ATiempo() => new(
        new AniosYMeses(DependenciaAnios ?? 0, DependenciaMeses ?? 0),
        new AniosYMeses(AutonomosAnios ?? 0, AutonomosMeses ?? 0),
        new AniosYMeses(SimultaneosAnios ?? 0, SimultaneosMeses ?? 0));
}
