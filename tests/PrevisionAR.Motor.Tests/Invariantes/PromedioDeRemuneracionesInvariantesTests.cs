using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Invariantes;

/// <summary>
/// Reglas que tienen que cumplirse para CUALQUIER conjunto de 120 remuneraciones (R009), con cientos de conjuntos
/// generados a partir de una semilla fija (siempre los mismos).
/// </summary>
public class PromedioDeRemuneracionesInvariantesTests
{
    private const int Conjuntos = 200;

    public static TheoryData<int> Semillas => [7, 120, 2026];

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_CualquierConjunto_PromedioEntreElMenorYElMayorMes(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Conjuntos; i++)
        {
            var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Generar(azar)));

            var promedio = resultado.Promedio!.Value;
            Assert.InRange(promedio, Centavos(resultado.Detalle.Min(m => m.Computada)), resultado.Detalle.Max(m => m.Computada));
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_CualquierConjunto_TruncaSinPasarseNiPerderUnCentavo(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Conjuntos; i++)
        {
            var resultado = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(Generar(azar)));

            var exacto = resultado.Detalle.Sum(m => m.Computada) / PromedioDeRemuneraciones.MesesDelPromedio;
            Assert.Equal(resultado.Promedio, decimal.Round(resultado.Promedio!.Value, 2));
            Assert.InRange(exacto - resultado.Promedio.Value, 0m, 0.0099999999m);
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_ConTope_NingunMesLoSuperaYElPromedioNoSube(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Conjuntos; i++)
        {
            var meses = Generar(azar);
            var tope = Math.Round((decimal)azar.NextDouble() * 3_000_000m, 2) + 1m;

            var conTope = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses) { Tope = tope });
            var sinTope = PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses));

            Assert.All(conTope.Detalle, m => Assert.True(m.Computada <= tope));
            Assert.True(conTope.Promedio <= sinTope.Promedio);
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Calcular_MesesEnOtroOrden_MismoResultado(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Conjuntos; i++)
        {
            var meses = Generar(azar);
            var mezclados = meses.OrderBy(_ => azar.Next()).ToList();

            Assert.Equal(
                PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(meses)).Promedio,
                PromedioDeRemuneraciones.Calcular(new DatosDelPromedio(mezclados)).Promedio);
        }
    }

    private static decimal Centavos(decimal importe) => Math.Round(importe, 2, MidpointRounding.ToZero);

    /// <summary>120 meses consecutivos con remuneraciones y coeficientes al azar, como en un PRPA.</summary>
    private static List<RemuneracionMensual> Generar(Random azar)
    {
        var inicio = new DateOnly(2000 + azar.Next(25), 1 + azar.Next(12), 1);
        return Enumerable.Range(0, PromedioDeRemuneraciones.MesesDelPromedio)
            .Select(i => inicio.AddMonths(i))
            .Select(f => new RemuneracionMensual(
                f.Year,
                f.Month,
                Math.Round((decimal)azar.NextDouble() * 2_000_000m, 2) + 0.01m,
                Math.Round(1m + ((decimal)azar.NextDouble() * 50m), 6)))
            .ToList();
    }
}
