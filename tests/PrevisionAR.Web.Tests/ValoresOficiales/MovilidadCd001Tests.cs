using PrevisionAR.Motor.Haber;
using PrevisionAR.Tests.Compartido;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>
/// ficha R013 con la tabla real del programa (R010) y el caso dorado CD-001 (datos fuera del repositorio): PC y PAP del
/// informe "Haber Caja" de referencia (docs/conocimiento/informes-de-referencia-reajuste.md).
/// </summary>
public class MovilidadCd001Tests
{
    [FactConCasoPrivado("cd-001")]
    public void Calcular_Cd001Enero_A_Noviembre2026_IgualAlInformeDeReferencia()
    {
        // Caso 5 (Criterios 2, 3 y 4)
        var caso = CasosPrivados.Cargar("cd-001");
        var tabla = CargaDeValoresOficiales.DelPrograma().Tabla;
        Assert.NotNull(tabla);

        var r = MovilidadDelHaber.Calcular(
            new DatosDeMovilidad(caso.Valor("PcDelInforme"), caso.Valor("PapDelInforme"), AnioInicial: 2026, MesInicial: 1, AnioFinal: 2026, MesFinal: 11, ZonaAustral: true), tabla);

        Assert.Null(r.Motivo);
        Assert.Equal(11, r.Meses.Count);
        var porMes = r.Meses.ToDictionary(m => m.MesYAnio);
        Assert.Equal((caso.Valor("PcMarzo2026"), caso.Valor("PapMarzo2026")), (porMes["03/2026"].Pc, porMes["03/2026"].Pap));
        Assert.Equal((caso.Valor("PcJunio2026"), caso.Valor("PapJunio2026")), (porMes["06/2026"].Pc, porMes["06/2026"].Pap));
        Assert.Equal((caso.Valor("PcNoviembre2026"), caso.Valor("PapNoviembre2026")), (porMes["11/2026"].Pc, porMes["11/2026"].Pap));
        Assert.Equal(caso.Valor("HaberMarzo2026"), porMes["03/2026"].Haber.HaberAntesDeObraSocial);
        Assert.Equal(caso.Valor("HaberNoviembre2026"), porMes["11/2026"].Haber.HaberAntesDeObraSocial);
        Assert.Equal(203_182.22m, porMes["11/2026"].Valores.Pbu); // PBU oficial de 11/2026 (pública)
        Assert.All(r.Meses, m => Assert.Equal(m.Haber.HaberMaximoAlPago, m.Haber.HaberAntesDeObraSocial));
    }
}
