using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Intereses del retroactivo en pantalla (R016) con la tasa pasiva embebida y CD-001 (anonimizado).</summary>
public class InteresesDelReajusteTests
{
    private static readonly TasasDeInteresCargadas Tasas = CargaDeTasasDeInteres.DelPrograma();
    private static readonly DateOnly Cierre = new(2026, 10, 31);

    /// <summary>Diferencias de 01/2026 con los haberes del informe (R015, caso 6): neto [dato privado].</summary>
    private static DiferenciasCalculadas DiferenciasDelInforme()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 3_290_635.18m, [dato privado]m, 3_290_635.18m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        return new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 5), [dato privado]m, [dato privado]m, [dato privado]m, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));
    }

    [Fact]
    public void Calcular_Cd001HastaOctubre_DaLosInteresesDelInformeConLaTasaPasiva()
    {
        // R016, caso 5, con la serie embebida.
        var (r, error) = InteresesDelReajuste.Calcular(DiferenciasDelInforme(), CargaDeTasasDeInteres.TasaPasivaBcra, Cierre, Tasas);

        Assert.Null(error);
        Assert.Equal([dato privado]m, r!.Capital);
        Assert.Equal([dato privado]m, r.Intereses);
        Assert.Equal([dato privado]m, r.Total);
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
