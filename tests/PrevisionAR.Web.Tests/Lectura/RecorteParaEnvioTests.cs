using PrevisionAR.Web.Importacion;
using PrevisionAR.Web.Lectura;

namespace PrevisionAR.Web.Tests.Lectura;

/// <summary>ADR 0019, decisión 5: qué parte de la foto puede salir de la PC. Palabras y números ficticios.</summary>
public class RecorteParaEnvioTests
{
    private static PalabraUbicada P(string texto, double x, double y) => new(texto, x, y, texto.Length * 10, 20);

    private static List<PalabraUbicada> Encabezado() =>
    [
        P("Apellido", 10, 20), P("y", 100, 20), P("nombre:", 120, 20), P("PERSONA", 220, 20), P("FICTICIA", 320, 20),
        P("CUIL:", 10, 50), P("20-12345678-6", 70, 50),
    ];

    private static List<PalabraUbicada> Renglones(int desde, int cantidad) =>
        Enumerable.Range(0, cantidad)
            .SelectMany(i => new[]
            {
                P("2016", 10, desde + (i * 40)), P($"01.{i + 1:00}.2016", 80, desde + (i * 40)),
                P("PESOS", 300, desde + (i * 40)), P("100000,000000", 400, desde + (i * 40)), P("1250000,5000", 600, desde + (i * 40)),
            })
            .ToList();

    [Fact]
    public void Calcular_TablaDebajoDelEncabezado_RecortaSoloLaTabla()
    {
        var palabras = Encabezado().Concat(Renglones(200, 5)).ToList();

        var recorte = RecorteParaEnvio.Calcular(new PalabrasDeLaImagen(palabras, 0, 1000, 1400), TipoDeDocumento.Prpa);

        Assert.Null(recorte.MotivoParaNoMandar);
        Assert.Equal(new ZonaDeRecorte(0, 184, 1000, 212), recorte.Zona);
        Assert.True(recorte.Zona!.Arriba > 70, "El encabezado (hasta y = 70) queda afuera.");
    }

    [Fact]
    public void Calcular_PocosRenglonesConFecha_NoSeManda()
    {
        var palabras = Encabezado().Concat(Renglones(200, 2)).ToList();

        var recorte = RecorteParaEnvio.Calcular(new PalabrasDeLaImagen(palabras, 0, 1000, 1400), TipoDeDocumento.Prpa);

        Assert.Null(recorte.Zona);
        Assert.Equal(RecorteParaEnvio.SinTabla, recorte.MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_CuilDePersonaDentroDeLaTabla_NoSeManda()
    {
        var palabras = Renglones(200, 5);
        palabras.Add(P("20-12345678-6", 800, 240));

        var recorte = RecorteParaEnvio.Calcular(new PalabrasDeLaImagen(palabras, 0, 1000, 1400), TipoDeDocumento.Prpa);

        Assert.Equal(RecorteParaEnvio.ConDatosPersonales, recorte.MotivoParaNoMandar);
    }

    [Fact]
    public void Calcular_CuitDeEmpresaEnLaHistoriaLaboral_SeManda()
    {
        var palabras = Enumerable.Range(0, 4)
            .SelectMany(i => new[] { P("EMPRESA", 10, 300 + (i * 40)), P("30-71234567-1", 120, 300 + (i * 40)), P($"01/0{i + 1}/2010", 300, 300 + (i * 40)) })
            .ToList();

        var recorte = RecorteParaEnvio.Calcular(new PalabrasDeLaImagen(palabras, 0, 1000, 1400), TipoDeDocumento.HistoriaLaboral);

        Assert.NotNull(recorte.Zona);
    }

    [Fact]
    public void Calcular_FechasDeOtroDocumento_NoReconoceLaTabla()
    {
        var recorte = RecorteParaEnvio.Calcular(new PalabrasDeLaImagen(Renglones(200, 5), 0, 1000, 1400), TipoDeDocumento.HistoriaLaboral);

        Assert.Equal(RecorteParaEnvio.SinTabla, recorte.MotivoParaNoMandar);
    }
}
