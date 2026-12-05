using PrevisionAR.Motor.Avisos;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Motor.Modelo;

namespace PrevisionAR.Motor.Tests.Invariantes;

/// <summary>Reglas que tienen que cumplirse para CUALQUIER caso en la evaluación con R008, con historias generadas (semilla fija).</summary>
public class AvisoDeRegimenDiferencialInvariantesTests
{
    private const int Casos = 300;

    public static TheoryData<int> Semillas => [8, 157, 4257];

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Evaluar_MarcarLaActividad_NuncaCambiaR002YSiempreAvisa(int semilla)
    {
        var generador = new GeneradorDeHistorias(semilla);
        var azar = new Random(semilla);
        for (var i = 0; i < Casos; i++)
        {
            var fecha = new DateOnly(2026, 1, 1);
            var persona = new Persona(fecha.AddDays(-azar.Next(30 * 365, 80 * 365)), azar.Next(2) == 0 ? Sexo.Hombre : Sexo.Mujer);
            var historia = generador.Historia();

            var sinMarcar = EvaluacionDeDerecho.Evaluar(new DatosDelCaso(persona, historia, fecha, false));
            var marcada = EvaluacionDeDerecho.Evaluar(new DatosDelCaso(persona, historia, fecha, true));

            Assert.Equal(sinMarcar.Pbu.TieneDerecho, marcada.Pbu.TieneDerecho);
            Assert.Equal(sinMarcar.Pbu.Explicacion, marcada.Pbu.Explicacion);
            Assert.True(marcada.AvisoRegimenDiferencial.Avisa);
            if (sinMarcar.Pbu.TieneDerecho)
            {
                Assert.False(sinMarcar.AvisoRegimenDiferencial.Avisa);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Evaluar_SinDerechoYConEdadMinima_SiempreAvisaAunqueNoSeMarque(int semilla)
    {
        // Criterio 3 sobre casos generados.
        var generador = new GeneradorDeHistorias(semilla);
        var azar = new Random(semilla);
        for (var i = 0; i < Casos; i++)
        {
            var (persona, historia, fecha) = Caso(generador, azar);

            var evaluacion = EvaluacionDeDerecho.Evaluar(new DatosDelCaso(persona, historia, fecha, false));

            var debeAvisar = !evaluacion.Pbu.TieneDerecho && evaluacion.Pbu.EdadCumplidaMeses >= AvisoDeRegimenDiferencial.EdadMinimaParaAvisarMeses;
            Assert.Equal(debeAvisar, evaluacion.AvisoRegimenDiferencial.Avisa);
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Evaluar_MismosDatos_MismoResultadoYMismasReglas(int semilla)
    {
        // ADR 0008, §7.
        var generador = new GeneradorDeHistorias(semilla);
        var azar = new Random(semilla);
        for (var i = 0; i < Casos; i++)
        {
            var (persona, historia, fecha) = Caso(generador, azar);
            var datos = new DatosDelCaso(persona, historia, fecha, azar.Next(2) == 0);

            var primero = EvaluacionDeDerecho.Evaluar(datos);
            var segundo = EvaluacionDeDerecho.Evaluar(datos);

            Assert.Equal(primero.Pbu.TieneDerecho, segundo.Pbu.TieneDerecho);
            Assert.Equal(primero.Pbu.Explicacion, segundo.Pbu.Explicacion);
            Assert.Equal(primero.AvisoRegimenDiferencial.Motivo, segundo.AvisoRegimenDiferencial.Motivo);
            Assert.Equal(primero.ReglasAplicadas, segundo.ReglasAplicadas);
        }
    }

    private static (Persona Persona, HistoriaLaboral Historia, DateOnly Fecha) Caso(GeneradorDeHistorias generador, Random azar)
    {
        var fecha = new DateOnly(2026, 1, 1);
        var persona = new Persona(fecha.AddDays(-azar.Next(30 * 365, 80 * 365)), azar.Next(2) == 0 ? Sexo.Hombre : Sexo.Mujer);
        return (persona, generador.Historia(), fecha);
    }
}
