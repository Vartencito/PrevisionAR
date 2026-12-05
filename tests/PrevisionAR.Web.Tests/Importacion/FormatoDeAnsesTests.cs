using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>
/// Historia laboral con el formato del PDF de ANSES (issue #75). La plantilla copia el formato de una muestra real
/// (renglones como los entrega <see cref="LectorDePdf"/>), pero todos los datos son inventados (regla 6): titular,
/// empresas, CUIT, fechas e importes.
/// </summary>
public class FormatoDeAnsesTests
{
    private const string Encabezado = """
        APELLIDO Y NOMBRE: FICTICIO PRUEBA JUAN    20111111112 05/12/2026 10:00:00
        NRO DE DOCUMENTO: DU 11111111    ACREDITADO
        CUIT/L VIGENTE: 20-11111111-2
        TODA LA HISTORIA LABORAL
        """;

    private const string ResumenDeLaPlantilla = """
        RESUMEN HISTORIA LABORAL
        RAZÓN SOCIAL    CUIT/CUENTA    DESDE    HASTA
        METALURGICA LOS ALAMOS SA    30-70000001-6    04/2019    10/2019
        SERVICIOS DEL PLATA S R L    30-70000002-4    02/2021    11/2022
        """;

    private const string RelacionDeLaPlantilla = """
        RELACIÓN LABORAL
        RAZÓN SOCIAL    CUIT    FECHA    CUENTA    FECHA ALTA FECHA BAJA    MOD.    TRABAJ    CUIL/T ALTA
        MOVIMIENTO MOVIMIENTO TEMPRANA TEMPRANA    CONTR.    AGROP    TEMPRANA
        SERVICIOS DEL PLATA
        30-70000002-4    10/02/2021    MR    06/02/2021    008    N    20-11111111-2
        S.R.L.
        METALURGICA LOS
        30-70000001-6    23/10/2019    BT    08/04/2019 23/10/2019    014    N    20-11111111-2
        ALAMOS SA
        """;

    private const string SinServiciosAntesDe1994 = """
        HASTA 06/94
        NO REGISTRA
        DESDE 07/94
        """;

    private const string TituloDeAportes = """
        APORTES EN RELACIÓN DE DEPENDENCIA POSTERIORES AL 07/94 (INCLUSIVE)
        RAZÓN SOCIAL    CUIT    P    T.R.    PERÍODO    DIAS HORAS    REM    REM    REM.    S.A.C.
        TOTAL    IMP. SS    REG. ESP.
        """;

    private const string SeccionesFinales = """
        HISTÓRICO DE AUTÓNOMOS
        NO REGISTRA
        AUTÓNOMOS
        NO REGISTRA
        MONOTRIBUTO
        NO REGISTRA
        CASAS PARTICULARES
        NO REGISTRA
        2 / 3
        APELLIDO Y NOMBRE: FICTICIO PRUEBA, JUAN    CUIT/L: VIGENTE: 20-11111111-2
        RECONOCIMIENTO DE SERVICIOS
        NO REGISTRA
        3 / 3
        """;

    // Metalúrgica de 04/2019 a 10/2019 y Servicios del Plata de 02/2021 a 11/2022, con salto de página en el medio.
    // Los renglones se separan con \n, como los entrega LectorDePdf, aunque este archivo tenga fines de línea CRLF.
    private static string Plantilla(string? aportes = null, string resumen = ResumenDeLaPlantilla, string relacion = RelacionDeLaPlantilla, string finales = SeccionesFinales) =>
        string.Join('\n', Encabezado, resumen, relacion, SinServiciosAntesDe1994, TituloDeAportes, aportes ?? AportesDeLaPlantilla(), finales)
            .ReplaceLineEndings("\n");

