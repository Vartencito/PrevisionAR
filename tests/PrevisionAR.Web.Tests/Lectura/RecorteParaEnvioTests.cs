using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>ADR 0019, decisión 5: qué parte de la foto puede salir de la PC. Palabras y números ficticios.</summary>
public class RecorteParaEnvioTests
{
    private static PalabraUbicada P(string texto, double x, double y) => new(texto, x, y, texto.Length * 10, 20);

    private static List<PalabraUbicada> Encabezado(double y = 20) =>
    [
        P("Apellido", 10, y), P("y", 100, y), P("nombre:", 120, y), P("PERSONA", 220, y), P("FICTICIA", 320, y),
        P("CUIL:", 10, y + 30), P("20-12345678-6", 70, y + 30),
    ];

    private static List<PalabraUbicada> Renglones(int desde, int cantidad, double inclinacion = 0) =>
        Enumerable.Range(0, cantidad)
            .SelectMany(i =>
            {
                var y = desde + (i * 40);
                return new[]
                {
                    P("2016", 10, y), P($"01.{(i % 12) + 1:00}.2016", 80, y + (80 * inclinacion)), P($"28.{(i % 12) + 1:00}.2016", 200, y + (200 * inclinacion)),
                    P("PESOS", 330, y + (330 * inclinacion)), P("100000,000000", 420, y + (420 * inclinacion)), P("1250000,5000", 600, y + (600 * inclinacion)),
                };
            })
            .ToList();

    private static RecorteCalculado Calcular(IEnumerable<PalabraUbicada> palabras, TipoDeDocumento tipo = TipoDeDocumento.Prpa, double angulo = 0) =>
        RecorteParaEnvio.Calcular(new PalabrasDeLaImagen([.. palabras], angulo, 1000, 1400), tipo);

    [Fact]
    public void Calcular_TablaDebajoDelEncabezado_RecortaSoloLaTabla()
    {
        var recorte = Calcular(Encabezado().Concat(Renglones(200, 8)));

        Assert.Null(recorte.MotivoParaNoMandar);
        Assert.Equal(new ZonaDeRecorte(0, 194, 1000, 312), recorte.Zona);
    }

    [Fact]
    public void Calcular_FechaSueltaEnElEncabezadoYEnElPie_NoEstiraLaZona()
    {
        var palabras = Encabezado()
            .Append(P("Emitido:", 10, 100)).Append(P("01.12.2025", 100, 100)).Append(P("02.12.2025", 220, 100))
            .Concat(Renglones(200, 8))
            .Append(P("Impreso:", 10, 600)).Append(P("03.12.2025", 100, 600)).Append(P("04.12.2025", 220, 600));

        var recorte = Calcular(palabras);

        Assert.Equal(194, recorte.Zona!.Arriba);
        Assert.True(recorte.Zona.Arriba + recorte.Zona.Alto < 600);
    }

    [Fact]
    public void Calcular_EncabezadoConPocasFechas_NoSeManda()
    {
        var palabras = Encabezado()
            .Concat(Enumerable.Range(0, 3).SelectMany(i => new[] { P("Fecha", 10, 100 + (i * 30)), P("01.01.2020", 100, 100 + (i * 30)), P("02.01.2020", 220, 100 + (i * 30)) }));

        Assert.Equal(RecorteParaEnvio.SinTabla, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_HojaGiradaConElAnguloInformado_EnderezaYRecorta()
    {
        // 2 grados: el final de cada renglón baja unos 21 px; sin enderezar, los renglones se mezclarían.
        var inclinacion = Math.Tan(2 * Math.PI / 180);

        var recorte = Calcular(Renglones(200, 8, inclinacion), angulo: 2);

        Assert.NotNull(recorte.Zona);
    }

    [Fact]
    public void Calcular_EncabezadoQueCaeDentroDeLaZona_NoSeManda()
    {
        // Hoja muy girada: el encabezado del costado derecho baja hasta pisar el borde de la tabla.
        var palabras = Renglones(200, 8).Append(P("FICTICIA", 900, 220));

        Assert.Equal(RecorteParaEnvio.TablaNoSeparable, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_CuilDePersonaDentroDeLaTabla_NoSeManda()
    {
        var palabras = Renglones(200, 8);
        palabras.Add(P("20-12345678-6", 800, 240));

        Assert.Equal(RecorteParaEnvio.ConDatosPersonales, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_CuilPartidoEnDosPalabras_NoSeManda()
    {
        var palabras = Renglones(200, 8);
        palabras.Add(P("20-1234", 780, 241));
        palabras.Add(P("5678-6", 860, 239));

        Assert.Equal(RecorteParaEnvio.ConDatosPersonales, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_DniDentroDeLaTabla_NoSeManda()
    {
        var palabras = Renglones(200, 8);
        palabras.Add(P("DNI", 780, 280));
        palabras.Add(P("12.345.678", 830, 280));

        Assert.Equal(RecorteParaEnvio.ConDatosPersonales, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_CuitDeEmpresaEnLaHistoriaLaboral_SeManda()
    {
        var palabras = Enumerable.Range(0, 7)
            .SelectMany(i => new[] { P("EMPRESA", 10, 300 + (i * 40)), P("30-71234567-1", 120, 300 + (i * 40)), P($"01/0{i + 1}/2010", 300, 300 + (i * 40)) });

        Assert.NotNull(Calcular(palabras, TipoDeDocumento.HistoriaLaboral).Zona);
    }

    [Fact]
    public void Calcular_FechasDeOtroDocumento_NoReconoceLaTabla()
    {
        Assert.Equal(RecorteParaEnvio.SinTabla, Calcular(Renglones(200, 8), TipoDeDocumento.HistoriaLaboral).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_HuecoGrandeEntreDosGrupos_TomaSoloElMasLargo()
    {
        // 4 renglones arriba, un hueco de 200 px y 8 abajo: no son la misma tabla.
        var recorte = Calcular(Renglones(100, 4).Concat(Renglones(460, 8)));

        Assert.Equal(454, recorte.Zona!.Arriba);
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    public void Calcular_CantidadDeRenglones_DesdeSeisEsTabla(int renglones, bool esTabla)
    {
        Assert.Equal(esTabla, Calcular(Renglones(200, renglones)).Zona is not null);
    }

    [Fact]
    public void Calcular_SinPalabras_NoSeManda()
    {
        Assert.Equal(RecorteParaEnvio.SinTabla, Calcular([]).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_RenglonSinFechaEnElMedio_CortaElBloque()
    {
        // Un subtotal en el medio corta la tabla en dos de 4: ninguna llega a 6 y la página se lee en la PC (falla segura).
        var palabras = Renglones(200, 4).Append(P("Subtotal", 10, 360)).Concat(Renglones(400, 4));

        Assert.Equal(RecorteParaEnvio.SinTabla, Calcular(palabras).MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_HojaGiradaConEncabezado_ElEncabezadoQuedaAfuera()
    {
        var inclinacion = Math.Tan(1 * Math.PI / 180);
        var encabezado = Encabezado().Select(p => p with { Arriba = p.Arriba + (p.Izquierda * inclinacion) });

        var recorte = Calcular(encabezado.Concat(Renglones(200, 8, inclinacion)), angulo: 1);

        Assert.True(recorte.Zona!.Arriba > 50 + 20);
    }
}
