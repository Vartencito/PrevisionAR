using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Planillas;
using PrevisionAR.Web.Tests.Chat;

namespace PrevisionAR.Web.Tests.Planillas;

/// <summary>ADR 0022, decisión 3: qué lleva la planilla de "Exportar todos a Excel". Casos ficticios.</summary>
public class TablasDeCasosTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 7);

    private static CasoParaExportar Guardado(long id, CasoEnEdicion caso) =>
        new(id, caso.Referencia, ArchivoDeCasos.Guardar(caso, "0.0.0-test"), CasosDePrueba.Base, CasosDePrueba.Base.AddDays(1));

    private static CasosEnPlanilla Armar(params CasoParaExportar[] casos) => TablasDeCasos.Armar(casos, "0.0.0-test", Hoy);

    private static HojaDePlanilla Hoja(CasosEnPlanilla armado, string nombre) => armado.Planilla.Hojas.Single(h => h.Nombre == nombre);

    private static Celda Valor(HojaDePlanilla hoja, int fila, string columna) => hoja.Filas[fila][hoja.Columnas.ToList().IndexOf(columna)];

    [Fact]
    public void Armar_TresHojas_CasosPeriodosYAcercaDe()
    {
        var armado = Armar(Guardado(1, CasosDePrueba.SinServicios()));

        Assert.Equal([TablasDeCasos.HojaCasos, TablasDeCasos.HojaPeriodos, TablasDeCasos.HojaAcercaDe], armado.Planilla.Hojas.Select(h => h.Nombre));
        Assert.All(armado.Planilla.Hojas[0].Filas, f => Assert.Equal(TablasDeCasos.ColumnasDeCasos.Count, f.Count));
    }

    [Fact]
    public void Armar_DosCasos_UnaFilaPorCasoNumeradaYUnaPorPeriodo()
    {
        var armado = Armar(Guardado(10, CasosDePrueba.ConSuperposicion()), Guardado(20, CasosDePrueba.SinServicios()));

        var casos = Hoja(armado, TablasDeCasos.HojaCasos);
        var periodos = Hoja(armado, TablasDeCasos.HojaPeriodos);
        Assert.Equal(2, casos.Filas.Count);
        Assert.Equal([new CeldaEntera(1), new CeldaEntera(2)], casos.Filas.Select(f => f[0]));
        Assert.Equal(5 + 1, periodos.Filas.Count);
        Assert.Equal(new CeldaDeTexto("Lopez ficticio"), Valor(periodos, 5, "Referencia"));
        Assert.Equal(new CeldaEntera(2), Valor(periodos, 5, "N.º de caso"));
        Assert.Equal(2, armado.Casos);
        Assert.Equal(0, armado.SinCalcular);
    }

    [Fact]
    public void Armar_CasoCalculable_MismosResultadosQueElMotor()
    {
        var caso = CasosDePrueba.ConSuperposicion();
        var esperado = EvaluacionDeDerecho.Evaluar(caso.ADatosDelCaso()).Pbu;

        var casos = Hoja(Armar(Guardado(1, caso)), TablasDeCasos.HojaCasos);

        Assert.Equal(new CeldaEntera(esperado.ComputoDeServicios.Total.Anios), Valor(casos, 0, "Servicios: años"));
        Assert.Equal(new CeldaEntera(esperado.ComputoDeServicios.Total.Meses), Valor(casos, 0, "Servicios: meses"));
        Assert.Equal(new CeldaEntera(esperado.ComputoDeServicios.Total.Dias), Valor(casos, 0, "Servicios: días"));
        Assert.Equal(new CeldaEntera(esperado.ComputoDeServicios.Superposiciones.Count), Valor(casos, 0, "Superposiciones"));
        Assert.Equal(new CeldaEntera(esperado.ServiciosAcreditadosMeses), Valor(casos, 0, "Servicios acreditados (meses)"));
        Assert.Equal(new CeldaEntera(esperado.EdadCumplidaMeses), Valor(casos, 0, "Edad cumplida (meses)"));
        Assert.Equal(new CeldaSiNo(esperado.TieneDerecho), Valor(casos, 0, "¿Cumple los requisitos de la PBU?"));
        Assert.Equal(new CeldaDeTexto("R001, R002, R008"), Valor(casos, 0, "Reglas aplicadas"));
        Assert.Equal(Celda.Vacia, Valor(casos, 0, "Observación"));
    }

    [Fact]
    public void Armar_DatosDelCaso_ConPalabrasYFechas()
    {
        var casos = Hoja(Armar(Guardado(1, CasosDePrueba.ConSuperposicion())), TablasDeCasos.HojaCasos);

        Assert.Equal(new CeldaDeTexto("Gomez ficticia"), Valor(casos, 0, "Referencia"));
        Assert.Equal(new CeldaDeFecha(new DateOnly(1964, 5, 10)), Valor(casos, 0, "Fecha de nacimiento"));
        Assert.Equal(new CeldaDeTexto("Mujer"), Valor(casos, 0, "Sexo"));
        Assert.Equal(new CeldaSiNo(false), Valor(casos, 0, "Régimen diferencial"));
    }

    [Fact]
    public void Armar_Periodos_TipoConPalabrasConAportesYHastaVacio()
    {
        var periodos = Hoja(Armar(Guardado(1, CasosDePrueba.ConSuperposicion())), TablasDeCasos.HojaPeriodos);

        Assert.Equal(new CeldaDeTexto("Autónomo"), Valor(periodos, 2, "Tipo"));
        Assert.Equal(new CeldaDeTexto("Relación de dependencia"), Valor(periodos, 0, "Tipo"));
        Assert.Equal(new CeldaSiNo(false), Valor(periodos, 3, "Con aportes"));
        Assert.Equal(new CeldaDeFecha(new DateOnly(2013, 3, 1)), Valor(periodos, 4, "Desde"));
        Assert.Equal(Celda.Vacia, Valor(periodos, 4, "Hasta"));
    }

    [Fact]
    public void Armar_CasoQueNoSePuedeCalcular_SaleConObservacionYSinResultados()
    {
        var armado = Armar(Guardado(1, CasosDePrueba.Incalculable()));

        var casos = Hoja(armado, TablasDeCasos.HojaCasos);
        Assert.IsType<CeldaDeTexto>(Valor(casos, 0, "Observación"));
        Assert.Equal(Celda.Vacia, Valor(casos, 0, "Servicios: años"));
        Assert.Equal(Celda.Vacia, Valor(casos, 0, "Reglas aplicadas"));
        Assert.Equal(new CeldaDeTexto("Mal cargado"), Valor(casos, 0, "Referencia"));
        Assert.Single(Hoja(armado, TablasDeCasos.HojaPeriodos).Filas);
        Assert.Equal(1, armado.SinCalcular);
    }

    [Fact]
    public void Armar_CasoQueNoSePuedeAbrir_SaleConReferenciaYMotivo()
    {
        var masNuevo = new CasoParaExportar(1, "Guardado en otra versión", """{"formato":"PrevisionAR.Caso","versionDelFormato":99}""", CasosDePrueba.Base, CasosDePrueba.Base);

        var armado = Armar(masNuevo);

        var casos = Hoja(armado, TablasDeCasos.HojaCasos);
        Assert.Equal(new CeldaDeTexto("Guardado en otra versión"), Valor(casos, 0, "Referencia"));
        Assert.Equal(new CeldaDeTexto(TablasDeCasos.PrefijoNoSePudoAbrir + ArchivoDeCasos.MensajeVersionPosterior), Valor(casos, 0, "Observación"));
        Assert.Equal(TablasDeCasos.ColumnasDeCasos.Count, casos.Filas[0].Count);
        Assert.Empty(Hoja(armado, TablasDeCasos.HojaPeriodos).Filas);
        Assert.Equal(1, armado.SinCalcular);
    }

    [Fact]
    public void Armar_FechaDeCalculoEnElAnio9999_ObservacionSinCortarLaExportacion()
    {
        var extremo = CasosDePrueba.ConSuperposicion("Año extremo"); // tiene un período sin fecha hasta
        extremo.FechaDeCalculo = new DateOnly(9999, 12, 31);

        var armado = Armar(Guardado(1, extremo), Guardado(2, CasosDePrueba.SinServicios()));

        var casos = Hoja(armado, TablasDeCasos.HojaCasos);
        // Desde el PR #110 el motor rechaza la fecha con su propio mensaje (rango 1900–2100), que va a la observación.
        var observacion = Assert.IsType<CeldaDeTexto>(Valor(casos, 0, "Observación"));
        Assert.Contains("1900", observacion.Valor, StringComparison.Ordinal);
        Assert.Equal(Celda.Vacia, Valor(casos, 1, "Observación"));
        Assert.Equal(1, armado.SinCalcular);
    }

    [Fact]
    public void Armar_CasoSinPeriodos_UnaFilaConLosDatosDeLaPersona()
    {
        var caso = CasosDePrueba.SinServicios("Sin historia");
        caso.Filas.Clear();

        var periodos = Hoja(Armar(Guardado(1, caso)), TablasDeCasos.HojaPeriodos);

        Assert.Single(periodos.Filas);
        Assert.Equal(new CeldaDeTexto("Sin historia"), Valor(periodos, 0, "Referencia"));
    }

    [Fact]
    public void Armar_SinCasos_HojasConSoloTitulos()
    {
        var armado = Armar();

        Assert.Empty(Hoja(armado, TablasDeCasos.HojaCasos).Filas);
        Assert.Empty(Hoja(armado, TablasDeCasos.HojaPeriodos).Filas);
    }

    [Fact]
    public void Armar_AcercaDe_DiceVersionFechaYQueEsOrientativo()
    {
        var acerca = Hoja(Armar(Guardado(1, CasosDePrueba.SinServicios())), TablasDeCasos.HojaAcercaDe);

        var texto = string.Join(" ", acerca.Filas.Select(f => ((CeldaDeTexto)f[0]).Valor));
        Assert.Contains("07/12/2026", texto, StringComparison.Ordinal);
        Assert.Contains("0.0.0-test", texto, StringComparison.Ordinal);
        Assert.Contains("orientativos", texto, StringComparison.Ordinal);
        Assert.Contains("no está cifrado", texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Armar_ConElEscritor_GeneraUnXlsxIgualCadaVez()
    {
        var casos = new[] { Guardado(1, CasosDePrueba.ConSuperposicion()), Guardado(2, CasosDePrueba.Incalculable()) };

        Assert.Equal(EscritorDeXlsx.Escribir(Armar(casos).Planilla), EscritorDeXlsx.Escribir(Armar(casos).Planilla));
    }

    [Fact]
    public void NombreSugerido_SinDatosDelCliente()
    {
        Assert.Equal("casos-2026-12-07.xlsx", TablasDeCasos.NombreSugerido(Hoy));
    }
}
