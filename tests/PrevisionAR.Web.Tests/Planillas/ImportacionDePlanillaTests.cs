using System.IO.Compression;
using System.Text;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Planillas;
using PrevisionAR.Web.Tests.Chat;

namespace PrevisionAR.Web.Tests.Planillas;

/// <summary>ADR 0022, E2: importar casos desde la plantilla CSV. Todos los datos son ficticios.</summary>
public class ImportacionDePlanillaTests
{
    private const string Titulos = "N.º de caso;Referencia;Fecha de nacimiento;Sexo;Fecha de cálculo;Régimen diferencial;Empleador;Desde;Hasta;Tipo;Con aportes";

    private static PlanillaLeida Leer(params string[] filas) =>
        ImportacionDePlanilla.Leer("planilla.csv", Encoding.UTF8.GetBytes(string.Join("\r\n", [Titulos, .. filas])));

    private static CasoEnEdicion Caso(PlanillaLeida leida, int i) => leida.Casos[i].Archivo.Apertura.Caso!;

    [Fact]
    public void Leer_DosCasosConSusPeriodos_AgrupaPorNumero()
    {
        var leida = Leer(
            "1;Carpeta 1 (ficticia);15/04/1958;Hombre;01/01/2026;No;Empresa A (ficticia);01/01/1990;31/12/2009;Relación de dependencia;Sí",
            "2;Carpeta 2 (ficticia);10/05/1964;Mujer;01/12/2026;Sí;Autónoma ficticia;1/3/2000;;Autónomo;No",
            "1;Carpeta 1 (ficticia);15/04/1958;Hombre;01/01/2026;No;Empresa B (ficticia);2010-01-01;2020-06-30;Relación de dependencia;Sí");

        Assert.Null(leida.Error);
        Assert.Equal(2, leida.Casos.Count);
        var primero = Caso(leida, 0);
        Assert.Equal("Carpeta 1 (ficticia)", primero.Referencia);
        Assert.Equal(new DateOnly(1958, 4, 15), primero.FechaDeNacimiento);
        Assert.Equal(Sexo.Hombre, primero.Sexo);
        Assert.Equal(["Empresa A (ficticia)", "Empresa B (ficticia)"], primero.Filas.Select(f => f.Empleador));
        Assert.Equal(new DateOnly(2020, 6, 30), primero.Filas[1].Hasta);
        var segundo = Caso(leida, 1);
        Assert.True(segundo.TrabajoEnRegimenDiferencial);
        Assert.Null(segundo.Filas[0].Hasta);
        Assert.Equal(TipoDeServicio.Autonomo, segundo.Filas[0].Tipo);
        Assert.Equal(OrigenDelServicio.SinAportes, segundo.Filas[0].Origen);
        Assert.Equal("planilla.csv › caso N.º 2", leida.Casos[1].Archivo.Nombre);
    }

    [Fact]
    public void Leer_ColumnasDesordenadasConExtrasYMayusculasSinTildes_LasEncuentraPorTitulo()
    {
        var texto = "Servicios: años;con aportes;TIPO;hasta;desde;empleador;regimen diferencial;fecha de calculo;sexo;fecha de nacimiento;referencia;n.º de caso\r\n"
            + "35;si;relacion de dependencia;31/12/2009;01/01/1990;Empresa (ficticia);no;01/01/2026;HOMBRE;15/04/1958;Ficticio;7";

        var leida = ImportacionDePlanilla.Leer("p.csv", Encoding.UTF8.GetBytes(texto));

        Assert.Null(leida.Error);
        Assert.Equal("Empresa (ficticia)", Assert.Single(Caso(leida, 0).Filas).Empleador);
    }

