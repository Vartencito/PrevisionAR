using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>ADR 0016, decisión 1: el correo lleva lo que escribió el abogado y la lista cerrada de datos, nada más.</summary>
public class CorreoDeReporteTests
{
    private static readonly DatosDelReporte Datos = new("0.4.1", new DateTime(2026, 12, 5, 14, 30, 59), "/mis-casos");

    [Fact]
    public void Armar_TextoCorto_ElCuerpoEsExactamenteLaPlantilla()
    {
        var correo = CorreoDeReporte.Armar(TipoDeReporte.Problema, "  No me avisa la superposición.\r\nGracias.  ", Datos);

        Assert.Equal("[Previsión AR] Problema – v0.4.1", correo.Asunto);
        Assert.Equal(
            "Tipo: Problema\nFecha y hora: 05/12/2026 14:30\nVersión del programa: 0.4.1\nPantalla: /mis-casos\n\n"
            + "No me avisa la superposición.\nGracias.\n\n--\n" + CorreoDeReporte.Pie,
            correo.Cuerpo);
        Assert.True(correo.EntraEnElEnlace);
    }

    [Fact]
    public void Armar_CaracteresEspeciales_ElEnlaceSeDecodificaAlTextoOriginal()
    {
        const string texto = "Acentos áéíóú ñ & ? # % + y\nsalto de línea";

        var correo = CorreoDeReporte.Armar(TipoDeReporte.Sugerencia, texto, Datos);

        Assert.StartsWith($"mailto:{DestinoDeReportes.Direccion}?subject=", correo.Enlaces.Mailto, StringComparison.Ordinal);
        var cuerpo = correo.Enlaces.Mailto[(correo.Enlaces.Mailto.IndexOf("&body=", StringComparison.Ordinal) + 6)..];
        Assert.DoesNotContain("+", cuerpo, StringComparison.Ordinal);
        Assert.Contains("%20", cuerpo, StringComparison.Ordinal);
        Assert.Contains("%0D%0A", cuerpo, StringComparison.Ordinal);
        Assert.Equal(correo.Cuerpo.ReplaceLineEndings("\r\n"), Uri.UnescapeDataString(cuerpo));
    }

    [Fact]
    public void Armar_TextoLargoConAcentos_LosEnlacesLlevanElCuerpoCortoYElCuerpoQuedaCompleto()
    {
        var texto = string.Concat(Enumerable.Repeat("Período de autónomo sin aportes. ", 100))[..CorreoDeReporte.LargoMaximoDelTexto];

        var correo = CorreoDeReporte.Armar(TipoDeReporte.Problema, texto, Datos);

        Assert.False(correo.EntraEnElEnlace);
        Assert.Contains(texto.Trim(), correo.Cuerpo, StringComparison.Ordinal);
        Assert.All([correo.Enlaces.Mailto, correo.Enlaces.Gmail, correo.Enlaces.Outlook], enlace =>
        {
            Assert.True(enlace.Length <= CorreoDeReporte.LargoMaximoDelEnlace);
            Assert.Contains(Uri.EscapeDataString(CorreoDeReporte.CuerpoCorto), enlace, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Armar_TextoDelLargoMaximo_LoIncluyeCompleto()
    {
        var texto = new string('a', CorreoDeReporte.LargoMaximoDelTexto);

        var correo = CorreoDeReporte.Armar(TipoDeReporte.Queja, texto, Datos);

        Assert.Contains(texto, correo.Cuerpo, StringComparison.Ordinal);
        Assert.False(correo.EntraEnElEnlace);
    }

    // "Tapar y continuar" puede dejar el texto un poco más largo que el máximo de la pantalla: no tiene que fallar.
    [Fact]
    public void Armar_TextoTapadoQueSuperaElMaximo_NoFalla()
    {
        var texto = new string('a', 2990) + " DNI 1234567";
        var tapado = DetectorDeDatosPersonales.Tapar(texto, DetectorDeDatosPersonales.Buscar(texto));

        var correo = CorreoDeReporte.Armar(TipoDeReporte.Problema, tapado, Datos);

        Assert.True(tapado.Length > CorreoDeReporte.LargoMaximoDelTexto);
        Assert.Contains(DetectorDeDatosPersonales.Reemplazo, correo.Cuerpo, StringComparison.Ordinal);
    }

    [Fact]
    public void Armar_EnlacesWeb_LlevanDestinatarioAsuntoYCuerpo()
    {
        var correo = CorreoDeReporte.Armar(TipoDeReporte.Queja, "Hola", Datos);
        var para = Uri.EscapeDataString(DestinoDeReportes.Direccion);

        Assert.StartsWith($"https://mail.google.com/mail/?view=cm&fs=1&to={para}&su=", correo.Enlaces.Gmail, StringComparison.Ordinal);
        Assert.StartsWith($"https://outlook.live.com/mail/0/deeplink/compose?to={para}&subject=", correo.Enlaces.Outlook, StringComparison.Ordinal);
        Assert.Contains("&body=", correo.Enlaces.Gmail, StringComparison.Ordinal);
        Assert.Contains("&body=", correo.Enlaces.Outlook, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("mis-casos?caso=12", "/mis-casos")]
    [InlineData("/?caso=12", "/")]
    [InlineData("", "/")]
    [InlineData(null, "/")]
    [InlineData("http://127.0.0.1:5064/papelera#arriba", "/papelera")]
    [InlineData("C:\\Users\\ana\\casos.db", "/")]
    [InlineData("/Mis Casos", "/")]
    public void DatosDelReporte_Pantalla_QuedaSoloLaRutaSinParametros(string? pantalla, string esperada)
    {
        Assert.Equal(esperada, new DatosDelReporte("0.4.1", new DateTime(2026, 12, 5), pantalla).Pantalla);
    }

    [Theory]
    [InlineData("", "reportar?desde=%2F")]
    [InlineData("casos", "reportar?desde=%2Fcasos")]
    [InlineData("?caso=12", "reportar?desde=%2F")]
    [InlineData("control-del-detalle#arriba", "reportar?desde=%2Fcontrol-del-detalle")]
    [InlineData("reportar?desde=/casos", "reportar")]
    public void EnlaceParaReportar_RutaActual_LlevaSoloLaRuta(string rutaRelativa, string esperado)
    {
        Assert.Equal(esperado, DatosDelReporte.EnlaceParaReportar(rutaRelativa));
    }
}
