using System.Text;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.ValoresOficiales;

/// <summary>
/// Tests de la ficha R010 con los datos reales del programa (casos 1 a 4 y criterio 7) y lectura del archivo (ADR 0023).
/// Ningún test usa la fecha de hoy: que falte el mes en curso se ve en la pantalla, no acá.
/// </summary>
public class CargaDeValoresOficialesTests
{
    private const string Titulos = "mes;movilidad;haber_minimo;haber_maximo;pbu;base_imponible_minima;base_imponible_maxima;norma;fuente";

    private const string FuenteFicticia = "https://www.boletinoficial.gob.ar/detalleAviso/primera/1/1";

    private static ValoresOficialesCargados Cargar(params string[] lineas) =>
        CargaDeValoresOficiales.Leer(Encoding.UTF8.GetBytes(string.Join('\n', lineas)));

    private static readonly Lazy<ValoresOficialesCargados> DelPrograma = new(CargaDeValoresOficiales.DelPrograma);

    [Fact]
    public void DelPrograma_ArchivoReal_CargaSinProblemas()
    {
        var cargados = DelPrograma.Value;

        Assert.Empty(cargados.Problemas);
        Assert.NotNull(cargados.Tabla);
        Assert.Equal("07/2024", cargados.Tabla.PrimerMes.MesYAnio);
    }

    [Fact]
    public void DelPrograma_Noviembre2026_ValoresDeLaRes304()
    {
        // Caso 1 (Criterio 1)
        var valores = DelPrograma.Value.Tabla!.Buscar(2026, 11).Valores!;

        Assert.Equal(444158.46m, valores.HaberMinimo);
        Assert.Equal(2988765.82m, valores.HaberMaximo);
        Assert.Equal(203182.22m, valores.Pbu);
        Assert.Equal(4861685.38m, valores.BaseImponibleMaxima);
        Assert.Equal("Res. ANSES 304/2026", valores.Norma);
    }

    [Fact]
    public void DelPrograma_Enero2026_BaseMaximaDeLaRes381()
    {
        // Caso 2 (Criterio 1). Es el valor publicado; en un caso real ANSES topeó con unos centavos menos (pregunta R009-6).
        var valores = DelPrograma.Value.Tabla!.Buscar(2026, 1).Valores!;

        Assert.Equal(3823372.95m, valores.BaseImponibleMaxima);
        Assert.Equal("Res. ANSES 381/2025", valores.Norma);
    }

    [Fact]
    public void DelPrograma_Julio2024_PrimerMesDeLaRes320()
    {
        // Caso 3 (Criterio 1)
        var valores = DelPrograma.Value.Tabla!.Buscar(2024, 7).Valores!;

        Assert.Equal(215580.82m, valores.HaberMinimo);
        Assert.Equal(98618.39m, valores.Pbu);
        Assert.Equal("Res. ANSES 320/2024", valores.Norma);
    }

    [Fact]
    public void DelPrograma_Fecha15DeDiciembre2026_ValoresDeLaRes327()
    {
        // Caso 4 (Criterio 2)
        var valores = DelPrograma.Value.Tabla!.Buscar(new DateOnly(2026, 12, 15)).Valores!;

        Assert.Equal(453796.70m, valores.HaberMinimo);
        Assert.Equal(4967183.95m, valores.BaseImponibleMaxima);
        Assert.Equal("Res. ANSES 327/2026", valores.Norma);
    }

    [Fact]
    public void DelPrograma_CadaMes_CoincideConElAnteriorPorLaMovilidad()
    {
        // Criterio 7: control de tipeo. Si falla, se revisa la fila contra la resolución; nunca se cambia el dato para que pase.
        var filas = DelPrograma.Value.Tabla!.Filas;
        var errores = new List<string>();
        for (var i = 1; i < filas.Count; i++)
        {
            var anterior = filas[i - 1];
            var actual = filas[i];
            var factor = 1 + (actual.MovilidadPorcentaje / 100);
            void Controlar(string columna, decimal antes, decimal ahora)
            {
                var esperado = Math.Round(antes * factor, 2, MidpointRounding.AwayFromZero);
                if (Math.Abs(esperado - ahora) > 1m)
                {
                    errores.Add($"{actual.MesYAnio} {columna}: esperado ~{esperado}, cargado {ahora}");
                }
            }

            Controlar("haber mínimo", anterior.HaberMinimo, actual.HaberMinimo);
            Controlar("haber máximo", anterior.HaberMaximo, actual.HaberMaximo);
            Controlar("PBU", anterior.Pbu, actual.Pbu);
            Controlar("base mínima", anterior.BaseImponibleMinima, actual.BaseImponibleMinima);
            Controlar("base máxima", anterior.BaseImponibleMaxima, actual.BaseImponibleMaxima);
        }

        Assert.True(errores.Count == 0, string.Join('\n', errores));
    }

