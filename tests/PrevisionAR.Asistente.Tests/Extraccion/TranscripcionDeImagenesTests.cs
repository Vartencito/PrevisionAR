using PrevisionAR.Asistente.Extraccion;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Extraccion;

public class TranscripcionDeImagenesTests
{
    private static readonly ImagenDelMensaje Imagen = new("image/png", [1, 2, 3]);

    [Fact]
    public void Pedido_UnaImagen_LaMandaConLasInstruccionesVersionadas()
    {
        var pedido = TranscripcionDeImagenes.Pedido(Imagen);

        Assert.Equal("transcripcion-1", pedido.VersionDeLasInstrucciones);
        Assert.Equal(TranscripcionDeImagenes.Instrucciones, pedido.Instrucciones);
        var mensaje = Assert.Single(pedido.Mensajes);
        Assert.Equal(RolDelMensaje.Abogado, mensaje.Rol);
        Assert.Same(Imagen, Assert.Single(mensaje.Imagenes));
    }

    /// <summary>Si cambia el texto de las instrucciones, hay que subir la versión (y volver a medir los lectores B y C).</summary>
    [Fact]
    public void Instrucciones_Version1_TextoFijo()
    {
        Assert.Equal(
            "Usted transcribe documentos escaneados para un programa de abogados de Argentina.\n" +
            "Copie todo el texto de la imagen, renglón por renglón, de arriba hacia abajo y de izquierda a derecha.\n" +
            "Reglas obligatorias:\n" +
            "- Copie cada número exactamente como se ve, con sus puntos y comas. No calcule, no redondee, no complete ni corrija nada.\n" +
            "- Un renglón de una tabla va en una sola línea, con las columnas separadas por un espacio.\n" +
            "- Si no puede leer una parte, escriba [ilegible] en su lugar. No adivine.\n" +
            "- Responda solo con el texto transcripto: sin comentarios, sin títulos propios y sin formato Markdown.",
            TranscripcionDeImagenes.Instrucciones);
    }

    [Fact]
    public void Renglones_RespuestaConCercoYVacios_DevuelveSoloElTextoSinCambiarlo()
    {
        var renglones = TranscripcionDeImagenes.Renglones("```text\r\n2016 01.01.2016  1 PESOS 100000,000000\r\n\r\n  Total 1.234,50  \n```");

        Assert.Equal(["2016 01.01.2016  1 PESOS 100000,000000", "Total 1.234,50"], renglones);
    }

    [Theory]
    [InlineData("")]
    [InlineData("```\n```")]
    public void Renglones_RespuestaVaciaOSoloCercos_SinRenglones(string respuesta)
    {
        Assert.Empty(TranscripcionDeImagenes.Renglones(respuesta));
    }
}
