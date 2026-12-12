using PrevisionAR.Motor.Haber;
using System.Text;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>Lectura de los archivos de la serie de índices (ficha R011, ADR 0024), con datos ficticios de 2030.</summary>
public class CargaDeIndicesTests
{
    private const string Disposiciones =
        "norma;anexo;boletin_oficial;ceses_desde;solicitudes_desde;ultimo_mes;fuente\n" +
        "Disp. ficticia 1/2030;IF-ficticio-1;2030-06-10;2030-06-30;2030-07-01;2030-03;https://www.argentina.gob.ar/normativa/ficticia";

    private static IndicesCargados Cargar(string indices, string disposiciones = Disposiciones) =>
        CargaDeIndices.Leer(Encoding.UTF8.GetBytes(indices), Encoding.UTF8.GetBytes(disposiciones));

    [Fact]
    public void Leer_ArchivosBienArmados_ArmaLaSerie()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100.5\n2030-03;191456.015558325");

        Assert.Empty(cargados.Problemas);
        Assert.NotNull(cargados.Serie);
        Assert.Equal(191456.015558325m, cargados.Serie.UltimoMes.Indice);
        Assert.Equal("hasta 03/2030 (Disp. ficticia 1/2030)", cargados.Serie.Version);
        Assert.Equal(new DateOnly(2030, 7, 1), cargados.Serie.UltimaDisposicion.SolicitudesDesde);
    }

    [Fact]
    public void Leer_IndiceConComaDecimal_DiceLaLinea()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100,5\n2030-03;101");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.StartsWith("Archivo de índices, línea 3:", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_MesMalEscrito_DiceLaLinea()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n02/2030;100\n2030-03;101");

        Assert.Contains(cargados.Problemas, p => p.Contains("aaaa-mm", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_FaltaUnaColumna_LoDice()
    {
        var cargados = Cargar("mes;valor\n2030-01;100");

        Assert.Contains("Archivo de índices: falta la columna \"indice\".", cargados.Problemas);
    }

    [Fact]
    public void Leer_FuenteNoOficial_LaRechaza()
    {
        var disposiciones = Disposiciones.Replace("https://www.argentina.gob.ar/normativa/ficticia", "https://jorgevega.com.ar/x", StringComparison.Ordinal);

        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100\n2030-03;101", disposiciones);

        Assert.Contains(cargados.Problemas, p => p.Contains("la fuente tiene que ser", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_FechaMalEscrita_LaRechaza()
    {
        var disposiciones = Disposiciones.Replace("2030-06-30", "30/06/2030", StringComparison.Ordinal);

        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100\n2030-03;101", disposiciones);

        Assert.Contains(cargados.Problemas, p => p.Contains("\"ceses_desde\" tiene que ser una fecha", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_SerieConHueco_DevuelveElProblemaDelMotor()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-03;101");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.Contains("Falta el mes 02/2030", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_UltimaDisposicionNoCoincideConElUltimoMes_LoDice()
    {
        var cargados = Cargar("mes;indice\n2030-01;100\n2030-02;100");

        Assert.Null(cargados.Serie);
        Assert.Contains(cargados.Problemas, p => p.Contains("tienen que coincidir", StringComparison.Ordinal));
    }
}

/// <summary>
/// La serie real del programa (Disp. SSSS 15/2026, ADR 0024): controles de forma y meses del caso dorado CD-001
/// (anonimizado, `CasoDoradoCd001Tests` del motor). Los importes se copian de ese test.
/// </summary>
public class SerieRealDeIndicesTests
{
    private static readonly Lazy<IndicesCargados> DelPrograma = new(CargaDeIndices.DelPrograma);

    private static PrevisionAR.Motor.ValoresOficiales.SerieDeIndices Serie => DelPrograma.Value.Serie!;

    [Fact]
    public void DelPrograma_ArchivosReales_CarganSinProblemas()
    {
        Assert.Empty(DelPrograma.Value.Problemas);
        Assert.Equal("01/1970", Serie.PrimerMes.MesYAnio);
        Assert.Equal("hasta 02/2027 (Disp. SSSS 15/2026)", Serie.Version);
        Assert.Equal(686, Serie.Indices.Count);
    }

    [Fact]
    public void DelPrograma_Diciembre2001_EsLaBase100()
    {
        Assert.Equal(100m, Serie.Buscar(2001, 12).Indice);
    }

    [Fact]
    public void DelPrograma_DesdeMarzo2018_EsTrimestralYNoBaja()
    {
        // Desde 03/2018 un valor por trimestre (mar, jun, sep, dic) que se repite tres meses y nunca baja.
        var desde = Serie.Indices.ToList().FindIndex(i => i.Anio == 2018 && i.Mes == 3);
        var meses = Serie.Indices.Skip(desde).ToList();
        for (var i = 0; i < meses.Count; i++)
        {
            if (i % 3 != 0)
            {
                Assert.Equal(meses[i - 1].Indice, meses[i].Indice);
            }
            else if (i > 0)
            {
                Assert.True(meses[i].Indice >= meses[i - 1].Indice, $"{meses[i].MesYAnio} baja respecto del mes anterior.");
            }
        }
    }

    [Theory]
    [InlineData(2015, 12, "1717.80670789686")]
    [InlineData(2016, 3, "1981.49003755903")]
    [InlineData(2018, 3, "3101.17731299125")]
    [InlineData(2019, 9, "4797.33581624207")]
    [InlineData(2024, 6, "87081.5366537338")]
    [InlineData(2025, 9, "181130.087713268")]
    [InlineData(2025, 12, "191456.015558325")]
    public void DelPrograma_ValoresDeControl_IgualesAlAnexoImpreso(int anio, int mes, string indice)
    {
        // Anexo de la Disp. SSSS 15/2026 (IF-2026-104938317-APN-DNPSS#MCH), 09/12/2026: 2016 a 2019 mirados en la imagen
        // (página 16); el resto, en la capa de texto, que coincidió con el archivo en las 686 filas.
        Assert.Equal(decimal.Parse(indice, System.Globalization.CultureInfo.InvariantCulture), Serie.Buscar(anio, mes).Indice);
    }

    [Fact]
    public void DelPrograma_FechasDeBorde_DisposicionQueCorresponde()
    {
        // 29/02/2024 (bisiesto): primera disposición cargada. Después de la 15/2026, la siguiente todavía no está.
        Assert.Null(Serie.DisposicionParaCese(new DateOnly(2024, 2, 28)));
        Assert.Equal("Res. Secretaría de Trabajo 117/2024", Serie.DisposicionParaCese(new DateOnly(2024, 2, 29))!.Norma);
        Assert.Equal("Disp. SSSS 15/2026", Serie.DisposicionParaCese(new DateOnly(2027, 2, 27))!.Norma);
        Assert.Null(Serie.DisposicionParaCese(new DateOnly(2027, 2, 28)));
        Assert.Null(Serie.DisposicionParaSolicitud(new DateOnly(2027, 3, 1)));
    }

    [Fact]
    public void CoeficienteDe_Los120MesesDeCd001_117IgualesAlPrpaYLos3De2019Distintos()
    {
        // Caso 13 de la ficha R011: índice de 12/2025 y truncado a 4 decimales (preguntas R009-9 y R009-10).
        var distintos = new List<string>();
        foreach (var (anio, mes, original, prpa) in PrevisionAR.Tests.Compartido.PrpaCd001.Meses)
        {
            var coeficiente = Serie.CoeficienteDe(2025, 12, anio, mes).Coeficiente!.Value;
            if (Math.Truncate(original * coeficiente * 10_000m) / 10_000m != prpa)
            {
                distintos.Add($"{mes:00}/{anio}");
            }
        }

        Assert.Equal(120, PrevisionAR.Tests.Compartido.PrpaCd001.Meses.Length);
        Assert.Equal(["09/2019", "10/2019", "11/2019"], distintos);
    }

    [Fact]
    public void Actualizar_Los120MesesDeCd001ConLaRegla_117IgualesAlPrpa()
    {
        // Caso 13 de la ficha R011, con la regla completa: índice de 12/2025, truncar a 4 decimales y el PRPA para comparar.
        var renglones = PrevisionAR.Tests.Compartido.PrpaCd001.Meses
            .Select(m => new RemuneracionAActualizar(m.Anio, m.Mes, m.Original, ActualizadoDelPrpa: m.Actualizado))
            .ToList();

        var r = ActualizacionDeRemuneraciones.Calcular(
            new(2025, 12, CorteDeDecimales.TruncarA4, renglones), Serie);

        Assert.Null(r.Motivo);
        Assert.Equal(["09/2019", "10/2019", "11/2019"], r.Meses.Where(m => m.DiferenciaConPrpa != 0m).Select(m => m.MesYAnio));
        Assert.All(r.Meses, m => Assert.Equal("serie oficial (Disp. SSSS 15/2026)", m.Fuente));
    }

    [Fact]
    public void DelPrograma_SolicitudDeCd001_LaAlcanzaLaDisposicion29De2025()
    {
        Assert.Equal("Disp. SSSS 29/2025", Serie.DisposicionParaSolicitud(new DateOnly(2026, 1, 5))!.Norma);
        Assert.Equal("Disp. SSSS 19/2025", Serie.DisposicionParaCese(new DateOnly(2025, 11, 29))!.Norma);
        Assert.Equal("Disp. SSSS 29/2025", Serie.DisposicionParaCese(new DateOnly(2025, 11, 30))!.Norma);
    }

    [Theory]
    [InlineData(2015, 12, "[dato privado]", "[dato privado]")]
    [InlineData(2016, 1, "[dato privado]", "[dato privado]")]
    [InlineData(2022, 3, "[dato privado]", "[dato privado]")]
    [InlineData(2023, 12, "[dato privado]", "[dato privado]")]
    [InlineData(2024, 6, "[dato privado]", "[dato privado]")]
    [InlineData(2025, 9, "[dato privado]", "[dato privado]")]
    public void CoeficienteDe_MesesDeCd001_TruncandoA4IgualaAlPrpa(int anio, int mes, string original, string prpa)
    {
        // Índice de 12/2025 (el que usó ANSES en CD-001, pregunta R009-9); truncado a 4 decimales (pregunta R009-10).
        var coeficiente = Serie.CoeficienteDe(2025, 12, anio, mes).Coeficiente!.Value;
        var actualizada = decimal.Parse(original, System.Globalization.CultureInfo.InvariantCulture) * coeficiente;

        Assert.Equal(decimal.Parse(prpa, System.Globalization.CultureInfo.InvariantCulture), Math.Truncate(actualizada * 10_000m) / 10_000m);
    }

    [Fact]
    public void CoeficienteDe_Septiembre2019DeCd001_DifiereDelPrpa()
    {
        // En 09 a 11/2019 el PRPA de CD-001 no coincide con el índice publicado (4.797,33581624207, igual en el anexo
        // impreso de la 15/2026): da como si ANSES hubiera usado 4.797,3356162… Ver indices-de-actualizacion.md.
        var coeficiente = Serie.CoeficienteDe(2025, 12, 2019, 9).Coeficiente!.Value;

        Assert.Equal(4219324.5635m, Math.Truncate([dato privado]m * coeficiente * 10_000m) / 10_000m);
        Assert.NotEqual([dato privado]m, Math.Truncate([dato privado]m * coeficiente * 10_000m) / 10_000m);
    }
}
