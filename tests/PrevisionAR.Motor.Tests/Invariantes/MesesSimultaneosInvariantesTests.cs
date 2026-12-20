using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Invariantes;

/// <summary>
/// Reglas del recorte proporcional de los meses simultáneos (ficha R022, Decreto 679/95, art. 24, ap. 5 c) que tienen
/// que cumplirse para cualquier remuneración, renta y tope, con miles de casos generados a partir de una semilla fija.
/// </summary>
public class MesesSimultaneosInvariantesTests
{
    private const int Casos = 2000;

    public static TheoryData<int> Semillas => [7, 120, 2026];

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Recortar_CualquierMes_LaSumaNoPasaElTopeYNingunaParteCrece(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Casos; i++)
        {
            var dependencia = Importe(azar);
            var renta = Importe(azar);
            var tope = Importe(azar);

            var (d, r) = MesesSimultaneos.Recortar(dependencia, renta, tope);

            Assert.InRange(d, 0m, dependencia);
            Assert.InRange(r, 0m, renta);
            if (dependencia + renta > tope)
            {
                Assert.InRange(d + r, tope - 0.0000001m, tope + 0.0000001m);
            }
            else
            {
                Assert.Equal((dependencia, renta), (d, r));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Semillas))]
    public void Recortar_CualquierMesQuePasaElTope_MantieneLaProporcion(int semilla)
    {
        var azar = new Random(semilla);
        for (var i = 0; i < Casos; i++)
        {
            var dependencia = Importe(azar);
            var renta = Importe(azar);
            var tope = Math.Min(Importe(azar), (dependencia + renta) / 2m);

            var (d, r) = MesesSimultaneos.Recortar(dependencia, renta, tope);

            // d / r = dependencia / renta, comparado en productos cruzados para no dividir.
            Assert.InRange((d * renta) - (r * dependencia), -0.0001m, 0.0001m);
        }
    }

    // Importes de 1,00 a 5.000.000,00 con centavos, como los del PRPA.
    private static decimal Importe(Random azar) => azar.Next(100, 500_000_001) / 100m;
}
