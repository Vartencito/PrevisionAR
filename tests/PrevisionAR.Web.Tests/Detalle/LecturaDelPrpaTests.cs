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
        "2016 01.05.2016 31.05.2016 1 PESOS 1#0000,000000 12#0000,5000",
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
    public void Extraer_SumatoriaConTope_DevuelveElTopeQueAplicoAnses()
    {
        // Con tope 1.750.000: 1.000.000 + 1.750.000 + 1.750.000 = 4.500.000 (los dos últimos pasan el tope).
        string[] texto =
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1000000,0000",
            "2016 01.02.2016 29.02.2016 1 PESOS 200000,000000 2000000,0000",
            "2016 01.03.2016 31.03.2016 1 PESOS 250000,000000 2500000,0000",
            "Sumatoria de Remuneraciones $ 4.500.000,0000",
        ];

        var datos = LecturaDelPrpa.Extraer(texto);

        Assert.Equal(1_750_000m, datos.TopeDeAnses);
        Assert.NotNull(datos.Encabezado);
    }

    [Fact]
    public void Extraer_DosEmpleadoresEnUnMes_ElTopeVaSobreLaSumaDelMes()
    {
        // Pluriempleo (Decreto 679/95, art. 24, ap. 3): 02/2016 suma 1.200.000 + 1.300.000 = 2.500.000 y se topea a
        // 1.750.000 como un solo mes. Con el tope por renglón la suma no cerraría: 1.000.000 + 1.200.000 + 1.300.000.
        string[] texto =
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1000000,0000",
            "2016 01.02.2016 29.02.2016 1 PESOS 120000,000000 1200000,0000",
            "2016 01.02.2016 29.02.2016 1 PESOS 130000,000000 1300000,0000",
            "2016 01.03.2016 31.03.2016 1 PESOS 250000,000000 2500000,0000",
            "Sumatoria de Remuneraciones $ 4.500.000,0000",
        ];

        var datos = LecturaDelPrpa.Extraer(texto);

        Assert.Equal(1_750_000m, datos.TopeDeAnses);
        Assert.Equal(3, datos.MesesLeidos);
        Assert.Equal(4, datos.RenglonesLeidos);
        Assert.Contains(datos.Avisos, a => a.Contains("3 meses (4 renglones", StringComparison.Ordinal));
    }

    [Fact]
    public void Extraer_DetalleDeAportesAutonomos_LoSeparaParaSuCuadro()
    {
        string[] texto =
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1000000,0000",
            "Detalle de aportes autonomos",
            "Periodo Desde Hasta Categoria Cantidad Importe",
            "03-2001 08-2004 B 42 12345,67",
            "05-2017 10-2019 01 30 23456,78",
        ];

        var datos = LecturaDelPrpa.Extraer(texto);

        Assert.Equal("03-2001 08-2004 B 42 12345,67\n05-2017 10-2019 01 30 23456,78", datos.Autonomos);
        Assert.Equal(1, datos.MesesLeidos);
    }

    [Fact]
    public void Extraer_SumaQueNoCierraConAutonomos_AvisaDelRecorteProporcional()
    {
        string[] texto =
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1000000,0000",
            "2016 01.02.2016 29.02.2016 1 PESOS 100000,000000 1000000,0000",
            "Sumatoria de Remuneraciones $ 2.100.000,0000",
            "01-2016 02-2016 C 2 500000,00",
        ];

        var datos = LecturaDelPrpa.Extraer(texto);

        Assert.Null(datos.TopeDeAnses);
        Assert.Contains(datos.Avisos, a => a.Contains("R022", StringComparison.Ordinal));
    }

    [Fact]
    public void Extraer_121Meses_LaSumatoriaEsLaDeLos120MasRecientes()
    {
        // R009, criterio 5: el PRPA puede listar un mes de más (el más viejo); ANSES suma los 120 más recientes.
        var texto = Enumerable.Range(0, 121)
            .Select(i => new DateOnly(2007, 7, 1).AddMonths(i))
            .Select(f => $"{f.Year} 01.{f.Month:00}.{f.Year} {DateTime.DaysInMonth(f.Year, f.Month)}.{f.Month:00}.{f.Year} 1 PESOS 1000,000000 {(f.Year == 2007 && f.Month == 7 ? "5000" : "2000")},0000")
            .Append("Sumatoria de Remuneraciones $ 240.000,0000")
            .ToArray();

        var datos = LecturaDelPrpa.Extraer(texto);

        Assert.Equal(121, datos.MesesLeidos);
        Assert.Null(datos.TopeDeAnses);
        Assert.Contains(
            "La suma de los 120 importes actualizados más recientes (el PRPA lista 121 meses; 07/2007 no entra al promedio) da la Sumatoria de Remuneraciones del PRPA",
            datos.Avisos.Single(a => a.StartsWith("La suma", StringComparison.Ordinal)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Extraer_SumaSinTope_SinTopeDeAnses()
    {
        Assert.Null(LecturaDelPrpa.Extraer(Texto).TopeDeAnses);
    }

    [Fact]
    public void Extraer_RenglonMalLeido_LoDejaEnElCuadroParaCorregir()
    {
        var datos = LecturaDelPrpa.Extraer(Texto);

        var noLeidas = RemuneracionesPegadas.Leer(datos.Remuneraciones).NoLeidas;
        Assert.Single(noLeidas);
        Assert.Contains("1#0000", noLeidas[0]);
    }

    [Fact]
    public void Extraer_MesAusente_LoInformaComoFaltante()
    {
        var datos = LecturaDelPrpa.Extraer(Texto);

        // Marzo no está entre enero y abril. Mayo quedó mal leído: aparece en el cuadro para corregir, no como faltante.
        Assert.Equal(["03/2016"], datos.MesesQueFaltan);
    }

    [Fact]
    public void Extraer_LetraOEnLugarDeCero_LaCorrige()
    {
        var datos = LecturaDelPrpa.Extraer(["2016 01.05.2016 31.05.2016 1 PESOS 1OOOOO,OOOOOO 125OOOO,5OOO"]);

        Assert.Equal(1, datos.MesesLeidos);
        Assert.Equal("2016 01.05.2016 31.05.2016 1 PESOS 100000,000000 1250000,5000", datos.Remuneraciones);
    }

    [Fact]
    public void Extraer_SumatoriaSeparadaDeSuRotulo_LaEncuentraSiCierraConElHaber()
    {
        // Así lo devolvió el lector de fotos: el rótulo con el haber y la sumatoria en otro renglón.
        var datos = LecturaDelPrpa.Extraer(
        [
            "Haber Rel. Dep : 1.000,00",
            "Sumatoria de    1000,00    Haber Autonomos :    0,00",
            "- Autonomos    120000,9900    Periodo Dde : 12-2015",
            "DETALLE DE REMUNERACIONES",
        ]);

        Assert.Equal(120_000.99m, datos.Sumatoria);
    }

    [Fact]
    public void Extraer_ImporteDeCuatroDecimalesQueNoCierraConElHaber_NoLoTomaComoSumatoria()
    {
        var datos = LecturaDelPrpa.Extraer(["Haber Rel. Dep : 1.000,00", "Otro    999999,0000", "DETALLE DE REMUNERACIONES"]);

        Assert.Null(datos.Sumatoria);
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