    private static string AportesDeLaPlantilla()
    {
        var renglones = new List<string>();
        renglones.AddRange(Meses("METALURGICA LOS ALAMO", "30-70000001-6", new DateOnly(2019, 4, 1), new DateOnly(2019, 10, 1)));
        renglones.AddRange(Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 2, 1), new DateOnly(2021, 10, 1)));
        renglones.Add("1 / 3");
        renglones.Add("APELLIDO Y NOMBRE: FICTICIO PRUEBA, JUAN    CUIT/L: VIGENTE: 20-11111111-2");
        renglones.Add("RAZÓN SOCIAL    CUIT    P    T.R.    PERÍODO    DIAS HORAS    REM    REM    REM.    S.A.C.");
        renglones.Add("TOTAL    IMP. SS    REG. ESP.");
        renglones.AddRange(Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 11, 1), new DateOnly(2022, 11, 1)));
        return string.Join('\n', renglones);
    }

    // Un renglón de aportes por mes, con importes inventados (a veces pegados, como en el PDF).
    private static IEnumerable<string> Meses(string nombre, string cuit, DateOnly desde, DateOnly hasta)
    {
        for (var mes = desde; mes <= hasta; mes = mes.AddMonths(1))
        {
            yield return $"{nombre}    {cuit}    C    {mes:MM'/'yyyy}    30    0    1.234.567,89 1.229.567,89    0,00    0,00";
        }
    }

    private static ResultadoDeImportacion Leer(string texto) => ImportadorDeHistoriaLaboral.Leer(texto);

    // Criterios 1, 2, 3, 4, 5 y 9: la plantilla completa da un período por trabajo, con alta y baja exactas.
    [Fact]
    public void Leer_PlantillaDeAnses_UnPeriodoPorTrabajoConAltaYBajaExactas()
    {
        var resultado = Leer(Plantilla());

        Assert.Collection(
            resultado.Periodos,
            metalurgica =>
            {
                Assert.Equal("METALURGICA LOS ALAMOS SA (CUIT 30-70000001-6)", metalurgica.Empleador);
                Assert.Equal(new DateOnly(2019, 4, 8), metalurgica.Desde);
                Assert.Equal(new DateOnly(2019, 10, 23), metalurgica.Hasta);
                Assert.Equal(TipoDeServicio.RelacionDeDependencia, metalurgica.Tipo);
                Assert.Null(metalurgica.Observacion);
            },
            servicios =>
            {
                Assert.Equal("SERVICIOS DEL PLATA S R L (CUIT 30-70000002-4)", servicios.Empleador);
                Assert.Equal(new DateOnly(2021, 2, 6), servicios.Desde);
                Assert.Null(servicios.Hasta);
                Assert.Contains("sigue trabajando", servicios.Observacion, StringComparison.Ordinal);
            });
        Assert.Empty(resultado.NoLeidas);
    }

    // Criterio 1: sin acentos (texto copiado de un visor que los pierde) también se reconoce.
    [Fact]
    public void Leer_TitulosSinAcentos_TambienReconoceElFormato()
    {
        var texto = Plantilla().Replace("Ó", "O", StringComparison.Ordinal).Replace("Í", "I", StringComparison.Ordinal);

        Assert.True(FormatoDeAnses.Reconoce(texto));
        Assert.Equal(2, Leer(texto).Periodos.Count);
    }

    // Criterio 1: otro texto sigue con el importador genérico.
    [Fact]
    public void Reconoce_TextoSinLosTitulosDeAnses_Falso()
    {
        Assert.False(FormatoDeAnses.Reconoce("EMPRESA FICTICIA SA  30-70000001-6  01/03/1995  31/12/2004"));
        Assert.False(FormatoDeAnses.Reconoce("RELACIÓN LABORAL\nEMPRESA FICTICIA SA  01/03/1995  31/12/2004"));
    }

    // Criterio 1: el texto copiado del visor de PDF trae los espacios de otra forma (columnas alineadas).
    [Fact]
    public void Leer_RenglonesConEspaciosDeAlineacion_LeeIgual()
    {
        var texto = Plantilla().Replace("    ", "          ", StringComparison.Ordinal).Replace("\n", "\n   ", StringComparison.Ordinal);

        var resultado = Leer(texto);

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Empty(resultado.NoLeidas);
    }

    // Criterio 3: sin resumen, el nombre sale del renglón de aportes, sin las columnas P y T.R.
    [Fact]
    public void Leer_SinResumen_UsaElNombreDeLosAportesSinColumnas()
    {
        var resultado = Leer(Plantilla(resumen: "RESUMEN HISTORIA LABORAL\nNO REGISTRA"));

        Assert.Equal("METALURGICA LOS ALAMO (CUIT 30-70000001-6)", resultado.Periodos[0].Empleador);
    }

    // Criterio 4: sin alta ni baja en esos meses se toma el mes completo y se avisa.
    [Fact]
    public void Leer_SinRelacionLaboral_MesesCompletosConObservacion()
    {
        var resultado = Leer(Plantilla(relacion: "RELACIÓN LABORAL\nNO REGISTRA"));

        var metalurgica = resultado.Periodos[0];
        Assert.Equal(new DateOnly(2019, 4, 1), metalurgica.Desde);
        Assert.Equal(new DateOnly(2019, 10, 31), metalurgica.Hasta);
        Assert.Contains("alta registrada en 04/2019", metalurgica.Observacion, StringComparison.Ordinal);
        Assert.Contains("baja registrada en 10/2019", metalurgica.Observacion, StringComparison.Ordinal);
        Assert.Equal(new DateOnly(2022, 11, 30), resultado.Periodos[1].Hasta);
    }

    // Criterio 6: un hueco de meses sin aportes corta el período y se avisa en los dos tramos.
    [Fact]
    public void Leer_HuecoSinAportes_CortaElPeriodoConObservacion()
    {
        var aportes = string.Join(
            '\n',
            Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 2, 1), new DateOnly(2021, 6, 1))
                .Concat(Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 9, 1), new DateOnly(2022, 11, 1))));

        var servicios = Leer(Plantilla(aportes)).Periodos.Where(p => p.Empleador.Contains("30-70000002-4", StringComparison.Ordinal));

        Assert.Collection(
            servicios,
            antes =>
            {
                Assert.Equal(new DateOnly(2021, 2, 6), antes.Desde);
                Assert.Equal(new DateOnly(2021, 6, 30), antes.Hasta);
                Assert.Contains("de 07/2021 a 08/2021", antes.Observacion, StringComparison.Ordinal);
            },
            despues =>
            {
                Assert.Equal(new DateOnly(2021, 9, 1), despues.Desde);
                Assert.Contains("se toma desde el primer día del mes", despues.Observacion, StringComparison.Ordinal);
                Assert.Null(despues.Hasta);
                Assert.Contains("de 07/2021 a 08/2021", despues.Observacion, StringComparison.Ordinal);
                Assert.Contains("sigue trabajando", despues.Observacion, StringComparison.Ordinal);
            });
    }

    // Criterio 7: un empleador del resumen sin aportes mes a mes se propone con los meses del resumen.
    [Fact]
    public void Leer_EmpleadorSoloEnElResumen_UsaSusMesesConObservacion()
    {
        var aportes = string.Join('\n', Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 2, 1), new DateOnly(2022, 11, 1)));

        var resultado = Leer(Plantilla(aportes));
        var metalurgica = resultado.Periodos[0];

        Assert.Equal(new DateOnly(2019, 4, 1), metalurgica.Desde);
        Assert.Equal(new DateOnly(2019, 10, 31), metalurgica.Hasta);
        Assert.Contains("no tiene aportes mes a mes", metalurgica.Observacion, StringComparison.Ordinal);
    }

    // Criterio 8: una sección que todavía no se lee, con contenido, se informa renglón por renglón.
    [Fact]
    public void Leer_SeccionConContenidoQueNoSeLee_InformaCadaRenglon()
    {
        var finales = SeccionesFinales.ReplaceLineEndings("\n").Replace(
            "MONOTRIBUTO\nNO REGISTRA",
            "MONOTRIBUTO\nCATEGORIA    DESDE    HASTA\nB    01/2015    12/2016",
            StringComparison.Ordinal);

        var resultado = Leer(Plantilla(finales: finales));

        // También el renglón sin dígitos (los títulos de sus columnas): en esas secciones se informa todo.
        Assert.Collection(
            resultado.NoLeidas,
            titulos => Assert.Equal("CATEGORIA DESDE HASTA", titulos.Texto),
            fila =>
            {
                Assert.Equal("B 01/2015 12/2016", fila.Texto);
                Assert.Contains("\"MONOTRIBUTO\" todavía no se lee", fila.Motivo, StringComparison.Ordinal);
            });
        Assert.Equal(2, resultado.Periodos.Count);
    }

    // Criterio 8: servicios anteriores a 07/94 tampoco se ignoran.
    [Fact]
    public void Leer_ServiciosAntesDe1994_SeInformanSinProponer()
    {
        var texto = Plantilla().Replace("HASTA 06/94\nNO REGISTRA", "HASTA 06/94\nFABRICA VIEJA SA    30-70000003-2    05/1985    04/1990", StringComparison.Ordinal);

        var resultado = Leer(texto);

        Assert.Contains("\"HASTA 06/94\"", Assert.Single(resultado.NoLeidas).Motivo, StringComparison.Ordinal);
        Assert.Equal(2, resultado.Periodos.Count);
    }

    // Criterio 9: el encabezado con la fecha de emisión no arma un período ni un aviso.
    [Fact]
    public void Leer_EncabezadoConFechaDeEmision_NoProponeNada()
    {
        var resultado = Leer(Plantilla());

        Assert.DoesNotContain(resultado.Periodos, p => p.Empleador.Contains("APELLIDO", StringComparison.Ordinal));
        Assert.DoesNotContain(resultado.Periodos, p => p.Desde == new DateOnly(2026, 12, 5));
    }

    // Criterio 7: sin "hasta" en el resumen, el período queda abierto y la observación lo dice.
    [Fact]
    public void Leer_EmpleadorSoloEnElResumenSinHasta_SigueTrabajandoConObservacion()
    {
        var resumen = ResumenDeLaPlantilla.ReplaceLineEndings("\n").Replace("04/2019    10/2019", "04/2019", StringComparison.Ordinal);
        var aportes = string.Join('\n', Meses("SERVICIOS DEL PLATA S", "30-70000002-4", new DateOnly(2021, 2, 1), new DateOnly(2022, 11, 1)));

        var metalurgica = Leer(Plantilla(aportes, resumen: resumen)).Periodos[0];

        Assert.Null(metalurgica.Hasta);
        Assert.Contains("sigue trabajando", metalurgica.Observacion, StringComparison.Ordinal);
    }

    // Recontratación con el mismo CUIT y un hueco entre las dos relaciones: dos períodos exactos.
    [Fact]
    public void Leer_RecontratacionConHueco_DosPeriodosConSusFechas()
    {
        var relacion = Relaciones(
            "30-70000001-6    23/10/2019    BT    08/04/2019 23/10/2019    014    N    20-11111111-2",
            "30-70000001-6    20/08/2020    BT    05/03/2020 20/08/2020    014    N    20-11111111-2");
        var aportes = AportesDeLaMetalurgica((2019, 4), (2019, 10), (2020, 3), (2020, 8));

        var resultado = Leer(Plantilla(aportes, resumen: SinResumen, relacion: relacion));

        Assert.Collection(
            resultado.Periodos,
            primera => Assert.Equal((new DateOnly(2019, 4, 8), (DateOnly?)new DateOnly(2019, 10, 23)), (primera.Desde, primera.Hasta)),
            segunda => Assert.Equal((new DateOnly(2020, 3, 5), (DateOnly?)new DateOnly(2020, 8, 20)), (segunda.Desde, segunda.Hasta)));
        Assert.Empty(resultado.NoLeidas);
    }

    // Recontratación sin hueco: un solo período, pero con aviso de la baja y el alta del medio.
    [Fact]
    public void Leer_RecontratacionSinHueco_AvisaLaBajaYElAltaDelMedio()
    {
        var relacion = Relaciones(
            "30-70000001-6    10/06/2019    BT    08/04/2019 10/06/2019    014    N    20-11111111-2",
            "30-70000001-6    01/07/2019    MR    01/07/2019    014    N    20-11111111-2");
        var aportes = AportesDeLaMetalurgica((2019, 4), (2019, 10));

        var periodo = Assert.Single(Leer(Plantilla(aportes, resumen: SinResumen, relacion: relacion)).Periodos);

        Assert.Equal(new DateOnly(2019, 4, 8), periodo.Desde);
        Assert.Null(periodo.Hasta);
        Assert.Contains("una baja registrada el 10/06/2019 dentro de este período", periodo.Observacion, StringComparison.Ordinal);
        Assert.Contains("un alta registrada el 01/07/2019 dentro de este período", periodo.Observacion, StringComparison.Ordinal);
    }

    // Una relación que termina el mismo día en que empieza otra: la fecha usada como baja no tapa el alta del medio.
    [Fact]
    public void Leer_BajaYAltaElMismoDia_AvisaElAlta()
    {
        var relacion = Relaciones(
            "30-70000001-6    10/10/2019    BT    01/10/2019 10/10/2019    014    N    20-11111111-2",
            "30-70000001-6    10/10/2019    MR    10/10/2019    014    N    20-11111111-2");

        var periodo = Assert.Single(Leer(Plantilla(AportesDeLaMetalurgica((2019, 10), (2019, 10)), resumen: SinResumen, relacion: relacion)).Periodos);

        Assert.Equal((new DateOnly(2019, 10, 1), (DateOnly?)new DateOnly(2019, 10, 10)), (periodo.Desde, periodo.Hasta));
        Assert.Contains("un alta registrada el 10/10/2019", periodo.Observacion, StringComparison.Ordinal);
    }

    // Una relación vieja sin baja no hace "vigente" a una nueva que ya terminó (bloqueante de la revisión).
    [Fact]
    public void Leer_RelacionViejaSinBajaYNuevaTerminada_NoQuedaAbierta()
    {
        var relacion = Relaciones(
            "30-70000001-6    08/04/2019    MR    08/04/2019    014    N    20-11111111-2",
            "30-70000001-6    15/09/2020    BT    05/03/2020 15/09/2020    014    N    20-11111111-2");
        var aportes = AportesDeLaMetalurgica((2019, 4), (2019, 10), (2020, 3), (2020, 8));

        var resultado = Leer(Plantilla(aportes, resumen: SinResumen, relacion: relacion));

        var ultima = resultado.Periodos[^1];
        Assert.Equal(new DateOnly(2020, 8, 31), ultima.Hasta);
        Assert.Contains("baja registrada en 08/2020", ultima.Observacion, StringComparison.Ordinal);
        // La baja del 15/09/2020 cae en un mes sin aportes: se informa su renglón.
        Assert.Contains("15/09/2020", Assert.Single(resultado.NoLeidas).Motivo, StringComparison.Ordinal);
    }

    // Si el PDF lista el alta y la baja de una misma relación en dos filas, se juntan.
    [Fact]
    public void Leer_RelacionEnDosFilas_SeJuntanPorElAlta()
    {
        var relacion = Relaciones(
            "30-70000001-6    08/04/2019    MR    08/04/2019    014    N    20-11111111-2",
            "30-70000001-6    23/10/2019    BT    08/04/2019 23/10/2019    014    N    20-11111111-2");

        var periodo = Assert.Single(Leer(Plantilla(AportesDeLaMetalurgica((2019, 4), (2019, 10)), resumen: SinResumen, relacion: relacion)).Periodos);

        Assert.Equal((new DateOnly(2019, 4, 8), (DateOnly?)new DateOnly(2019, 10, 23)), (periodo.Desde, periodo.Hasta));
        Assert.Null(periodo.Observacion);
    }

    // Un tramo de un solo mes, con alta y baja en ese mes.
    [Fact]
    public void Leer_TramoDeUnMes_UsaAltaYBajaDelMismoMes()
    {
        var relacion = Relaciones("30-70000001-6    28/05/2019    BT    03/05/2019 28/05/2019    014    N    20-11111111-2");

        var periodo = Assert.Single(Leer(Plantilla(AportesDeLaMetalurgica((2019, 5), (2019, 5)), resumen: SinResumen, relacion: relacion)).Periodos);

        Assert.Equal((new DateOnly(2019, 5, 3), (DateOnly?)new DateOnly(2019, 5, 28)), (periodo.Desde, periodo.Hasta));
        Assert.Null(periodo.Observacion);
    }

    private const string SinResumen = "RESUMEN HISTORIA LABORAL\nNO REGISTRA";

    private static string Relaciones(params string[] filas) => "RELACIÓN LABORAL\nMETALURGICA LOS\n" + string.Join('\n', filas);

    // Aportes de la metalúrgica en tramos (desde, hasta), dados de a pares (año, mes).
    private static string AportesDeLaMetalurgica(params (int Anio, int Mes)[] limites)
    {
        var renglones = new List<string>();
        for (var i = 0; i < limites.Length; i += 2)
        {
            renglones.AddRange(Meses("METALURGICA LOS ALAMO", "30-70000001-6", new DateOnly(limites[i].Anio, limites[i].Mes, 1), new DateOnly(limites[i + 1].Anio, limites[i + 1].Mes, 1)));
        }

        return string.Join('\n', renglones);
    }

    // Un renglón con datos que no tiene el formato esperado se informa, no se descarta.
    [Fact]
    public void Leer_RenglonDeAportesConOtroFormato_SeInforma()
    {
        var aportes = AportesDeLaPlantilla() + "\nRENGLON RARO 30-70000002-4 SIN PERIODO 123";

        var noLeida = Assert.Single(Leer(Plantilla(aportes)).NoLeidas);

        Assert.Contains("RENGLON RARO", noLeida.Texto, StringComparison.Ordinal);
    }

    // Un mes imposible no se propone: se informa.
    [Fact]
    public void Leer_MesImposibleEnLosAportes_SeInforma()
    {
        var aportes = AportesDeLaPlantilla() + "\nSERVICIOS DEL PLATA S    30-70000002-4    C    13/2022    30    0    1,00    1,00    0,00    0,00";

        var noLeida = Assert.Single(Leer(Plantilla(aportes)).NoLeidas);

        Assert.Contains("Mes imposible", noLeida.Motivo, StringComparison.Ordinal);
    }
}
