using PrevisionAR.Motor.Avisos;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.Requisitos;

namespace PrevisionAR.Motor.Tests.Evaluacion;

/// <summary>Orquestador del ADR 0008: orden de las reglas y que el resultado coincide con llamar a cada regla a mano.</summary>
public class EvaluacionDeDerechoTests
{
    private static readonly DateOnly FechaDeCalculo = new(2026, 1, 1);

    private static DatosDelCaso Caso(bool actividad) => new(
        new Persona(new DateOnly(1970, 1, 1), Sexo.Hombre),
        new HistoriaLaboral(new PeriodoDeServicio("Empresa (ficticia)", new DateOnly(2001, 1, 1), new DateOnly(2025, 12, 31), TipoDeServicio.RelacionDeDependencia, OrigenDelServicio.ConAportes)),
        FechaDeCalculo,
        actividad);

    [Fact]
    public void Evaluar_CualquierCaso_AplicaR001R002YR008EnEseOrden()
    {
        var resultado = EvaluacionDeDerecho.Evaluar(Caso(false));

        Assert.Equal(["R001", "R002", "R008"], resultado.ReglasAplicadas);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluar_CualquierCaso_CoincideConLlamarACadaReglaAMano(bool actividad)
    {
        var datos = Caso(actividad);

        var resultado = EvaluacionDeDerecho.Evaluar(datos);

        var pbu = RequisitosPbu.Verificar(datos.Persona, datos.Historia, datos.FechaDeCalculo);
        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividad, pbu);
        Assert.Equal(pbu.TieneDerecho, resultado.Pbu.TieneDerecho);
        Assert.Equal(pbu.Explicacion, resultado.Pbu.Explicacion);
        Assert.Equal(aviso.Motivo, resultado.AvisoRegimenDiferencial.Motivo);
    }
}
