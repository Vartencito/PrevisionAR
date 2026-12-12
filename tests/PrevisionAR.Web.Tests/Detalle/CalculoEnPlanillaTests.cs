using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.Planillas;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Exportar el cálculo a Excel (issue #87): copia lo del motor, con todos los decimales. CD-001 anonimizado.</summary>
public class CalculoEnPlanillaTests
{
    private static DiferenciasCalculadas Diferencias()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 3_290_635.18m, 3_666_356.09m, 3_290_635.18m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        return new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 5), 3_563_822.15m, 801_859.98m, 1_657_177.29m, DiferenciasDeHaberes.Calcular(datos), null);
    }

    [Fact]
    public void Armar_Cd001_ResumenYUnaHojaPorCuadroEnOrden()
    {
        var diferencias = Diferencias();
        var (intereses, _) = InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2026, 10, 31), CargaDeTasasDeInteres.DelPrograma());
        var promedio = new ResultadoDelPromedio(3_712_996.77m, 3_712_996.77m,
            [new MesActualizado(new RemuneracionMensual(2015, 12, 32_212.12m, 111.45m), 3_590_161.873m, 3_590_161.873m, false)], [], []);
        var anexos = ResumenDelCaso.Numerar([ResumenDelCaso.DeLasDiferencias(diferencias, intereses), ResumenDelCaso.DelPromedio(promedio, null)]);

        var planilla = CalculoEnPlanilla.Armar(anexos, new DateOnly(2026, 1, 5), "0.5.0");

        Assert.Equal(["Resumen", "Promedio ANSES", "Diferencias", "Intereses"], planilla.Hojas.Select(h => h.Nombre));
        // Con todos los decimales, no redondeado como en pantalla.
        Assert.Equal(Celda.Numero(3_590_161.873m), planilla.Hojas[1].Filas[0][3]);
        Assert.Equal(Celda.Numero(306_087.30m), planilla.Hojas[2].Filas[^1][^1]);
        Assert.Equal(Celda.Numero(45_794.95m), planilla.Hojas[3].Filas[^2][6]);
        Assert.Equal(Celda.Numero(351_882.25m), planilla.Hojas[3].Filas[^1][1]);
        Assert.Contains(planilla.Hojas[0].Filas, f => f[0] == Celda.Texto("Resultado") && ((CeldaDeTexto)f[1]).Valor.StartsWith("Los intereses al 31/10/2026 son $ 45.794,95", StringComparison.Ordinal));
        Assert.NotEmpty(EscritorDeXlsx.Escribir(planilla));
    }

    [Fact]
    public void Intereses_SinTotal_DejaLasCeldasVacias()
    {
        var intereses = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2026, 1, 20m)], new DateOnly(2026, 3, 31),
            new SerieDeTasaAcumulada("Ficticia", new Dictionary<DateOnly, decimal>())));

        var hoja = CalculoEnPlanilla.Intereses(intereses);

        Assert.Equal(Celda.Vacia, hoja.Filas[^1][1]);
        Assert.Equal("La serie \"Ficticia\" no tiene el valor del 31/01/2026.", ((CeldaDeTexto)hoja.Filas[0][7]).Valor);
    }

    [Fact]
    public void Control_FueraDeAlcance_DiceElMotivo()
    {
        var hoja = CalculoEnPlanilla.Control(new ResultadoControlDelDetalle(true, "Solicitud anterior al 01/07/2007.", null, null, []));

        Assert.Equal([Celda.Texto("Fuera de alcance"), Celda.Texto("Solicitud anterior al 01/07/2007.")], hoja.Filas.Single());
    }

    [Fact]
    public void NombreSugerido_ConLaFecha()
    {
        Assert.Equal("calculo-2026-12-12.xlsx", CalculoEnPlanilla.NombreSugerido(new DateOnly(2026, 12, 12)));
    }
}
