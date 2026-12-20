using PrevisionAR.Motor.ValoresOficiales;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>
/// Lectura tolerante de los renglones del PRPA (ADR 0019 y 0024). Los errores son los que cometió el lector de Windows
/// con un PRPA real el 09/12/2026 (el PDF no está en el repo); los importes son ficticios.
/// </summary>
public class RenglonesDelPrpaTests
{
    private static RenglonDelPrpa Uno(string linea) => Assert.Single(RenglonesDelPrpa.Leer([linea]));

    [Fact]
    public void Leer_RenglonBienLeido_TomaMesEImportes()
    {
        var renglon = Uno("2016    01.03.2016    31.03.2016    1 PESOS    [dato privado]    [dato privado]");

        Assert.Equal((2016, 3, [dato privado]m, [dato privado]m), (renglon.Anio, renglon.Mes, renglon.Original, renglon.Actualizado));
        Assert.Empty(renglon.Arreglos);
    }

    [Theory]
    [InlineData("2016    01.05,2016    31.05.2016    1 PESOS    100,000000    200,0000", 5)]
    [InlineData("2018    01.01.2018    31,01,2018    1 PESOS    100,000000    200,0000", 1)]
    [InlineData("2016    01.04.2016    04,2016    1 PESOS    100,000000    200,0000", 4)]
    [InlineData("2021    01 12.2021    31.12.2021    1 PESOS    100,000000    200,0000", 12)]
    [InlineData("2025    04.2025    30.04.2025    1 PESOS    100,000000    200,0000", 4)]
    public void Leer_FechaDanada_TomaElMesIgual(string linea, int mes)
    {
        var renglon = Uno(linea);

        Assert.Equal(mes, renglon.Mes);
        Assert.Equal(100m, renglon.Original);
        Assert.Equal(200m, renglon.Actualizado);
    }

    [Fact]
    public void Leer_BarraEnLugarDeComa_LeeElImporteYLoAvisa()
    {
        var renglon = Uno("2024    01.06.2024    30.06.2024    1 PESOS    [dato privado]    [dato privado]");

        Assert.Equal([dato privado]m, renglon.Original);
        Assert.Contains("\"[dato privado]\" leído como importe", renglon.Arreglos);
    }

    [Fact]
    public void Leer_ImporteCortado_QuedaSinEseImporte()
    {
        var renglon = Uno("2017    01.05.2017    31.05.2017    1 PESOS    63678,    [dato privado]");

        Assert.Null(renglon.Original);
        Assert.Equal([dato privado]m, renglon.Actualizado);
    }

    [Fact]
    public void Leer_ImportesEnElRenglonDeArriba_LosJuntaConSuMes()
    {
        var renglones = RenglonesDelPrpa.Leer(
        [
            "2017    01.09.2017    30.09.2017    1 PESOS    [dato privado]    [dato privado]",
            "[dato privado]    [dato privado]",
            "2017    01.10.2017    31.10.2017    1 PESOS",
        ]);

        Assert.Equal(2, renglones.Count);
        Assert.Equal(([dato privado]m, [dato privado]m), (renglones[1].Original!.Value, renglones[1].Actualizado!.Value));
        Assert.Contains("importes leídos en un renglón aparte", renglones[1].Arreglos);
    }

    [Fact]
    public void Leer_RenglonSueltoEntreDosVacios_LoUsaUnaSolaVez()
    {
        var renglones = RenglonesDelPrpa.Leer(
        [
            "2017    01.09.2017    30.09.2017    1 PESOS",
            "[dato privado]    [dato privado]",
            "2017    01.10.2017    31.10.2017    1 PESOS",
        ]);

        Assert.Equal([dato privado]m, renglones[0].Original);
        Assert.Null(renglones[1].Original);
        Assert.Null(renglones[1].Actualizado);
    }