    [Theory]
    [InlineData("31/12/9999")]
    [InlineData("01/01/1899")]
    [InlineData("01/01/2101")]
    public void Leer_FechaDeCalculoFueraDeRango_ElCasoNoSeAbre(string fecha)
    {
        var leida = Leer($"1;Ficticio;15/04/1958;Hombre;{fecha};No;;;;;");

        Assert.Contains("fecha de cálculo", leida.Casos[0].Archivo.Apertura.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_HastaAnteriorADesde_LoCargaTalCualConAviso()
    {
        var leida = Leer("1;Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa A;01/01/2000;31/12/1999;Autónomo;Sí");

        Assert.Equal(new DateOnly(1999, 12, 31), Assert.Single(Caso(leida, 0).Filas).Hasta);
        Assert.Contains("anterior", Assert.Single(leida.Casos[0].Avisos), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("N° de caso")]
    [InlineData("Nro. de caso")]
    [InlineData("Número de caso")]
    public void Leer_TituloDelNumeroEscritoAMano_LoReconoce(string titulo)
    {
        var texto = Titulos.Replace("N.º de caso", titulo, StringComparison.Ordinal) + "\r\n1;Ficticio;15/04/1958;Hombre;01/01/2026;No;;;;;";

        var leida = ImportacionDePlanilla.Leer("p.csv", Encoding.UTF8.GetBytes(texto));

        Assert.Null(leida.Error);
        Assert.Single(leida.Casos);
    }

    [Fact]
    public void Leer_FaltaUnaColumnaObligatoria_ErrorSinCasos()
    {
        var leida = ImportacionDePlanilla.Leer("p.csv", Encoding.UTF8.GetBytes("N.º de caso;Sexo\r\n1;Hombre"));

        Assert.Contains("Fecha de nacimiento", leida.Error, StringComparison.Ordinal);
        Assert.Empty(leida.Casos);
    }

    [Fact]
    public void Leer_FechaImposibleEnUnPeriodo_NoLaReemplazaYAvisa()
    {
        var leida = Leer(
            "1;Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa A;31/02/1990;31/12/2009;Relación de dependencia;Sí",
            "1;Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa B;01/01/2010;;Relación de dependencia;Sí");

        var (archivo, avisos) = leida.Casos[0];
        Assert.Equal(["Empresa B"], archivo.Apertura.Caso!.Filas.Select(f => f.Empleador));
        var aviso = Assert.Single(avisos);
        Assert.Contains("Fila 2", aviso, StringComparison.Ordinal);
        Assert.Contains("31/02/1990", aviso, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Monotributo", "Sí")]
    [InlineData("Autónomo", "Tal vez")]
    [InlineData("", "Sí")]
    public void Leer_TipoOConAportesDesconocido_PeriodoAfueraConAviso(string tipo, string conAportes)
    {
        var leida = Leer($"1;Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa A;01/01/1990;;{tipo};{conAportes}");

        Assert.Empty(Caso(leida, 0).Filas);
        Assert.Single(leida.Casos[0].Avisos);
    }

    [Theory]
    [InlineData("15/04/1958;X;01/01/2026;No", "sexo")]
    [InlineData("1958;Hombre;01/01/2026;No", "fecha de nacimiento")]
    [InlineData("15/04/1958;Hombre;;No", "fecha de cálculo")]
    [InlineData("15/04/1958;Hombre;01/01/2026;Quizás", "régimen diferencial")]
    public void Leer_DatoDeLaPersonaInvalido_ElCasoNoSeAbre(string persona, string dato)
    {
        var leida = Leer($"1;Ficticio;{persona};Empresa A;01/01/1990;;Autónomo;Sí");

        Assert.Contains(dato, leida.Casos[0].Archivo.Apertura.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_DatosDeLaPersonaDistintosEnUnMismoCaso_NoEligeNinguno()
    {
        var leida = Leer(
            "1;Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa A;01/01/1990;;Autónomo;Sí",
            "1;Ficticio;16/04/1958;Hombre;01/01/2026;No;Empresa B;01/01/2000;;Autónomo;Sí");

        var error = leida.Casos[0].Archivo.Apertura.Error;
        Assert.Contains("Fecha de nacimiento", error, StringComparison.Ordinal);
        Assert.Contains("fila 3", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_FilaSinNumeroDeCaso_AvisoGeneral()
    {
        var leida = Leer(";Ficticio;15/04/1958;Hombre;01/01/2026;No;Empresa A;01/01/1990;;Autónomo;Sí");

        Assert.Empty(leida.Casos);
        Assert.Contains("Fila 2", Assert.Single(leida.AvisosGenerales), StringComparison.Ordinal);
    }

    [Fact]
    public void Leer_CasoSinPeriodosYRegimenVacio_SeAbreSinPeriodosYConNo()
    {
        var leida = Leer("1;Ficticio;15/04/1958;Hombre;01/01/2026;;;;;;");

        var caso = Caso(leida, 0);
        Assert.Empty(caso.Filas);
        Assert.False(caso.TrabajoEnRegimenDiferencial);
        Assert.Empty(leida.Casos[0].Avisos);
    }

    [Fact]
    public void Leer_EmpleadorNeutralizadoPorElEscritor_RecuperaElOriginal()
    {
        var leida = Leer("1;Ficticio;15/04/1958;Hombre;01/01/2026;No;'=Empresa ficticia;01/01/1990;;Autónomo;Sí");

        Assert.Equal("=Empresa ficticia", Caso(leida, 0).Filas[0].Empleador);
    }

    [Fact]
    public void Plantilla_TieneSoloLosTitulosDeLaHojaPeriodos()
    {
        var lectura = LectorDeCsv.Leer(ImportacionDePlanilla.Plantilla());

        Assert.Equal(TablasDeCasos.ColumnasDePeriodos, lectura.Titulos);
        Assert.Empty(lectura.Filas);
        Assert.Empty(ImportacionDePlanilla.Leer("plantilla.csv", ImportacionDePlanilla.Plantilla()).Casos);
    }

    [Fact]
    public void ColumnasDeLaPlantilla_SonLasDeLaHojaPeriodos()
    {
        string[] constantes =
        [
            ImportacionDePlanilla.Numero, ImportacionDePlanilla.Referencia, ImportacionDePlanilla.Nacimiento, ImportacionDePlanilla.Sexo,
            ImportacionDePlanilla.Calculo, ImportacionDePlanilla.Regimen, ImportacionDePlanilla.Empleador, ImportacionDePlanilla.Desde,
            ImportacionDePlanilla.Hasta, ImportacionDePlanilla.Tipo, ImportacionDePlanilla.ConAportes,
        ];

        Assert.Equal(TablasDeCasos.ColumnasDePeriodos, constantes);
    }

    /// <summary>ADR 0022: exportar a CSV y volver a importar periodos.csv da los mismos casos (mismo JSON).</summary>
    [Fact]
    public void IdaYVuelta_ExportarACsvEImportarPeriodos_MismosCasos()
    {
        var originales = new[] { CasosDePrueba.ConSuperposicion("Carpeta =1 (ficticia)"), CasosDePrueba.SinServicios() };
        originales[1].TrabajoEnRegimenDiferencial = true;
        var guardados = originales.Select((c, i) => new CasoParaExportar(i + 1, c.Referencia, ArchivoDeCasos.Guardar(c, "x"), CasosDePrueba.Base, CasosDePrueba.Base)).ToList();

        var zip = TablasDeCasos.ComoCsv(TablasDeCasos.Armar(guardados, "x", new DateOnly(2026, 12, 7)).Planilla);
        byte[] periodos;
        using (var archivo = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
        {
            using var memoria = new MemoryStream();
            archivo.GetEntry("periodos.csv")!.Open().CopyTo(memoria);
            periodos = memoria.ToArray();
        }

        var leida = ImportacionDePlanilla.Leer("periodos.csv", periodos);

        Assert.Null(leida.Error);
        Assert.Equal(
            originales.Select(c => ArchivoDeCasos.Guardar(c, "x")),
            leida.Casos.Select(c => ArchivoDeCasos.Guardar(c.Archivo.Apertura.Caso!, "x")));
        Assert.All(leida.Casos, c => Assert.Empty(c.Avisos));
    }

    [Fact]
    public void IdaYVuelta_ImportarDosVeces_ElSegundoSeMarcaYaExiste()
    {
        var caso = CasosDePrueba.SinServicios();
        var guardados = new[] { new CasoParaExportar(1, caso.Referencia, ArchivoDeCasos.Guardar(caso, "x"), CasosDePrueba.Base, CasosDePrueba.Base) };
        var hoja = TablasDeCasos.Armar(guardados, "x", new DateOnly(2026, 12, 7)).Planilla.Hojas.Single(h => h.Nombre == TablasDeCasos.HojaPeriodos);
        var leida = ImportacionDePlanilla.Leer("periodos.csv", EscritorDeCsv.ABytes(EscritorDeCsv.Escribir(hoja)));

        var revision = RevisionDeImportacion.Revisar(leida.Casos, [ArchivoDeCasos.Guardar(caso, "0.4.1")]);

        Assert.Equal(EstadoParaImportar.YaExiste, Assert.Single(revision).Estado);
    }
}
