using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Pantalla "Haber al pago y movilidad" (R012 y R013) con CD-001 (anonimizado) y la tabla del programa.</summary>
public class HaberAlPagoTests
{
    private static readonly PrevisionAR.Motor.ValoresOficiales.TablaDeValoresMensuales Tabla = CargaDeValoresOficiales.DelPrograma().Tabla!;

    private static DatosDelHaberEnEdicion Cd001(bool? zonaAustral = true) => new()
    {
        PrimerMes = new DateOnly(2026, 1, 1),
        Pbu = 159_788.50m,
        Pc = [dato privado]m,
        Pap = [dato privado]m,
        HaberMinimo = Tabla.Buscar(2026, 1).Valores!.HaberMinimo,
        HaberMaximo = Tabla.Buscar(2026, 1).Valores!.HaberMaximo,
        ZonaAustral = zonaAustral,
        HastaElMes = new DateOnly(2026, 11, 1),
    };

    [Fact]
    public void Calcular_Cd001_PrimerMesYCuadroHastaNoviembre()
    {
        var (r, error) = HaberAlPago.Calcular(Cd001(), Tabla);

        Assert.Null(error);
        Assert.Equal(11, r!.Movilidad!.Meses.Count);
        Assert.Equal(4_184_272.15m, r.Movilidad.Meses[^1].Haber.HaberAntesDeObraSocial);
        Assert.Equal(" (tope)", HaberAlPago.Marca(r.Movilidad.Meses[^1].Haber));
        Assert.Equal(3_290_635.18m, r.PrimerMes.HaberAntesDeObraSocial);
        Assert.Null(r.AvisoDeValoresDistintos);
    }

    [Fact]
    public void Calcular_SinZonaAustral_NoSuponeYLoPide()
    {
        var (r, error) = HaberAlPago.Calcular(Cd001(zonaAustral: null), Tabla);

        Assert.Null(r);
        Assert.StartsWith("Indique si la persona reside en la zona austral", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_FaltaUnImporte_DiceCual()
    {
        var datos = Cd001();
        datos.HaberMaximo = null;

        Assert.Equal("Falta el haber máximo del primer mes.", HaberAlPago.Calcular(datos, Tabla).Error);
    }

    [Fact]
    public void Calcular_MaximoMenorQueElMinimo_MuestraElMensajeDelMotor()
    {
        var datos = Cd001();
        datos.HaberMaximo = 1m;

        Assert.Contains("máximo", HaberAlPago.Calcular(datos, Tabla).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_UltimoMesAntesDelPrimero_LoRechaza()
    {
        var datos = Cd001();
        datos.HastaElMes = new DateOnly(2025, 12, 1);

        Assert.Equal("El último mes del cuadro no puede ser anterior al primer mes.", HaberAlPago.Calcular(datos, Tabla).Error);
    }

    [Fact]
    public void Calcular_PbuDistintaDeLaOficial_AvisaQueElCuadroNoCoincide()
    {
        var datos = Cd001();
        datos.Pbu = 100_000m;

        var (r, _) = HaberAlPago.Calcular(datos, Tabla);

        Assert.Contains("la PBU", r!.AvisoDeValoresDistintos, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ValorDeOtroMesSinCuadro_IgualAvisa()
    {
        var datos = Cd001();
        datos.PrimerMes = new DateOnly(2026, 2, 1);
        datos.HastaElMes = null;

        Assert.Contains("distinto del oficial de 02/2026", HaberAlPago.Calcular(datos, Tabla).Resultado!.AvisoDeValoresDistintos, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SinTablaConCuadroPedido_CalculaElPrimerMesYAvisa()
    {
        var (r, _) = HaberAlPago.Calcular(Cd001(), null);

        Assert.Null(r!.Movilidad);
        Assert.Contains("el cuadro mes a mes no se calculó", r.AvisoDelCuadro, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_SinZonaAustral_SinBonificacion()
    {
        var (r, _) = HaberAlPago.Calcular(Cd001(zonaAustral: false), Tabla);

        Assert.Equal(0m, r!.PrimerMes.BonificacionZonaAustral);
    }

    [Fact]
    public void Calcular_PrimerMesAntesDeLaTabla_CuadroVacioConMotivo()
    {
        var datos = Cd001();
        datos.PrimerMes = new DateOnly(2020, 1, 1);

        var (r, _) = HaberAlPago.Calcular(datos, Tabla);

        Assert.Empty(r!.Movilidad!.Meses);
        Assert.NotNull(r.Movilidad.Motivo);
    }

    [Fact]
    public void Calcular_MesFueraDeRango_LoRechazaSinExcepcion()
    {
        var datos = Cd001();
        datos.PrimerMes = new DateOnly(202, 1, 1);

        Assert.StartsWith("Los meses tienen que estar", HaberAlPago.Calcular(datos, Tabla).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_ImporteAbsurdo_ErrorSinCortarLaSesion()
    {
        var datos = Cd001();
        datos.Pbu = decimal.MaxValue;
        datos.Pc = decimal.MaxValue;

        Assert.Contains("demasiado grande", HaberAlPago.Calcular(datos, Tabla).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Calcular_EditarDespues_NoCambiaElInforme()
    {
        var datos = Cd001();
        var (r, _) = HaberAlPago.Calcular(datos, Tabla);

        datos.Pc = 1m;

        Assert.Equal([dato privado]m, r!.Datos.Pc);
    }

    [Fact]
    public void Sugerencias_PbuMinimoYMaximoDelMes_ConSuResolucion()
    {
        Assert.Equal(159_788.50m, SugerenciasDeValoresOficiales.Pbu(Tabla, 2026, 1).Importe);
        Assert.Equal(349_299.32m, SugerenciasDeValoresOficiales.HaberMinimoDelMes(Tabla, 2026, 1).Importe);
        Assert.Equal(2_350_453.70m, SugerenciasDeValoresOficiales.HaberMaximo(Tabla, 2026, 1).Importe);
        Assert.Contains("Res. ANSES", SugerenciasDeValoresOficiales.HaberMaximo(Tabla, 2026, 1).Cita, StringComparison.Ordinal);
        Assert.Null(SugerenciasDeValoresOficiales.Pbu(null, 2026, 1).Importe);
    }

    [Fact]
    public void Calcular_MasAllaDeLaTabla_CuadroCortadoConMotivo()
    {
        var datos = Cd001();
        datos.HastaElMes = new DateOnly(2030, 1, 1);

        var (r, _) = HaberAlPago.Calcular(datos, Tabla);

        Assert.NotNull(r!.Movilidad!.Motivo);
        Assert.Equal(Tabla.UltimoMes.MesYAnio, r.Movilidad.Meses[^1].MesYAnio);
    }

    [Fact]
    public void Calcular_SinUltimoMes_SoloElPrimerMes()
    {
        var datos = Cd001();
        datos.HastaElMes = null;

        var (r, _) = HaberAlPago.Calcular(datos, Tabla);

        Assert.Null(r!.Movilidad);
        Assert.Equal(" (tope)", HaberAlPago.Marca(r.PrimerMes));
    }
}