    [Theory]
    [InlineData("2O16    01.05.2016    31.05.2016    1 PESOS    100,000000    200,0000")]
    [InlineData("2016    01.05.2016    31.05.2016    1 PES0S    100,000000    200,0000")]
    [InlineData("2016 01.01.2016 31.03.2016 3 PESOS 100,000000 200,0000")]
    public void Extraer_RenglonQueNoSeEntiende_VaAlCuadroParaCorregir(string linea)
    {
        var datos = LecturaDelPrpa.Extraer([linea]);

        Assert.Equal(0, datos.MesesLeidos);
        Assert.Single(RemuneracionesPegadas.Leer(datos.Remuneraciones).NoLeidas);
    }

    [Fact]
    public void Extraer_RenglonIncompleto_NoLoLeeAMediasElCuadro()
    {
        var datos = LecturaDelPrpa.Extraer(["2017    01.05.2017    31.05.2017    1 PESOS    63678,    [dato privado]"]);

        var leidas = RemuneracionesPegadas.Leer(datos.Remuneraciones);
        Assert.Empty(leidas.Meses);
        Assert.Contains("Falta un importe en 05/2017", leidas.NoLeidas[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Extraer_SinSerieYConArreglos_AvisaLosArreglosPorMes()
    {
        var datos = LecturaDelPrpa.Extraer(["2016    01.05,2016    31.05.2016    1 PESOS    100,000000    200,0000"], serie: null);

        Assert.Contains(datos.Avisos, a => a.Contains("no tiene la serie de índices", StringComparison.Ordinal));
        Assert.Contains(datos.Avisos, a => a.StartsWith("05/2016, leído con arreglos", StringComparison.Ordinal) && a.Contains("01.05,2016", StringComparison.Ordinal));
    }

    [Fact]
    public void Extraer_SumaDeLosActualizados_LaComparaConLaSumatoria()
    {
        string[] renglones =
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100,000000 200,5000",
            "2016 01.02.2016 29.02.2016 1 PESOS 100,000000 300,2500",
        ];

        var bien = LecturaDelPrpa.Extraer([.. renglones, "Sumatoria de Remuneraciones $ 500,7500"]);
        var mal = LecturaDelPrpa.Extraer([.. renglones, "Sumatoria de Remuneraciones $ 900,7500"]);

        Assert.Contains(bien.Avisos, a => a.StartsWith("La suma de los 2 importes actualizados da la Sumatoria", StringComparison.Ordinal));
        Assert.Contains(mal.Avisos, a => a.Contains("no da la Sumatoria", StringComparison.Ordinal));
    }

    [Fact]
    public void Extraer_SumatoriaConTope_EncuentraElTopeQueCierra()
    {
        // 200,5 + 250 (300,25 limitado a 250) = 450,50.
        var datos = LecturaDelPrpa.Extraer(
        [
            "2016 01.01.2016 31.01.2016 1 PESOS 100,000000 200,5000",
            "2016 01.02.2016 29.02.2016 1 PESOS 100,000000 300,2500",
            "Sumatoria de Remuneraciones $ 450,5000",
        ]);

        Assert.Contains(datos.Avisos, a => a.Contains("si los meses que pasan 250,00 se toman por ese importe", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("DETALLE DE REMUNERACIONES")]
    [InlineData("2016 01.01.2016 31.01.2016 3 PESOS 100,000000 200,0000")]
    [InlineData("Periodo Dde : 12-2015 Hasta: 11-2025")]
    public void Leer_RenglonQueNoEsUnMes_NoLoToma(string linea)
    {
        Assert.Empty(RenglonesDelPrpa.Leer([linea]));
    }

    [Fact]
    public void LineaNormal_FormatoDelPrpa()
    {
        Assert.Equal("2016 01.02.2016 29.02.2016 1 PESOS [dato privado] [dato privado]", RenglonesDelPrpa.LineaNormal(2016, 2, [dato privado]m, [dato privado]m));
    }
}

/// <summary>Control de la lectura con la serie de índices (ADR 0024, ajuste 2).</summary>
public class ControlDeLaLecturaTests
{
    // Serie ficticia: 01 a 03/2030 = 100, 04/2030 = 200. Coeficiente del índice de 04/2030 sobre enero: 2.
    private static readonly SerieDeIndices SerieFicticia = new(
        [new(2030, 1, 100m), new(2030, 2, 100m), new(2030, 3, 100m), new(2030, 4, 200m)],
        [new("Disp. ficticia", "IF-ficticio", "https://www.argentina.gob.ar/ficticia", new DateOnly(2030, 3, 31), new DateOnly(2030, 4, 1), 2030, 4)]);

    private static RenglonDelPrpa Renglon(int mes, decimal? original, decimal? actualizado) =>
        new(2030, mes, original, actualizado, $"renglón {mes}", []);

    [Fact]
    public void Controlar_RenglonesQueCierran_LosVerificaYDiceElIndice()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 20m), Renglon(2, 15m, 30m), Renglon(3, 1m, 2m)], SerieFicticia);

        Assert.Equal(3, hecho.Verificados);
        Assert.Equal("04/2030", hecho.MesDelIndice);
        Assert.Equal(200m, hecho.IndiceUsado);
        Assert.StartsWith("Control con el índice: 3 de 3 renglones cierran con el índice de 04/2030", hecho.Avisos[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Controlar_DigitoMalLeido_NoCierraYMuestraLoEsperado()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 20m), Renglon(2, 15m, 30m), Renglon(3, 1m, 7m)], SerieFicticia);

