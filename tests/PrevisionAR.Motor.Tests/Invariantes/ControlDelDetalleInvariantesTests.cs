using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Invariantes;

/// <summary>
/// Reglas que tienen que cumplirse para CUALQUIER detalle del beneficio (R007), con cientos de detalles generados
/// a partir de una semilla fija (siempre los mismos).
/// </summary>
public class ControlDelDetalleInvariantesTests
{
    private const int Detalles = 400;
    private static readonly DateOnly Solicitud = new(2025, 7, 1);

    public static TheoryData<int> Semillas => [3, 1994, 2007];

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Controlar_CualquierDetalle_LaPcNuncaSuperaElTopeYNuncaEsNegativa(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Detalles; i++)
        {
            var detalle = Generar(azar) with { HaberMinimo = Importe(azar, 100_000m) };

            var pc = ControlDelDetalle.Controlar(detalle).Pc!;

            Assert.InRange(pc.AniosComputables, 0, ControlDelDetalle.TopeDeAniosPc);
            Assert.True(pc.Calculada >= 0m);
            Assert.True(pc.Calculada <= ControlDelDetalle.HaberesMinimosPorAnioTopePc * detalle.HaberMinimo!.Value * pc.AniosComputables);
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Controlar_CualquierDetalle_TruncaSinPasarseNiPerderUnCentavo(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Detalles; i++)
        {
            var pap = ControlDelDetalle.Controlar(Generar(azar)).Pap!;

            var exacta = ControlDelDetalle.PorcentajePorAnio * pap.AniosComputables * pap.Promedio;
            Assert.Equal(pap.Calculada, decimal.Round(pap.Calculada, 2));
            Assert.InRange(exacta - pap.Calculada, 0m, 0.0099999999m);
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Controlar_UnMesMas_NuncaBajaLaPap(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Detalles; i++)
        {
            var detalle = Generar(azar);
            var dependencia = detalle.DesdeJulio1994.Dependencia;
            var unMesMas = detalle with
            {
                DesdeJulio1994 = detalle.DesdeJulio1994 with { Dependencia = SumarUnMes(dependencia) },
            };

            var antes = ControlDelDetalle.Controlar(detalle).Pap!;
            var despues = ControlDelDetalle.Controlar(unMesMas).Pap!;

            // Con un solo promedio (sin autónomos ni simultáneos) más meses nunca bajan la prestación.
            if (detalle.DesdeJulio1994.Autonomos.TotalMeses == 0 && detalle.DesdeJulio1994.Simultaneos.TotalMeses == 0)
            {
                Assert.True(despues.Calculada >= antes.Calculada);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Controlar_MismoDetalle_MismoResultado(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Detalles; i++)
        {
            var detalle = Generar(azar);

            var primero = ControlDelDetalle.Controlar(detalle);
            var segundo = ControlDelDetalle.Controlar(detalle);

            Assert.Equal(primero.Pc, segundo.Pc);
            Assert.Equal(primero.Pap, segundo.Pap);
            Assert.Equal(primero.Explicacion, segundo.Explicacion);
        }
    }

    private static DetalleDelBeneficio Generar(Random azar) => new(
        Solicitud,
        HastaJunio1994: Tiempo(azar, maxAnios: 45),
        DesdeJulio1994: Tiempo(azar, maxAnios: 31),
        PromedioDependencia: Importe(azar, 5_000_000m),
        PromedioAutonomos: Importe(azar, 2_000_000m));

    private static TiempoDelDetalle Tiempo(Random azar, int maxAnios) => new(
        new AniosYMeses(azar.Next(maxAnios), azar.Next(12)),
        azar.Next(3) == 0 ? new AniosYMeses(azar.Next(10), azar.Next(12)) : AniosYMeses.Cero,
        azar.Next(4) == 0 ? new AniosYMeses(azar.Next(3), azar.Next(12)) : AniosYMeses.Cero);

    private static decimal Importe(Random azar, decimal maximo) => Math.Round((decimal)azar.NextDouble() * maximo, 2) + 0.01m;

    private static AniosYMeses SumarUnMes(AniosYMeses t) => t.Meses == 11 ? new AniosYMeses(t.Anios + 1, 0) : t with { Meses = t.Meses + 1 };
}
