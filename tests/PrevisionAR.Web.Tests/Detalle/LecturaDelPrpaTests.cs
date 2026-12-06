using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Datos del PRPA en el texto leído del PDF (ADR 0019). Todo ficticio.</summary>
public class LecturaDelPrpaTests
{
    private static readonly string[] Texto =
    [
        "ADMINISTRACIÓN NACIONAL DE LA SEGURIDAD SOCIAL",
        "Detalle de remuneraciones",
        "Año Desde Hasta Cant. Moneda Original Actualizado",
        "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000",
        "2016 01.02.2016 29.02.2016 1 PESOS 100000,000000 1250000,5000",
        "2016 01.04.2016 30.04.2016 1 PESOS 100000,000000 1250000,5000",
        "2016 01.05.2016 31.05.2016 1 PESOS 1OOOOO,OOOOOO 125OOOO,5OOO",
        "Sumatoria de Remuneraciones $ 3.750.001,5000",
        "Haber Rel. Dep.",
        "1.250.000,50",
        "Haber Autónomos 0,00",
    ];

    [Fact]
    public void Extraer_TextoDelPrpa_SeparaLosMesesYLosImportesConRotulo()
    {
        var datos = LecturaDelPrpa.Extraer(Texto);

        Assert.Equal(4, datos.Remuneraciones.Split('\n').Length);
        Assert.Equal(3, datos.MesesLeidos);
        Assert.Equal(1_250_000.50m, datos.HaberRelDep);
        Assert.Equal(3_750_001.5m, datos.Sumatoria);
    }

    [Fact]
    public void Extraer_RenglonMalLeido_LoDejaEnElCuadroParaCorregir()
    {
        var datos = LecturaDelPrpa.Extraer(Texto);

        var noLeidas = RemuneracionesPegadas.Leer(datos.Remuneraciones).NoLeidas;
        Assert.Single(noLeidas);
        Assert.Contains("1OOOOO", noLeidas[0]);
    }

    [Fact]
    public void Extraer_MesAusente_LoInformaComoFaltante()
    {
        var datos = LecturaDelPrpa.Extraer(Texto);

        // Marzo no está entre enero y abril. Mayo quedó mal leído: aparece en el cuadro para corregir, no como faltante.
        Assert.Equal(["03/2016"], datos.MesesQueFaltan);
    }

    [Fact]
    public void Extraer_RotuloRepetidoConImportesDistintos_NoEligeNinguno()
    {
        var datos = LecturaDelPrpa.Extraer(["Haber Rel. Dep. 1.000,00", "Haber Rel. Dep. 2.000,00"]);

        Assert.Null(datos.HaberRelDep);
    }

    [Fact]
    public void Extraer_RotuloSinImporteConDecimales_NoTomaFechasNiCantidades()
    {
        var datos = LecturaDelPrpa.Extraer(["Haber Rel. Dep. 01.12.2025 120"]);

        Assert.Null(datos.HaberRelDep);
    }

    [Fact]
    public void Extraer_SinNadaDelPrpa_TodoVacio()
    {
        var datos = LecturaDelPrpa.Extraer(["Otro documento", "sin remuneraciones"]);

        Assert.Equal(string.Empty, datos.Remuneraciones);
        Assert.Equal(0, datos.MesesLeidos);
        Assert.Empty(datos.MesesQueFaltan);
        Assert.Null(datos.HaberRelDep);
        Assert.Null(datos.Sumatoria);
    }
}
