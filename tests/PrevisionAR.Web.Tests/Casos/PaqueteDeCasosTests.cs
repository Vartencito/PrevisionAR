using System.IO.Compression;
using System.Text;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Tests.Chat;

namespace PrevisionAR.Web.Tests.Casos;

/// <summary>ADR 0022, S2 y E1: todos los casos en un .zip y su vuelta. Datos ficticios, todo en memoria.</summary>
public class PaqueteDeCasosTests
{
    private static string Json(CasoEnEdicion caso) => ArchivoDeCasos.Guardar(caso, "0.0.0-test");

    [Fact]
    public void ArmarYAbrir_DosCasos_MismosContenidosYNombresSinDatosDelCliente()
    {
        string[] contenidos = [Json(CasosDePrueba.ConSuperposicion()), Json(CasosDePrueba.SinServicios())];

        var paquete = PaqueteDeCasos.Armar(contenidos);

        using (var zip = new ZipArchive(new MemoryStream(paquete), ZipArchiveMode.Read))
        {
            Assert.Equal(["caso-0001.previsionar.json", "caso-0002.previsionar.json"], zip.Entries.Select(e => e.FullName));
            using var lector = new StreamReader(zip.Entries[1].Open(), Encoding.UTF8);
            Assert.Equal(contenidos[1], lector.ReadToEnd());
        }

        var abiertos = PaqueteDeCasos.Abrir("casos.zip", paquete);
        Assert.Equal(["Gomez ficticia", "Lopez ficticio"], abiertos.Select(a => a.Apertura.Caso!.Referencia));
        Assert.Equal("casos.zip › caso-0001.previsionar.json", abiertos[0].Nombre);
    }

    [Fact]
    public void Armar_ContenidoQueEstaVersionNoAbre_LoCopiaTalCual()
    {
        const string masNuevo = """{"formato":"PrevisionAR.Caso","versionDelFormato":99}""";

        var abiertos = PaqueteDeCasos.Abrir("casos.zip", PaqueteDeCasos.Armar([masNuevo]));

        Assert.Equal(ArchivoDeCasos.MensajeVersionPosterior, Assert.Single(abiertos).Apertura.Error);
    }

    [Fact]
    public void Armar_MismosCasosDosVeces_MismosBytes()
    {
        string[] contenidos = [Json(CasosDePrueba.SinServicios())];

        Assert.Equal(PaqueteDeCasos.Armar(contenidos), PaqueteDeCasos.Armar(contenidos));
    }

    [Fact]
    public void Abrir_ArchivoDanadoDentroDelPaquete_SeInformaYNoImpideLosDemas()
    {
        var paquete = Zip(("a.previsionar.json", Json(CasosDePrueba.SinServicios())), ("b.previsionar.json", "{ dañado"), ("leame.txt", "hola"));

        var abiertos = PaqueteDeCasos.Abrir("casos.zip", paquete);

        Assert.Equal(3, abiertos.Count);
        Assert.NotNull(abiertos[0].Apertura.Caso);
        Assert.StartsWith(ArchivoDeCasos.MensajeArchivoInvalido, abiertos[1].Apertura.Error, StringComparison.Ordinal);
        Assert.Equal(PaqueteDeCasos.MensajeNoEsCaso, abiertos[2].Apertura.Error);
    }

    [Fact]
    public void Abrir_PaqueteDeCsvExportado_ExplicaQueHayQueDescomprimirlo()
    {
        var abiertos = PaqueteDeCasos.Abrir("casos-csv.zip", Zip(("periodos.csv", "a;b")));

        Assert.Equal(PaqueteDeCasos.MensajePlanillaEnPaquete, Assert.Single(abiertos).Apertura.Error);
    }

    [Fact]
    public void Abrir_EntradaComprimidaDanada_SoloEsaFalla()
    {
        var paquete = PaqueteDeCasos.Armar([Json(CasosDePrueba.SinServicios()), Json(CasosDePrueba.ConSuperposicion())]);
        // Se alteran los datos comprimidos de la segunda entrada (después de su encabezado local).
        var nombre = Encoding.ASCII.GetBytes("caso-0002.previsionar.json");
        var inicio = paquete.AsSpan().IndexOf(nombre) + nombre.Length;
        for (var i = inicio + 5; i < inicio + 40; i++)
        {
            paquete[i] ^= 0xFF;
        }

        var abiertos = PaqueteDeCasos.Abrir("casos.zip", paquete);

        Assert.Equal(2, abiertos.Count);
        Assert.NotNull(abiertos[0].Apertura.Caso);
        Assert.Null(abiertos[1].Apertura.Caso);
    }

    [Fact]
    public void NombreDelCaso_MasDeMilCasos_OrdenAlfabeticoIgualAlNumerico()
    {
        Assert.True(string.CompareOrdinal(PaqueteDeCasos.NombreDelCaso(101), PaqueteDeCasos.NombreDelCaso(1000)) < 0);
    }

    [Fact]
    public void Abrir_NoEsZip_UnSoloResultadoConElMotivo()
    {
        var abiertos = PaqueteDeCasos.Abrir("planilla.zip", Encoding.UTF8.GetBytes("esto no es un zip"));

        var unico = Assert.Single(abiertos);
        Assert.Equal("planilla.zip", unico.Nombre);
        Assert.Equal(PaqueteDeCasos.MensajeNoEsPaquete, unico.Apertura.Error);
    }

    [Fact]
    public void Abrir_DemasiadosArchivos_NoAbreNinguno()
    {
        var entradas = Enumerable.Range(0, PaqueteDeCasos.MaximoDeArchivos + 1).Select(i => ($"c{i}.json", "{}")).ToArray();

        var unico = Assert.Single(PaqueteDeCasos.Abrir("casos.zip", Zip(entradas)));

        Assert.Equal(PaqueteDeCasos.MensajeDemasiadosArchivos, unico.Apertura.Error);
    }

    [Fact]
    public void Abrir_ArchivoDeMasDeUnMegaDescomprimido_SeRechazaSinLeerloEntero()
    {
        var grande = new string(' ', (int)ArchivoDeCasos.TamanioMaximoEnBytes + 10);

        var abiertos = PaqueteDeCasos.Abrir("casos.zip", Zip(("grande.json", grande), ("bien.json", Json(CasosDePrueba.SinServicios()))));

        Assert.Equal(PaqueteDeCasos.MensajeArchivoGrande, abiertos[1].Apertura.Error);
        Assert.NotNull(abiertos[0].Apertura.Caso);
    }

    [Fact]
    public void Abrir_ArchivoConBom_SeAbre()
    {
        var abiertos = PaqueteDeCasos.Abrir("casos.zip", Zip(("caso.json", "﻿" + Json(CasosDePrueba.SinServicios()))));

        Assert.NotNull(Assert.Single(abiertos).Apertura.Caso);
    }

    [Fact]
    public void NombreSugerido_SinDatosDelCliente()
    {
        Assert.Equal("casos-previsionar-2026-12-07.zip", PaqueteDeCasos.NombreSugerido(new DateOnly(2026, 12, 7)));
    }

    private static byte[] Zip(params (string Nombre, string Texto)[] archivos)
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (nombre, texto) in archivos)
            {
                using var flujo = zip.CreateEntry(nombre).Open();
                flujo.Write(Encoding.UTF8.GetBytes(texto));
            }
        }

        return memoria.ToArray();
    }
}
