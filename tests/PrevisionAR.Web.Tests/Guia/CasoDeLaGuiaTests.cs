using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Components.Pages;

namespace PrevisionAR.Web.Tests.Guia;

/// <summary>
/// La guía de uso (docs/guia-de-uso.md, sección 6) le pide al abogado cargar un caso ficticio y comparar con
/// números concretos. Estos tests comprueban que esos números son los que da el programa: si una regla cambia,
/// falla acá y se corrige la guía en el mismo cambio.
/// </summary>
public class CasoDeLaGuiaTests
{
    private static ResultadoEvaluacionDeDerecho Evaluar() => EvaluacionDeDerecho.Evaluar(new DatosDelCaso(
        new Persona(CasoDeLaGuia.FechaDeNacimiento, CasoDeLaGuia.Sexo),
        new HistoriaLaboral([.. CasoDeLaGuia.Periodos]),
        CasoDeLaGuia.FechaDeCalculo,
        TrabajoEnRegimenDiferencial: false));

    [Fact]
    public void Evaluar_CasoDeLaGuia_DaElComputoQueDiceLaGuia()
    {
        var computo = Evaluar().Pbu.ComputoDeServicios;

        Assert.Equal("31a 9m 0d", computo.Total.ToString());
        Assert.Equal(381, computo.Total.TotalMeses);
        Assert.Equal("9a 4m 0d", computo.HastaJunio1994.Total.ToString());
        Assert.Equal("22a 5m 0d", computo.DesdeJulio1994.Total.ToString());
        Assert.Equal("15a 5m 0d", computo.DesdeJulio1994.SoloDependencia.ToString());
        Assert.Equal("6a 6m 0d", computo.DesdeJulio1994.SoloAutonomo.ToString());
        Assert.Equal("0a 6m 0d", computo.DesdeJulio1994.Simultaneo.ToString());
        var superposicion = Assert.Single(computo.Superposiciones);
        Assert.Equal((new DateOnly(1999, 1, 1), new DateOnly(1999, 6, 30), 181), (superposicion.Desde, superposicion.Hasta, superposicion.DiasCalendario));
        Assert.Equal("Trabajo sin aportes (ficticio)", Assert.Single(computo.NoComputados).Periodo.Empleador);
    }

    [Fact]
    public void Evaluar_CasoDeLaGuia_CumpleLosRequisitosSinAviso()
    {
        var resultado = Evaluar();

        Assert.True(resultado.Pbu.TieneDerecho);
        Assert.Equal(793, resultado.Pbu.EdadCumplidaMeses); // 66 años y 1 mes
        Assert.Equal(0, resultado.Pbu.MesesCompensados);
        Assert.Null(resultado.AvisoRegimenDiferencial.Motivo);
    }

    [Fact]
    public void Evaluar_CasoDeLaGuiaNacidoEn1962_NoCumpleLaEdadYMuestraElAviso()
    {
        // Paso 6 de la guía: con la fecha de nacimiento 10/03/1962 tiene 64 años.
        var resultado = EvaluacionDeDerecho.Evaluar(new DatosDelCaso(
            new Persona(new DateOnly(1962, 3, 10), CasoDeLaGuia.Sexo),
            new HistoriaLaboral([.. CasoDeLaGuia.Periodos]),
            CasoDeLaGuia.FechaDeCalculo,
            TrabajoEnRegimenDiferencial: false));

        Assert.False(resultado.Pbu.CumpleEdad);
        Assert.NotNull(resultado.AvisoRegimenDiferencial.Motivo);
    }

    [Fact]
    public void Controlar_DetalleDeLaGuia_DaLaPcYLaPapQueDiceLaGuia()
    {
        var resultado = PrevisionAR.Motor.Haber.ControlDelDetalle.Controlar(new DetalleDelBeneficio(
            CasoDeLaGuia.FechaDeCalculo,
            new TiempoDelDetalle(new(9, 4), AniosYMeses.Cero, AniosYMeses.Cero),
            new TiempoDelDetalle(new(15, 5), new(6, 6), new(0, 6)),
            PromedioDependencia: 1_000_000.00m,
            PromedioAutonomos: 300_000.00m)
        {
            PcLiquidada = 135_000.00m,
            PapLiquidada = 265_000.00m,
        });

        Assert.Equal(135_000.00m, resultado.Pc!.Calculada);
        Assert.Equal("sin diferencia", resultado.Pc.DiferenciaEnTexto);
        Assert.Equal(22, resultado.Pap!.AniosComputables);
        Assert.Equal(265_226.76m, resultado.Pap.Calculada);
        Assert.Equal("$ 226,76 a favor del beneficiario", resultado.Pap.DiferenciaEnTexto);
    }

    [Fact]
    public void Ejemplos_ListaDeLaPantalla_IncluyeElCasoDeLaGuia()
    {
        Assert.Contains(EjemplosDeCarga.Todos, e => e.Nombre.StartsWith("Guía", StringComparison.Ordinal) && e.Periodos == CasoDeLaGuia.Periodos);
    }
}