        var malo = hecho.Renglones[2];
        Assert.Equal(EstadoDelRenglon.NoCierra, malo.Estado);
        Assert.Equal(2m, malo.Esperado);
        Assert.Contains(hecho.Avisos, a => a.Contains("03/2030 (según el índice: 2,0000)", StringComparison.Ordinal));
    }

    [Fact]
    public void Controlar_FaltaElActualizado_LoCalculaYLoMarca()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 20m), Renglon(2, 15m, 30m), Renglon(3, 1.23m, null)], SerieFicticia);

        Assert.Equal(EstadoDelRenglon.Completado, hecho.Renglones[2].Estado);
        Assert.Equal(2.46m, hecho.Renglones[2].Renglon.Actualizado);
        Assert.Contains(hecho.Avisos, a => a.StartsWith("Completados con el índice (revíselos contra el PDF): 03/2030", StringComparison.Ordinal));
    }

    [Fact]
    public void Controlar_FaltaElOriginal_LoCalculaSoloSiVuelveADarElActualizado()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 20m), Renglon(2, 15m, 30m), Renglon(3, null, 2.46m)], SerieFicticia);

        Assert.Equal(EstadoDelRenglon.Completado, hecho.Renglones[2].Estado);
        Assert.Equal(1.23m, hecho.Renglones[2].Renglon.Original);
    }

    [Fact]
    public void Controlar_IndiceQueRigeVariosMeses_NombraElTramoYAclaraQueEsSoloControl()
    {
        // 01 a 03/2030 tienen el mismo índice (100): un PRPA de diciembre de 2029 se controla con el tramo entero.
        var serie = new SerieDeIndices(
            [new(2029, 12, 50m), new(2030, 1, 100m), new(2030, 2, 100m), new(2030, 3, 100m)],
            [new("Disp. ficticia", "IF-ficticio", "https://www.argentina.gob.ar/ficticia", new DateOnly(2029, 12, 31), new DateOnly(2030, 1, 1), 2030, 3)]);

        var hecho = ControlDeLaLectura.Controlar([new RenglonDelPrpa(2029, 12, 10m, 20m, "r", [])], serie);

        Assert.Contains("índice que rige de 01/2030 a 03/2030", hecho.Avisos[0], StringComparison.Ordinal);
        Assert.Contains("el mes del índice para el cálculo lo elige usted", hecho.Avisos[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Controlar_PrpaQueRedondea_LoDetecta()
    {
        // 1 × 200/300 = 0,66666…: truncado da 0,6666 y redondeado 0,6667.
        var serie = new SerieDeIndices(
            [new(2030, 1, 300m), new(2030, 2, 300m), new(2030, 3, 300m), new(2030, 4, 200m)],
            [new("Disp. ficticia", "IF-ficticio", "https://www.argentina.gob.ar/ficticia", new DateOnly(2030, 3, 31), new DateOnly(2030, 4, 1), 2030, 4)]);

        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 1m, 0.6667m)], serie);

        Assert.Equal(1, hecho.Verificados);
        Assert.False(hecho.Truncado);
    }

    [Fact]
    public void Controlar_RenglonConAnioFueraDeLaSerie_NoApagaElControl()
    {
        var hecho = ControlDeLaLectura.Controlar(
            [Renglon(1, 10m, 20m), Renglon(2, 15m, 30m), new RenglonDelPrpa(2036, 3, 1m, 2m, "año mal leído", [])], SerieFicticia);

        Assert.Equal(2, hecho.Verificados);
        Assert.Equal("04/2030", hecho.MesDelIndice);
    }

    [Fact]
    public void Controlar_TodosIncompletos_NoInventaUnControl()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, null), Renglon(2, null, 30m)], SerieFicticia);

        Assert.Null(hecho.MesDelIndice);
        Assert.All(hecho.Renglones, r => Assert.Equal(EstadoDelRenglon.Incompleto, r.Estado));
    }

    [Fact]
    public void Controlar_SinSerie_NoControlaYLoDice()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 20m)], null);

        Assert.Null(hecho.MesDelIndice);
        Assert.Equal(0, hecho.Verificados);
        Assert.Contains("no tiene la serie de índices", hecho.Avisos[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Controlar_NingunIndiceCierra_NoInventaUnControl()
    {
        var hecho = ControlDeLaLectura.Controlar([Renglon(1, 10m, 21m), Renglon(2, 15m, 33m)], SerieFicticia);

        Assert.Null(hecho.MesDelIndice);
        Assert.Contains("No se encontró un índice", hecho.Avisos[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Extraer_Los120MesesDeCd001ConErroresDelLector_RecuperaLos120()
    {
        // Caso dorado CD-001 (anonimizado, en el repo): se arman los 120 renglones y se les ponen los errores que
        // cometió el lector de Windows con el PRPA real.
        var serie = CargaDeIndices.DelPrograma().Serie;
        var lineas = PrevisionAR.Tests.Compartido.PrpaCd001.Meses
            .Select(m => RenglonesDelPrpa.LineaNormal(m.Anio, m.Mes, m.Original, m.Actualizado).Replace(" ", "    ", StringComparison.Ordinal))
            .ToList();
        lineas[4] = lineas[4].Replace("30.04.2016", "04,2016", StringComparison.Ordinal);         // fecha incompleta
        lineas[17] = lineas[17].Replace("[dato privado]", "63678,", StringComparison.Ordinal);       // original cortado
        lineas[27] = lineas[27].Replace(",4800", ",", StringComparison.Ordinal);                    // actualizado cortado (03/2018)
        lineas[102] = lineas[102].Replace("[dato privado]", "[dato privado]", StringComparison.Ordinal);
        lineas[22] = lineas[22].Replace("1 PESOS    [dato privado]    [dato privado]", "1 PESOS", StringComparison.Ordinal);
        lineas.Insert(22, "[dato privado]    [dato privado]");                                          // importes en otro renglón

        lineas.Insert(0, "Sumatoria de Remuneraciones $ [dato privado]");   // la del PRPA de CD-001, con tope

        var datos = LecturaDelPrpa.Extraer(lineas, serie);

        Assert.Equal(120, datos.MesesLeidos);
        Assert.Empty(datos.MesesQueFaltan);
        Assert.Empty(RemuneracionesPegadas.Leer(datos.Remuneraciones).NoLeidas);
        var leidos = RemuneracionesPegadas.Leer(datos.Remuneraciones).Meses
            .Select(m => (m.Anio, m.Mes, m.Remuneracion, m.ActualizadaInformada!.Value)).ToList();
        Assert.Equal(PrevisionAR.Tests.Compartido.PrpaCd001.Meses, leidos);
        Assert.Equal("12/2025", datos.Control!.MesDelIndice);
        Assert.Contains(datos.Avisos, a => a.Contains("si los meses que pasan [dato privado] se toman por ese importe", StringComparison.Ordinal));
        Assert.Equal(["09/2019", "10/2019", "11/2019"], datos.Control.Renglones.Where(r => r.Estado == EstadoDelRenglon.NoCierra).Select(r => r.Renglon.MesYAnio));
    }
}
