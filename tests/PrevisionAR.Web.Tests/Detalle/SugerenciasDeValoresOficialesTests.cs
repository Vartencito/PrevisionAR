using PrevisionAR.Motor.ValoresOficiales;
using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>ADR 0023, decisión 3: sugerencias de valores oficiales en "Control del detalle". Tabla ficticia de 2030.</summary>
public class SugerenciasDeValoresOficialesTests
{
    private static ValoresDelMes Fila(int mes, decimal haberMinimo, decimal baseMaxima) =>
        new(2030, mes, 1m, haberMinimo, haberMinimo * 7, haberMinimo / 2, haberMinimo / 3, baseMaxima,
            $"Res. ficticia {mes}/2030", "https://www.boletinoficial.gob.ar/ficticio");

    private static readonly TablaDeValoresMensuales Tabla =
        new([Fila(1, 1000m, 30000m), Fila(2, 1100m, 33000m), Fila(3, 1200m, 36000m)]);

    [Fact]
    public void HaberMinimo_MesEnLaTabla_SugiereConNorma()
    {
        var sugerencia = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 2, 15))!;

        Assert.Equal("Haber mínimo de 02/2030: $ 1.100,00 (Res. ficticia 2/2030)", sugerencia.Texto);
        Assert.Equal(1100m, sugerencia.Importe);
        Assert.Equal("Res. ficticia 2/2030, 02/2030", sugerencia.Cita);
    }

    [Fact]
    public void HaberMinimo_MesPosterior_SoloMotivoSinImporte()
    {
        var sugerencia = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 4, 1))!;

        Assert.False(sugerencia.TieneValor);
        Assert.Null(sugerencia.Cita);
        Assert.StartsWith("Los valores de 04/2030 todavía no están", sugerencia.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void HaberMinimo_SolicitudAnteriorAMarzo2009_NoSugiere()
    {
        Assert.Null(SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2009, 2, 28)));
    }

    [Fact]
    public void HaberMinimo_SinTabla_DiceQueNoSePudoCargar()
    {
        var sugerencia = SugerenciasDeValoresOficiales.HaberMinimo(null, new DateOnly(2030, 2, 1))!;

        Assert.Equal(SugerenciasDeValoresOficiales.SinTabla, sugerencia.Texto);
        Assert.False(sugerencia.TieneValor);
    }

    [Fact]
    public void Tope_SinCese_UnaSugerenciaDelMesDeLaSolicitud()
    {
        var sugerencia = Assert.Single(SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 3, 10), cese: null));

        Assert.Equal("Base imponible máxima de 03/2030, mes de la solicitud: $ 36.000,00 (Res. ficticia 3/2030)", sugerencia.Texto);
    }

    [Fact]
    public void Tope_CeseYSolicitudEnElMismoMes_UnaSola()
    {
        var sugerencia = Assert.Single(SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 3, 10), new DateOnly(2030, 3, 1)));

        Assert.Contains("mes del cese y de la solicitud", sugerencia.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Tope_CeseEnOtroMes_DosSugerenciasSinElegir()
    {
        var sugerencias = SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 3, 10), new DateOnly(2030, 1, 31));

        Assert.Equal(2, sugerencias.Count);
        Assert.Equal(36000m, sugerencias[0].Importe);
        Assert.Contains("mes de la solicitud", sugerencias[0].Texto, StringComparison.Ordinal);
        Assert.Equal(30000m, sugerencias[1].Importe);
        Assert.Contains("mes del cese", sugerencias[1].Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Tope_CeseFueraDeLaTabla_ElCeseVieneConMotivo()
    {
        var sugerencias = SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 3, 10), new DateOnly(2029, 12, 31));

        Assert.True(sugerencias[0].TieneValor);
        Assert.False(sugerencias[1].TieneValor);
        Assert.StartsWith("Esta versión del programa tiene valores desde 01/2030", sugerencias[1].Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void TopeDeOtroMes_SinEtiqueta()
    {
        var sugerencia = SugerenciasDeValoresOficiales.TopeDeOtroMes(Tabla, 2030, 2);

        Assert.Equal("Base imponible máxima de 02/2030: $ 33.000,00 (Res. ficticia 2/2030)", sugerencia.Texto);
    }

    [Fact]
    public void Version_ConTabla_DiceHastaQueMes()
    {
        Assert.Equal("Valores oficiales del programa: hasta 03/2030 (Res. ficticia 3/2030).", SugerenciasDeValoresOficiales.Version(Tabla));
    }

    private static readonly SugerenciaDeValor HaberMinimoDeFebrero =
        SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 2, 1))!;

    [Fact]
    public void AvisoDeOtroMes_FechaCambiadaAOtroMes_Avisa()
    {
        var aviso = SugerenciasDeValoresOficiales.AvisoDeOtroMes(HaberMinimoDeFebrero, new DateOnly(2030, 2, 1), 1100m, new DateOnly(2030, 3, 5));

        Assert.Equal("El haber mínimo cargado es el de 02/2030; la solicitud es de 03/2030.", aviso);
    }

    [Fact]
    public void AvisoDeOtroMes_MismoMes_NoAvisa()
    {
        Assert.Null(SugerenciasDeValoresOficiales.AvisoDeOtroMes(HaberMinimoDeFebrero, new DateOnly(2030, 2, 1), 1100m, new DateOnly(2030, 2, 28)));
    }

    [Fact]
    public void AvisoDeOtroMes_NoUsoLaSugerencia_NoAvisa()
    {
        Assert.Null(SugerenciasDeValoresOficiales.AvisoDeOtroMes(null, null, 1100m, new DateOnly(2030, 3, 5)));
    }

    [Fact]
    public void AvisoDeOtroMes_ImporteCambiadoAMano_NoAvisa()
    {
        Assert.Null(SugerenciasDeValoresOficiales.AvisoDeOtroMes(HaberMinimoDeFebrero, new DateOnly(2030, 2, 1), 1234m, new DateOnly(2030, 3, 5)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1899)]
    [InlineData(2101)]
    public void Sugerencias_AnioFueraDeRango_AvisanSinLanzar(int anio)
    {
        var fecha = new DateOnly(anio, 1, 1);

        var tope = Assert.Single(SugerenciasDeValoresOficiales.Tope(Tabla, fecha, null));
        Assert.Equal(SugerenciasDeValoresOficiales.FueraDeRango, tope.Texto);
        Assert.False(SugerenciasDeValoresOficiales.TopeDeOtroMes(Tabla, anio, 1).TieneValor);
        var cese = SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 1, 1), fecha);
        Assert.Equal(SugerenciasDeValoresOficiales.FueraDeRango, cese[1].Texto);
    }

    [Fact]
    public void HaberMinimo_Anio2101_AvisaSinLanzar()
    {
        Assert.Equal(SugerenciasDeValoresOficiales.FueraDeRango, SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2101, 1, 1))!.Texto);
    }

    [Fact]
    public void HaberMinimo_Justo1DeMarzo2009_Sugiere()
    {
        var sugerencia = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2009, 3, 1));

        Assert.NotNull(sugerencia);
        Assert.False(sugerencia.TieneValor); // la tabla ficticia empieza en 2030: viene con motivo
    }

    [Fact]
    public void TopeYOtroMes_SinTabla_DicenQueNoSePudoCargar()
    {
        Assert.Equal(SugerenciasDeValoresOficiales.SinTabla, Assert.Single(SugerenciasDeValoresOficiales.Tope(null, new DateOnly(2030, 1, 1), null)).Texto);
        Assert.Equal(SugerenciasDeValoresOficiales.SinTabla, SugerenciasDeValoresOficiales.TopeDeOtroMes(null, 2030, 1).Texto);
    }

    [Fact]
    public void Tope_SolicitudFueraDeLaTablaYCeseAdentro_ElCeseTieneValor()
    {
        var sugerencias = SugerenciasDeValoresOficiales.Tope(Tabla, new DateOnly(2030, 5, 1), new DateOnly(2030, 2, 28));

        Assert.False(sugerencias[0].TieneValor);
        Assert.Equal(33000m, sugerencias[1].Importe);
    }

    [Fact]
    public void CitaDelImporte_SugerenciaSinImporte_CargadoPorElAbogado()
    {
        var sinValor = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 6, 1));

        Assert.Equal("cargado por el abogado", SugerenciasDeValoresOficiales.CitaDelImporte(1100m, sinValor));
    }

    [Fact]
    public void CitaDelImporte_ImporteDeLaSugerencia_CitaLaNorma()
    {
        var usada = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 2, 1));

        Assert.Equal("Res. ficticia 2/2030, 02/2030", SugerenciasDeValoresOficiales.CitaDelImporte(1100m, usada));
    }

    [Fact]
    public void CitaDelImporte_ImporteCambiado_CargadoPorElAbogado()
    {
        var usada = SugerenciasDeValoresOficiales.HaberMinimo(Tabla, new DateOnly(2030, 2, 1));

        Assert.Equal("cargado por el abogado", SugerenciasDeValoresOficiales.CitaDelImporte(1234m, usada));
        Assert.Equal("cargado por el abogado", SugerenciasDeValoresOficiales.CitaDelImporte(1234m, null));
        Assert.Null(SugerenciasDeValoresOficiales.CitaDelImporte(null, usada));
    }
}