    [Fact]
    public void DelPrograma_CadaFuente_EsOficialYCadaNormaEsDeAnses()
    {
        Assert.All(DelPrograma.Value.Tabla!.Filas, fila =>
        {
            Assert.StartsWith("Res. ANSES ", fila.Norma, StringComparison.Ordinal);
            Assert.StartsWith("https://", fila.Fuente, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Leer_ColumnasDesordenadas_LasBuscaPorTitulo()
    {
        var cargados = Cargar(
            "fuente;norma;mes;movilidad;haber_minimo;haber_maximo;pbu;base_imponible_minima;base_imponible_maxima",
            $"{FuenteFicticia};Res. ficticia 1/2030;2030-01;1.5;100.10;700;50;30;1100");

        var valores = Assert.Single(cargados.Tabla!.Filas);
        Assert.Equal(100.10m, valores.HaberMinimo);
        Assert.Equal("Res. ficticia 1/2030", valores.Norma);
    }

    [Fact]
    public void Leer_ComaDecimal_SeRechazaConLaLinea()
    {
        var cargados = Cargar(Titulos, $"2030-01;1.5;100,10;700;50;30;1100;Res. ficticia;{FuenteFicticia}");

        Assert.Null(cargados.Tabla);
        var problema = Assert.Single(cargados.Problemas);
        Assert.StartsWith("Línea 2: \"haber_minimo\"", problema, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_SeparadorDeMiles_SeRechaza()
    {
        var cargados = Cargar(Titulos, $"2030-01;1.5;1,000.10;7000;50;30;11000;Res. ficticia;{FuenteFicticia}");

        Assert.Null(cargados.Tabla);
        Assert.NotEmpty(cargados.Problemas);
    }

    [Theory]
    [InlineData("http://www.boletinoficial.gob.ar/x")]
    [InlineData("https://www.diario-ficticio.com.ar/jubilaciones")]
    [InlineData("https://boletinoficial.gob.ar.ficticio.com/x")]
    [InlineData("https://boletinoficial.gob.ar@ficticio.com/x")]
    [InlineData("")]
    public void Leer_FuenteNoOficial_SeRechaza(string fuente)
    {
        var cargados = Cargar(Titulos, $"2030-01;1.5;100;700;50;30;1100;Res. ficticia;{fuente}");

        Assert.Null(cargados.Tabla);
        Assert.Contains(cargados.Problemas, p => p.Contains("la fuente tiene que ser", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_ImporteNegativo_LoRechazaElMotor()
    {
        var cargados = Cargar(Titulos, $"2030-01;1.5;-100;700;50;30;1100;Res. ficticia;{FuenteFicticia}");

        Assert.Equal("El mes 01/2030 tiene un importe cero o negativo.", Assert.Single(cargados.Problemas));
    }

    [Fact]
    public void Leer_MesConOtroFormato_SeRechaza()
    {
        var cargados = Cargar(Titulos, $"01/2030;1.5;100;700;50;30;1100;Res. ficticia;{FuenteFicticia}");

        Assert.Equal("Línea 2: el mes tiene que ser aaaa-mm: \"01/2030\".", Assert.Single(cargados.Problemas));
    }

    [Fact]
    public void Leer_VariasLineasMalas_InformaTodas()
    {
        var cargados = Cargar(
            Titulos,
            $"2030-01;1.5;x;700;50;30;1100;Res. ficticia;{FuenteFicticia}",
            $"2030-02;1.5;100;y;50;30;1100;Res. ficticia;{FuenteFicticia}");

        Assert.Equal(2, cargados.Problemas.Count);
        Assert.Contains(cargados.Problemas, p => p.StartsWith("Línea 2:", StringComparison.Ordinal));
        Assert.Contains(cargados.Problemas, p => p.StartsWith("Línea 3:", StringComparison.Ordinal));
    }

    [Fact]
    public void Leer_FaltaUnaColumna_LoDice()
    {
        var cargados = Cargar("mes;movilidad;haber_minimo", "2030-01;1.5;100");

        Assert.Contains("Falta la columna \"pbu\".", cargados.Problemas);
    }

    [Fact]
    public void Leer_TablaConHueco_DevuelveElProblemaDelMotor()
    {
        var cargados = Cargar(
            Titulos,
            $"2030-01;1.5;100;700;50;30;1100;Res. ficticia;{FuenteFicticia}",
            $"2030-03;1.5;100;700;50;30;1100;Res. ficticia;{FuenteFicticia}");

        Assert.Equal("Falta el mes 02/2030: la tabla no puede tener huecos.", Assert.Single(cargados.Problemas));
    }

    [Fact]
    public void Leer_ArchivoVacio_DevuelveElProblema()
    {
        var cargados = CargaDeValoresOficiales.Leer([]);

        Assert.Null(cargados.Tabla);
        Assert.Single(cargados.Problemas);
    }
}
