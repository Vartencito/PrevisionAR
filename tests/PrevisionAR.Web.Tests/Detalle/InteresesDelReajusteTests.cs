using PrevisionAR.Tests.Compartido;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>
/// Intereses del retroactivo en pantalla (R016) con la tasa pasiva embebida, con un caso ficticio y con el caso dorado
/// CD-001 (datos fuera del repositorio).
/// </summary>
public class InteresesDelReajusteTests
{
    private static readonly TasasDeInteresCargadas Tasas = CargaDeTasasDeInteres.DelPrograma();
    private static readonly DateOnly Cierre = new(2026, 10, 31);

    /// <summary>Diferencias de un solo mes (01/2026), con proporcional desde la solicitud y obra social del 6 %.</summary>
    private static DiferenciasCalculadas Diferencias(DateOnly solicitud, decimal percibido, decimal reclamado, decimal promedio, decimal pc, decimal pap)
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, percibido, reclamado, percibido)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = solicitud,
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        return new DiferenciasCalculadas(elegido, solicitud, promedio, pc, pap, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));
    }

    // Ficticio: percibido 3.000.000, reclamado 3.400.000, solicitud el 20/01/2026.
    private static DiferenciasCalculadas DiferenciasDelInforme() =>
        Diferencias(new DateOnly(2026, 1, 20), 3_000_000.00m, 3_400_000.00m, 3_800_000.00m, 855_000.00m, 1_710_000.00m);

    [Fact]
    public void Calcular_FicticioHastaOctubre_CapitalMasInteresesEsElTotal()
    {
        var (r, error) = InteresesDelReajuste.Calcular(DiferenciasDelInforme(), CargaDeTasasDeInteres.TasaPasivaBcra, Cierre, Tasas);

        Assert.Null(error);
        Assert.True(r!.Intereses > 0m);
        Assert.Equal(r.Capital + r.Intereses, r.Total);
    }

    [FactConCasoPrivado("cd-001")]
    public void Calcular_Cd001HastaOctubre_DaLosInteresesDelInformeConLaTasaPasiva()
    {
        // R016, caso 5, con la serie embebida y los haberes del informe "Diferencias" de CD-001 (R015, caso 6).
        var caso = CasosPrivados.Cargar("cd-001");
        var diferencias = Diferencias(caso.Fecha("Solicitud"), caso.Valor("HaberPrimerMes"), caso.Valor("ReclamadoEneroDelInforme"),
            caso.Valor("PromedioReajustadoDelInforme"), caso.Valor("PcReclamada"), caso.Valor("PapReclamada"));

        var (r, error) = InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, Cierre, Tasas);

        Assert.Null(error);
        Assert.Equal(caso.Valor("CapitalDelInforme"), r!.Capital);
        Assert.Equal(caso.Valor("InteresesDelInforme"), r.Intereses);
        Assert.Equal(caso.Valor("TotalDelInforme"), r.Total);
    }

    [Fact]
    public void Calcular_CierreSinValorEnLaSerie_ElMotorDiceQueFaltaYNoHayTotal()
    {
        // R016, criterio 4: la Web no lo rechaza antes; el motor marca el mes "sin calcular".
        var (r, error) = InteresesDelReajuste.Calcular(DiferenciasDelInforme(), CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2090, 1, 1), Tasas);

        Assert.Null(error);
        Assert.Null(r!.Total);
        Assert.Contains("01/01/2090", r.Meses[0].Motivo, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SinDiferencias_PideCalcularlasPrimero()
    {
        Assert.StartsWith("Primero calcule las diferencias",
            InteresesDelReajuste.Calcular(null, CargaDeTasasDeInteres.TasaPasivaBcra, Cierre, Tasas).Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Una tasa que no existe")]
    public void Calcular_SinTasaElegida_PideElegirla(string? tasa)
    {
        Assert.Equal("Elija la tasa de interés.", InteresesDelReajuste.Calcular(DiferenciasDelInforme(), tasa, Cierre, Tasas).Error);
    }

    [Fact]
    public void Calcular_SinFechaDeCierre_LaPide()
    {
        Assert.StartsWith("Escriba la fecha de cierre",
            InteresesDelReajuste.Calcular(DiferenciasDelInforme(), CargaDeTasasDeInteres.TasaPasivaBcra, null, Tasas).Error, StringComparison.Ordinal);
    }
}
