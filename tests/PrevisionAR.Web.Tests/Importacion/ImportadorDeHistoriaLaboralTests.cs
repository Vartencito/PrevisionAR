using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Importacion;

namespace PrevisionAR.Web.Tests.Importacion;

/// <summary>
/// Importación de la historia laboral por texto (issue #55). Datos inventados: empresas y CUIT ficticios.
/// </summary>
public class ImportadorDeHistoriaLaboralTests
{
    // Criterio 1.
    [Fact]
    public void Leer_LineaConCuitYDosFechas_ProponeUnPeriodo()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("30-11111111-8  EMPRESA FICTICIA SA  01/03/1995  31/12/2004");

        var periodo = Assert.Single(resultado.Periodos);
        Assert.Equal("EMPRESA FICTICIA SA (CUIT 30-11111111-8)", periodo.Empleador);
        Assert.Equal(new DateOnly(1995, 3, 1), periodo.Desde);
        Assert.Equal(new DateOnly(2004, 12, 31), periodo.Hasta);
        Assert.Equal(TipoDeServicio.RelacionDeDependencia, periodo.Tipo);
        Assert.Null(periodo.Observacion);
    }

    // Criterio 2.
    [Fact]
    public void Leer_LineaConDosMeses_TomaDelPrimerDiaAlUltimo()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("COMERCIO INVENTADO SRL 03/2001 02/2004").Periodos);

        Assert.Equal(new DateOnly(2001, 3, 1), periodo.Desde);
        Assert.Equal(new DateOnly(2004, 2, 29), periodo.Hasta);
    }

    // Criterio 3.
    [Fact]
    public void Leer_MesesSueltosDelMismoEmpleador_LosAgrupaEnTramosConsecutivos()
    {
        const string texto = """
            Período  CUIT           Empleador          Remuneración
            01/2010  30-22222222-9  FABRICA DE PRUEBA  $ 10.000,00
            02/2010  30-22222222-9  FABRICA DE PRUEBA  $ 10.000,00
            03/2010  30-22222222-9  FABRICA DE PRUEBA  $ 10.500,00
            06/2010  30-22222222-9  FABRICA DE PRUEBA  $ 11.000,00
            """;

        var resultado = ImportadorDeHistoriaLaboral.Leer(texto);

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Equal((new DateOnly(2010, 1, 1), (DateOnly?)new DateOnly(2010, 3, 31)), (resultado.Periodos[0].Desde, resultado.Periodos[0].Hasta));
        Assert.Equal((new DateOnly(2010, 6, 1), (DateOnly?)new DateOnly(2010, 6, 30)), (resultado.Periodos[1].Desde, resultado.Periodos[1].Hasta));
        Assert.All(resultado.Periodos, p => Assert.Equal("FABRICA DE PRUEBA (CUIT 30-22222222-9)", p.Empleador));
        Assert.Contains("3 meses declarados", resultado.Periodos[0].Observacion, StringComparison.Ordinal);
        Assert.Contains("1 mes declarado", resultado.Periodos[1].Observacion, StringComparison.Ordinal);
        Assert.Equal(1, resultado.LineasSinFechas);
    }

    [Fact]
    public void Leer_MesesSueltosDeDosEmpleadores_NoLosMezcla()
    {
        const string texto = """
            01/2010 30-22222222-9 FABRICA DE PRUEBA
            01/2010 30-33333333-9 OTRA FIRMA FICTICIA
            02/2010 30-22222222-9 FABRICA DE PRUEBA
            """;

        var resultado = ImportadorDeHistoriaLaboral.Leer(texto);

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Contains(resultado.Periodos, p => p.Empleador.StartsWith("FABRICA", StringComparison.Ordinal) && p.Hasta == new DateOnly(2010, 2, 28));
        Assert.Contains(resultado.Periodos, p => p.Empleador.StartsWith("OTRA", StringComparison.Ordinal) && p.Hasta == new DateOnly(2010, 1, 31));
    }

    [Fact]
    public void Leer_MesRepetido_LoCuentaUnaVez()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("01/2010 FIRMA X\n01/2010 FIRMA X\n02/2010 FIRMA X");

        var periodo = Assert.Single(resultado.Periodos);
        Assert.Contains("2 meses declarados", periodo.Observacion, StringComparison.Ordinal);
    }

    // Criterio 4.
    [Fact]
    public void Leer_UnaSolaFecha_ProponeSinFinYPideRevisar()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("EMPLEO ACTUAL FICTICIO 15/08/2019").Periodos);

        Assert.Equal(new DateOnly(2019, 8, 15), periodo.Desde);
        Assert.Null(periodo.Hasta);
        Assert.Contains("Sin fecha de fin", periodo.Observacion, StringComparison.Ordinal);
    }

    // Criterio 5.
    [Theory]
    [InlineData("AUTONOMO CATEGORIA III 01/01/2005 31/12/2008", false)]
    [InlineData("Autónomo 01/01/2005 31/12/2008", false)]
    [InlineData("MONOTRIBUTO CATEGORIA B 01/01/2005 31/12/2008", true)]
    public void Leer_AutonomoOMonotributo_LoProponeComoAutonomo(string linea, bool esMonotributo)
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer(linea).Periodos);

        Assert.Equal(TipoDeServicio.Autonomo, periodo.Tipo);
        Assert.Contains(esMonotributo ? "pregunta 44" : "Se propone como autónomo", periodo.Observacion, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_CasasParticulares_PideRevisar()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("PERSONAL DE CASAS PARTICULARES 01/01/2015 31/12/2016").Periodos);

        Assert.Equal(TipoDeServicio.RelacionDeDependencia, periodo.Tipo);
        Assert.Contains("R006-8", periodo.Observacion, StringComparison.Ordinal);
    }

    // Criterio 6.
    [Theory]
    [InlineData("FIRMA X 31/02/2004 31/12/2004", "Fecha imposible: 31/02/2004.")]
    [InlineData("FIRMA X 01/01/2004 31/13/2004", "Fecha imposible: 31/13/2004.")]
    [InlineData("FIRMA X 13/2004", "Mes imposible: 13/2004.")]
    [InlineData("FIRMA X 01/01/2010 31/12/2005", "El inicio (01/01/2010) es posterior al fin (31/12/2005).")]
    [InlineData("FIRMA X 05/2010 01/2010", "El inicio (01/05/2010) es posterior al fin (31/01/2010).")]
    [InlineData("FIRMA X 01/01/1850 31/12/1860", "Fecha imposible: 01/01/1850.")]
    public void Leer_FechaImposibleODesordenada_NoLaProponeYDiceLaLinea(string linea, string motivo)
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer($"Encabezado\n{linea}");

        Assert.Empty(resultado.Periodos);
        var noLeida = Assert.Single(resultado.NoLeidas);
        Assert.Equal(2, noLeida.Linea);
        Assert.Equal(linea, noLeida.Texto);
        Assert.Equal(motivo, noLeida.Motivo);
    }

    [Fact]
    public void Leer_MasDeDosFechas_TomaLasDosPrimerasYAvisa()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("FIRMA X 01/01/2000 31/12/2000 15/01/2001").Periodos);

        Assert.Equal(new DateOnly(2000, 12, 31), periodo.Hasta);
        Assert.Contains("más de dos fechas", periodo.Observacion, StringComparison.Ordinal);
    }

    // Criterio 7.
    [Fact]
    public void Leer_LineasSinFechas_SeIgnoranYSeCuentan()
    {
        const string texto = """
            HISTORIA LABORAL (ficticia)
            CUIL 20-00000001-9

            Total de meses: 120
            FIRMA X 01/01/2000 31/12/2000
            """;

        var resultado = ImportadorDeHistoriaLaboral.Leer(texto);

        Assert.Single(resultado.Periodos);
        Assert.Equal(3, resultado.LineasSinFechas);
        Assert.Empty(resultado.NoLeidas);
    }

    [Fact]
    public void Leer_TextoVacio_NoProponeNada()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("   \n\n");

        Assert.Empty(resultado.Periodos);
        Assert.Empty(resultado.NoLeidas);
        Assert.Equal(0, resultado.LineasSinFechas);
    }

    // Criterio 8.
    [Fact]
    public void Leer_Html_LoPasaALineas()
    {
        const string html = """
            <html><head><style>td { color: red; }</style><script>var x = "01/01/1999 02/02/1999";</script></head>
            <body><table>
            <tr><th>Empleador</th><th>Desde</th><th>Hasta</th></tr>
            <tr><td>EMPRESA &amp; HIJOS FICTICIA</td><td>01/04/1998</td><td>30/06/2003</td></tr>
            <tr><td>OTRA FIRMA</td><td>01/07/2003</td><td>31/12/2010</td></tr>
            </table></body></html>
            """;

        var resultado = ImportadorDeHistoriaLaboral.Leer(html);

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Equal("EMPRESA & HIJOS FICTICIA", resultado.Periodos[0].Empleador);
        Assert.Equal(new DateOnly(1998, 4, 1), resultado.Periodos[0].Desde);
        Assert.Equal(new DateOnly(2010, 12, 31), resultado.Periodos[1].Hasta);
    }

    [Fact]
    public void Leer_ImportesYNumerosSueltos_NoQuedanEnElNombre()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("1 | 30-11111111-8 | EMPRESA FICTICIA SA | 01/03/1995 | 31/12/2004 | $ 1.234,56 | 120").Periodos);

        Assert.Equal("EMPRESA FICTICIA SA (CUIT 30-11111111-8)", periodo.Empleador);
    }

    [Fact]
    public void Leer_SinNombreNiCuit_UsaSinNombre()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("01/03/1995 31/12/2004").Periodos);

        Assert.Equal("(sin nombre)", periodo.Empleador);
    }

    [Fact]
    public void Leer_FechasConGuionesOPuntos_LasReconoce()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("FIRMA A 01-03-1995 31-12-2004\nFIRMA B 1.1.2005 31.12.2006");

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Equal(new DateOnly(2005, 1, 1), resultado.Periodos[1].Desde);
    }

    [Fact]
    public void Leer_VariosPeriodos_LosOrdenaPorInicio()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("SEGUNDA 01/01/2005 31/12/2006\nPRIMERA 01/01/1990 31/12/1999");

        Assert.Equal(["PRIMERA", "SEGUNDA"], resultado.Periodos.Select(p => p.Empleador));
    }

    [Fact]
    public void Leer_TextoDemasiadoLargo_LoRechaza()
    {
        var texto = new string('x', ImportadorDeHistoriaLaboral.TamanioMaximoEnCaracteres + 1);

        Assert.Throws<ArgumentException>(() => ImportadorDeHistoriaLaboral.Leer(texto));
    }

    [Fact]
    public void AFila_PeriodoPropuesto_LoPasaComoConAportes()
    {
        var propuesto = new PeriodoPropuesto("FIRMA X", new DateOnly(2000, 1, 1), null, TipoDeServicio.Autonomo, "obs");

        var fila = propuesto.AFila();

        Assert.Equal(("FIRMA X", new DateOnly(2000, 1, 1), (DateOnly?)null, TipoDeServicio.Autonomo, OrigenDelServicio.ConAportes),
            (fila.Empleador, fila.Desde, fila.Hasta, fila.Tipo, fila.Origen));
    }

    [Fact]
    public void Leer_ResultadoImportado_ElMotorLoComputa()
    {
        // La propuesta, una vez aceptada, es una historia válida para el motor.
        var resultado = ImportadorDeHistoriaLaboral.Leer("FIRMA X 01/01/2000 31/12/2009\n01/2010 FIRMA Y\n02/2010 FIRMA Y");
        var historia = new HistoriaLaboral(resultado.Periodos.Select(p => p.AFila().APeriodo()));

        var computo = PrevisionAR.Motor.Computo.ComputoDeServicios.Calcular(historia, new DateOnly(2026, 1, 1));

        Assert.Equal(122, computo.Total.TotalMeses);
    }

    [Theory]
    [InlineData("GOBIERNO DE LA CIUDAD AUTONOMA DE BUENOS AIRES 01/03/1995 31/12/2004")]
    [InlineData("UNIVERSIDAD AUTÓNOMA FICTICIA 01/03/1995 31/12/2004")]
    public void Leer_EmpleadorConAutonoma_EsRelacionDeDependencia(string linea)
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer(linea).Periodos);

        Assert.Equal(TipoDeServicio.RelacionDeDependencia, periodo.Tipo);
        Assert.Null(periodo.Observacion);
    }

    [Fact]
    public void Leer_LineaQueDiceAutonomo_LoPoneEnLaObservacion()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("AUTONOMOS CAT. III 01/01/2005 31/12/2006").Periodos);

        Assert.Equal(TipoDeServicio.Autonomo, periodo.Tipo);
        Assert.Contains("autónomo", periodo.Observacion, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Fecha de nacimiento: 01/01/1960")]
    [InlineData("FIRMA X Fecha de emisión 05/12/2026")]
    [InlineData("05/12/2026")]
    public void Leer_UnaSolaFechaDeEncabezado_NoLaProponeYLaInforma(string linea)
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer(linea);

        Assert.Empty(resultado.Periodos);
        var noLeida = Assert.Single(resultado.NoLeidas);
        Assert.Contains("Una sola fecha", noLeida.Motivo, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("FIRMA X 01/03/95 31/12/04")]
    [InlineData("FIRMA X 2010-01-15 2012-12-31")]
    [InlineData("FIRMA X ene-2010 dic-2012")]
    [InlineData("FIRMA X marzo de 2010")]
    public void Leer_FechaEnFormatoNoReconocido_LaInforma(string linea)
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer(linea);

        Assert.Empty(resultado.Periodos);
        Assert.Equal("Formato de fecha no reconocido: cargue este período a mano.", Assert.Single(resultado.NoLeidas).Motivo);
    }

    [Fact]
    public void Leer_PalabrasQueEmpiezanComoUnMes_NoSonFecha()
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer("MARCOS FICTICIO 2010\nTotal de meses: 120");

        Assert.Empty(resultado.NoLeidas);
        Assert.Equal(2, resultado.LineasSinFechas);
    }

    [Fact]
    public void Leer_HtmlSinCierreDeFila_NoMezclaFilas()
    {
        const string html = "<table><tr><td>&nbsp;</td><td>01/03/1995</td><td>31/12/2004</td><tr><td>OTRA</td><td>01/01/2005</td><td>31/12/2006</td></table>";

        var resultado = ImportadorDeHistoriaLaboral.Leer(html);

        Assert.Equal(2, resultado.Periodos.Count);
        Assert.Equal("(sin nombre)", resultado.Periodos[0].Empleador);
        Assert.Equal("OTRA", resultado.Periodos[1].Empleador);
    }

    [Fact]
    public void Leer_FechaYMesesEnLaMismaLinea_LoObserva()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("FIRMA X 01/2010 15/03/2009 31/12/2012").Periodos);

        Assert.Contains("meses (mm/aaaa) que no se usaron", periodo.Observacion, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_NumeroDeOnceDigitosSinVerificadorValido_NoEsCuit()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("FIRMA X 11-12345678-0 01/03/1995 31/12/2004").Periodos);

        Assert.DoesNotContain("CUIT", periodo.Empleador, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_NumeroEnMedioDelNombre_SeConserva()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("EMPRESA 2000 SA 01/03/1995 31/12/2004").Periodos);

        Assert.Equal("EMPRESA 2000 SA", periodo.Empleador);
    }

    [Theory]
    [InlineData("Período consultado: 01/01/1990 al 05/12/2026")]
    [InlineData("Fecha de emisión 05/12/2026 hora 10.30.2026")]
    public void Leer_RangoConRotuloDeEncabezado_NoLoPropone(string linea)
    {
        var resultado = ImportadorDeHistoriaLaboral.Leer(linea);

        Assert.Empty(resultado.Periodos);
        Assert.Single(resultado.NoLeidas);
    }

    [Fact]
    public void Leer_EmpleadorQueEmpiezaConConsulta_SeProponeSinFin()
    {
        var periodo = Assert.Single(ImportadorDeHistoriaLaboral.Leer("CONSULTA MEDICA SRL 15/08/2019").Periodos);

        Assert.Null(periodo.Hasta);
    }
}
