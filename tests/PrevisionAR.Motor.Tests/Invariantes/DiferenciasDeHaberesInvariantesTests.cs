using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Invariantes;

/// <summary>
/// Reglas que tienen que cumplirse para CUALQUIER cuadro de diferencias (R015), con cientos de cuadros generados a partir
/// de una semilla fija (siempre los mismos).
/// </summary>
public class DiferenciasDeHaberesInvariantesTests
{
    private const int Cuadros = 200;

    public static TheoryData<int> Semillas => [7, 15, 2026];

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_CualquierCuadro_ElCapitalEsLaSumaYElNetoNoSuperaLaDiferencia(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Cuadros; i++)
        {
            var r = DiferenciasDeHaberes.Calcular(Generar(azar, CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15));

            Assert.Equal(r.Meses.Sum(m => m.Neto), r.Capital);
            Assert.All(r.Meses.Where(m => m.Diferencia > 0m), m => Assert.InRange(m.Neto, 0m, m.Diferencia));
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_CualquierCuadro_AplicarElTopeNuncaDaMasQueNoAplicarlo(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Cuadros; i++)
        {
            var datos = Generar(azar, CriterioDelHaberMaximo.Aplicar);
            var conTope = DiferenciasDeHaberes.Calcular(datos);
            var quince = DiferenciasDeHaberes.Calcular(datos with { Criterio = CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15 });
            var sinTope = DiferenciasDeHaberes.Calcular(datos with { Criterio = CriterioDelHaberMaximo.NoAplicar });

            Assert.True(conTope.Capital <= quince.Capital);
            Assert.True(quince.Capital <= sinTope.Capital);
        }
    }

    private static DatosDeDiferencias Generar(Random azar, CriterioDelHaberMaximo criterio)
    {
        var cantidad = azar.Next(1, 25);
        var meses = Enumerable.Range(0, cantidad).Select(i =>
        {
            var sinTope = Importe(azar, 100_000m, 6_000_000m);
            var conTope = Math.Min(sinTope, Importe(azar, 1_000_000m, 4_000_000m));
            return new MesAComparar(2030 + (i / 12), (i % 12) + 1, Importe(azar, 100_000m, 5_000_000m), sinTope, conTope);
        }).ToList();
        return new DatosDeDiferencias(meses, criterio)
        {
            SolicitudParaElProporcional = azar.Next(2) == 0 ? new DateOnly(2030, 1, azar.Next(1, 32)) : null,
            PorcentajeDeObraSocial = azar.Next(2) == 0 ? azar.Next(0, 11) / 100m : null,
        };
    }

    private static decimal Importe(Random azar, decimal minimo, decimal maximo) =>
        Math.Round(minimo + ((maximo - minimo) * (decimal)azar.NextDouble()), 2);
}
