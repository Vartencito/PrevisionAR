using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>
/// ficha R013 con la tabla real del programa (R010) y CD-001 (anonimizado): PC y PAP del informe "Haber Caja" de
/// referencia (docs/conocimiento/informes-de-referencia-reajuste.md).
/// </summary>
public class MovilidadCd001Tests
{
    [Fact]
    public void Calcular_Cd001Enero_A_Noviembre2026_IgualAlInformeDeReferencia()
    {
        // Caso 5 (Criterios 2, 3 y 4)
        var tabla = CargaDeValoresOficiales.DelPrograma().Tabla;
        Assert.NotNull(tabla);

        var r = MovilidadDelHaber.Calcular(
            new DatosDeMovilidad([dato privado]m, [dato privado]m, AnioInicial: 2026, MesInicial: 1, AnioFinal: 2026, MesFinal: 11, ZonaAustral: true), tabla);

        Assert.Null(r.Motivo);
        Assert.Equal(11, r.Meses.Count);
        var porMes = r.Meses.ToDictionary(m => m.MesYAnio);
        Assert.Equal((883_979.82m, 1_826_891.63m), (porMes["03/2026"].Pc, porMes["03/2026"].Pap));
        Assert.Equal((964_621.52m, 1_993_551.15m), (porMes["06/2026"].Pc, porMes["06/2026"].Pap));
        Assert.Equal((1_062_300.26m, 2_195_420.54m), (porMes["11/2026"].Pc, porMes["11/2026"].Pap));
        Assert.Equal(3_481_889.53m, porMes["03/2026"].Haber.HaberAntesDeObraSocial);
        Assert.Equal(4_184_272.15m, porMes["11/2026"].Haber.HaberAntesDeObraSocial);
        Assert.Equal(203_182.22m, porMes["11/2026"].Valores.Pbu);
        Assert.All(r.Meses, m => Assert.Equal(m.Haber.HaberMaximoAlPago, m.Haber.HaberAntesDeObraSocial));
    }
}
