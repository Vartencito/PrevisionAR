using PrevisionAR.Web.Reportes;

namespace PrevisionAR.Web.Tests.Reportes;

/// <summary>
/// ADR 0016, decisión 2. Todos los datos son inventados: los CUIL tienen el verificador calculado para el test
/// (20-12345678-6: suma 148, resto 5, 11 - 5 = 6), los correos usan example.com y los teléfonos son ficticios.
/// </summary>
public class DetectorDeDatosPersonalesTests
{
    [Theory]
    [InlineData("El CUIL del cliente es 20-12345678-6 y no lo toma.", "20-12345678-6")]
    [InlineData("cuil 20123456786", "20123456786")]
    [InlineData("CUIL 20-12.345.678-6", "20-12.345.678-6")]
    [InlineData("otro: 27-33333333-9.", "27-33333333-9")]
    public void Buscar_CuilConVerificadorValido_LoDetecta(string texto, string fragmento)
    {
        var dato = Assert.Single(DetectorDeDatosPersonales.Buscar(texto));

        Assert.Equal(TipoDeDatoPersonal.CuilOCuit, dato.Tipo);
        Assert.Equal(fragmento, dato.Fragmento);
    }

    [Theory]
    [InlineData("DNI 12345678", "12345678")]
    [InlineData("D.N.I. 12.345.678", "12.345.678")]
    [InlineData("documento 7.654.321 de la señora", "7.654.321")]
    [InlineData("dni nro. 23456789", "23456789")]
    [InlineData("el número 12.345.678 no anda", "12.345.678")]
    public void Buscar_Dni_LoDetecta(string texto, string fragmento)
    {
        var dato = Assert.Single(DetectorDeDatosPersonales.Buscar(texto));

        Assert.Equal(TipoDeDatoPersonal.Dni, dato.Tipo);
        Assert.Equal(fragmento, dato.Fragmento);
    }

    [Fact]
    public void Buscar_Correo_LoDetecta()
    {
        var dato = Assert.Single(DetectorDeDatosPersonales.Buscar("Escribirle a ana.ejemplo@example.com por favor"));

        Assert.Equal(TipoDeDatoPersonal.Correo, dato.Tipo);
        Assert.Equal("ana.ejemplo@example.com", dato.Fragmento);
    }

    [Theory]
    [InlineData("llamar al +54 9 11 1234-5678", "+54 9 11 1234-5678")]
    [InlineData("su número 11 1234-5678 está mal", "11 1234-5678")]
    [InlineData("fijo (0351) 423-4567", "(0351) 423-4567")]
    [InlineData("cel 1512345678", "1512345678")]
    [InlineData("whatsapp: 3514234567", "3514234567")]
    public void Buscar_Telefono_LoDetecta(string texto, string fragmento)
    {
        var dato = Assert.Single(DetectorDeDatosPersonales.Buscar(texto));

        Assert.Equal(TipoDeDatoPersonal.Telefono, dato.Tipo);
        Assert.Equal(fragmento, dato.Fragmento);
    }

    [Theory]
    [InlineData("cuil 20-12345678-5")] // verificador incorrecto
    [InlineData("cobra $ 1.234.567,89 por mes")]
    [InlineData("cobra $1.234.567 por mes")]
    [InlineData("un haber de 1.234.567,89")]
    [InlineData("desde 01/02/2020 hasta 2020-02-01")]
    [InlineData("desde 01-02-2020")]
    [InlineData("trabajé de 2010-2015 en la fábrica")]
    [InlineData("según la Ley 24.241 y la Res. 2018/2023")]
    [InlineData("la regla R001 da 30 años")]
    [InlineData("trabajó del 01-03-2015 - 31-12-2018 en relación de dependencia")]
    [InlineData("los años 11 2020 2021 2022 no aparecen")]
    [InlineData("un haber de 15000000 no puede ser")]
    [InlineData("cobra 1.500.000 pesos")]
    [InlineData("no se le 12345678 ve el aporte")]
    [InlineData("Cargué dos períodos que se superponen entre marzo y junio y el programa no me avisó.\n\nEsperaba ver el aviso de superposición en el resultado.")]
    public void Buscar_TextoSinDatosPersonales_NoAvisa(string texto)
    {
        Assert.Empty(DetectorDeDatosPersonales.Buscar(texto));
    }

    [Fact]
    public void Buscar_VariosDatos_LosDevuelveEnOrdenYSinSuperponerse()
    {
        var detectados = DetectorDeDatosPersonales.Buscar("Cliente cuil 20-12345678-6, cel 1512345678, mail ana@example.com");

        Assert.Equal([TipoDeDatoPersonal.CuilOCuit, TipoDeDatoPersonal.Telefono, TipoDeDatoPersonal.Correo], detectados.Select(d => d.Tipo));
    }

    [Fact]
    public void Buscar_LibretaEnMayusculas_LaDetectaComoDni()
    {
        var dato = Assert.Single(DetectorDeDatosPersonales.Buscar("LE 4.567.890"));

        Assert.Equal(TipoDeDatoPersonal.Dni, dato.Tipo);
    }

    [Fact]
    public void Tapar_DatosDetectados_LosReemplazaYDejaElRestoIgual()
    {
        const string texto = "Cliente cuil 20-12345678-6, cel 1512345678. No calcula bien.";

        var tapado = DetectorDeDatosPersonales.Tapar(texto, DetectorDeDatosPersonales.Buscar(texto));

        Assert.Equal("Cliente cuil [dato quitado], cel [dato quitado]. No calcula bien.", tapado);
        Assert.Empty(DetectorDeDatosPersonales.Buscar(tapado));
    }
}
