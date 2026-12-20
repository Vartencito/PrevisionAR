using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Criterios precargados al leer un PRPA (ADR 0025).</summary>
public class CriteriosPrecargadosTests
{
    private static readonly DateOnly Solicitud = new(2026, 1, 20);

    [Fact]
    public void CargarReajuste_DatosConOtraCadena_DejaLaDelInformeDeReferencia()
    {
        var datos = new DatosDelReajusteEnEdicion();
        datos.Tramos[0].Serie = "otra";

        CriteriosPrecargados.CargarReajuste(datos, Solicitud);

        Assert.Equal(
            [(CargaDeSeriesParaReajuste.IsbicNoCalificado, (DateOnly?)new DateOnly(2009, 2, 1)), (CargaDeSeriesParaReajuste.Movilidad, new DateOnly(2019, 12, 1)), (CargaDeSeriesParaReajuste.Ripte, null)],
            datos.Tramos.Select(t => (t.Serie, t.UltimoMes)));
        Assert.Equal(new DateOnly(2026, 1, 1), datos.MesDeAdquisicion);
        Assert.Equal(CorteDeDecimales.SinCortar, datos.Corte);
        Assert.False(datos.AplicarTope);
        Assert.True(CriteriosPrecargados.SonLosDelReajuste(datos, Solicitud));
    }

    [Fact]
    public void SonLosDelReajuste_ElAbogadoCambiaUnTramo_YaNoLoSon()
    {
        var datos = new DatosDelReajusteEnEdicion();
        CriteriosPrecargados.CargarReajuste(datos, Solicitud);

        datos.Tramos[1].UltimoMes = new DateOnly(2020, 2, 1);

        Assert.False(CriteriosPrecargados.SonLosDelReajuste(datos, Solicitud));
    }

    [Fact]
    public void CargarDiferencias_DatosVacios_DejaLosDelInformeYElUltimoDiaDeLaTasa()
    {
        var tasas = CargaDeTasasDeInteres.DelPrograma();
        var datos = new DatosDeLasDiferenciasEnEdicion();

        CriteriosPrecargados.CargarDiferencias(datos, tasas);

        Assert.Equal(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes, datos.Criterio);
        Assert.True(datos.Proporcional);
        Assert.Equal(6m, datos.PorcentajeDeObraSocial);
        Assert.Equal(CargaDeTasasDeInteres.TasaPasivaBcra, datos.TasaDeInteres);
        Assert.Equal(tasas.Buscar(CargaDeTasasDeInteres.TasaPasivaBcra)!.Hasta, datos.FechaDeCierre);
        Assert.True(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));

        datos.PorcentajeDeObraSocial = 3m;
        Assert.False(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));
        datos.PorcentajeDeObraSocial = 6m;
        datos.FechaDeCierre = new DateOnly(2026, 10, 31);
        Assert.False(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));
    }

    [Fact]
    public void SonLosDeLasDiferencias_ElAbogadoPrendeUnaOpcionNueva_YaNoLoSon()
    {
        // ADR 0026: aguinaldo, prescripción y pagos a cuenta vienen apagados y prenderlos saca el aviso de precarga.
        var tasas = CargaDeTasasDeInteres.DelPrograma();
        var datos = new DatosDeLasDiferenciasEnEdicion();
        CriteriosPrecargados.CargarDiferencias(datos, tasas);
        Assert.False(datos.CalcularAguinaldo);
        Assert.False(datos.AplicarPrescripcion);
        Assert.Equal(BaseDelAguinaldo.HaberDelMesDePago, datos.BaseDelAguinaldo);

        datos.AplicarPrescripcion = true;
        Assert.False(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));
        datos.AplicarPrescripcion = false;
        datos.Pagos.Add(new PagoEnEdicion { Importe = 1m });
        Assert.False(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));
        datos.Pagos.Clear();
        datos.CalcularAguinaldo = true;
        Assert.False(CriteriosPrecargados.SonLosDeLasDiferencias(datos, tasas));
    }

    [Fact]
    public void TextoDelCriterio_DesdeElSegundoMes_TieneTexto()
    {
        Assert.Contains("primer mes", ResumenDelCaso.TextoDelCriterio(CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes), StringComparison.Ordinal);
    }
}
