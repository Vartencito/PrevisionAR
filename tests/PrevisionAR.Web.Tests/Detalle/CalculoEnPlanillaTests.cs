using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.Planillas;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Exportar el cálculo a Excel (issue #87): copia lo del motor, con todos los decimales. CD-001 anonimizado.</summary>
public class CalculoEnPlanillaTests
{
    private static DiferenciasCalculadas Diferencias()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 3_290_635.18m, [dato privado]m, 3_290_635.18m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        return new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 5), [dato privado]m, [dato privado]m, [dato privado]m, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));
    }

    [Fact]
    public void Armar_Cd001_ResumenYUnaHojaPorCuadroEnOrden()
    {
        var diferencias = Diferencias();
        var (intereses, _) = InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2026, 10, 31), CargaDeTasasDeInteres.DelPrograma());
        var promedio = new ResultadoDelPromedio([dato privado]m, [dato privado]m,
            [new MesActualizado(new RemuneracionMensual(2015, 12, [dato privado]m, 111.45m), [dato privado]m, [dato privado]m, false)], [], []);
        var anexos = ResumenDelCaso.Numerar([ResumenDelCaso.DeLasDiferencias(diferencias, intereses), ResumenDelCaso.DelPromedio(promedio, null)]);

        var planilla = CalculoEnPlanilla.Armar(anexos, new DateOnly(2026, 1, 5), "0.5.0", "Valores oficiales del programa: hasta 12/2026.");

        Assert.Equal(["Resumen", "Promedio ANSES", "Diferencias", "Intereses"], planilla.Hojas.Select(h => h.Nombre));
        // Con todos los decimales, no redondeado como en pantalla.
        Assert.Equal(Celda.Numero([dato privado]m), planilla.Hojas[1].Filas[0][3]);
        Assert.Equal(Celda.Numero([dato privado]m), planilla.Hojas[2].Filas[^1][^1]);
        Assert.Equal(Celda.Numero([dato privado]m), planilla.Hojas[3].Filas[^2][7]);
        Assert.Equal(Celda.Numero([dato privado]m), planilla.Hojas[3].Filas[^1][2]);
        Assert.Contains(planilla.Hojas[0].Filas, f => f[0] == Celda.Texto("Resultado") && ((CeldaDeTexto)f[1]).Valor.StartsWith("Los intereses al 31/10/2026 son $ [dato privado]", StringComparison.Ordinal));
        Assert.Contains(planilla.Hojas[0].Filas, f => f[1] == Celda.Texto("Valores oficiales") && f[2] == Celda.Texto("Valores oficiales del programa: hasta 12/2026."));
        Assert.Contains(planilla.Hojas[0].Filas, f => f[0] == Celda.Texto("A validar") && f[2] == Celda.Entero(anexos[1].Parte.CriteriosAValidar));
        Assert.Contains(planilla.Hojas[0].Filas, f => f[0] == Celda.Texto("Nota") && f[1] == Celda.Texto("No calculado en este informe: control del detalle, haber al pago, reajuste."));
        Assert.NotEmpty(EscritorDeXlsx.Escribir(planilla));
    }

    [Fact]
    public void Control_ConPcYPap_UnaFilaPorPrestacion()
    {
        var pc = new PrestacionRecalculada("PC", 0, 15, 15, [dato privado]m, [dato privado]m, null, [dato privado]m, [dato privado]m, false);
        var pap = new PrestacionRecalculada("PAP", 0, 31, 31, [dato privado]m, [dato privado]m, null, [dato privado]m, null, false);

        var hoja = CalculoEnPlanilla.Control(new ResultadoControlDelDetalle(false, null, pc, pap, []));

        Assert.Equal([Celda.Texto("PC"), Celda.Entero(15), Celda.Numero([dato privado]m), Celda.Numero([dato privado]m), Celda.Numero([dato privado]m), Celda.Numero(0m)], hoja.Filas[0]);
        Assert.Equal(Celda.Vacia, hoja.Filas[1][4]);
        Assert.Equal(Celda.Vacia, hoja.Filas[1][5]);
    }

    [Fact]
    public void Movilidad_UnaFilaPorMesConElHaberDelMotor()
    {
        var valores = new PrevisionAR.Motor.ValoresOficiales.ValoresDelMes(2026, 1, 2.5m, 349_299.32m, 2_350_453.70m, 159_788.50m, 1m, 2m, "Norma ficticia", "https://ejemplo");
        var haber = new ResultadoDelHaberMensual([dato privado]m, 0m, 940_181.48m, 3_290_635.18m, [dato privado]m, 3_290_635.18m, []);
        var movilidad = new ResultadoDeMovilidad([new MesDeMovilidad(1m, [dato privado]m, [dato privado]m, valores, haber)], null, "ficticia");

        var fila = CalculoEnPlanilla.Movilidad(movilidad).Filas.Single();

        Assert.Equal(Celda.Texto("01/2026"), fila[0]);
        Assert.Equal(Celda.Vacia, fila[1]); // el primer mes ya trae su aumento, como en la pantalla
        Assert.Equal(Celda.Numero([dato privado]m), fila[8]);
        Assert.Equal(Celda.Numero(3_290_635.18m), fila[9]);
    }

    [Fact]
    public void Movilidad_SegundoMes_LlevaElAumentoDelMes()
    {
        var enero = new PrevisionAR.Motor.ValoresOficiales.ValoresDelMes(2026, 1, 2.5m, 349_299.32m, 2_350_453.70m, 159_788.50m, 1m, 2m, "Norma ficticia", "https://ejemplo");
        var febrero = enero with { Mes = 2, MovilidadPorcentaje = 2.85m };
        var haber = new ResultadoDelHaberMensual(1m, 0m, 0m, 1m, 0m, 1m, []);
        var movilidad = new ResultadoDeMovilidad([new MesDeMovilidad(1m, 1m, 1m, enero, haber), new MesDeMovilidad(1.0285m, 1m, 1m, febrero, haber)], null, "ficticia");

        var filas = CalculoEnPlanilla.Movilidad(movilidad).Filas;

        Assert.Equal(Celda.Vacia, filas[0][1]);
        Assert.Equal(Celda.Numero(2.85m), filas[1][1]);
    }

    [Fact]
    public void Reajuste_CoeficienteConMuchosDecimales_SeExportaConDiez()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste(
            [new RemuneracionReajustada(2015, 12, 1m, 108.67265485329453308332346368m, 108.67265485329453308332346368m, "RIPTE", null)]),
            new ResultadoDelPromedio(1m, null, [], [], []), null, []);

        var fila = CalculoEnPlanilla.Reajuste(reajuste).Filas[0];

        Assert.Equal(Celda.Numero(108.6726548533m), fila[2]);
        Assert.Equal(Celda.Numero(108.67265485329453308332346368m), fila[3]); // el importe va completo, como en "Promedio ANSES"
    }

    [Fact]
    public void Reajuste_ConYSinMeses_TerminaConElPromedio()
    {
        var conMeses = new ReajusteCalculado(new ResultadoDeReajuste(
            [new RemuneracionReajustada(2015, 12, [dato privado]m, 108.672633m, 3_500_000.123m, "RIPTE 12/2015 a 01/2026", null),
             new RemuneracionReajustada(2016, 1, 1m, null, null, null, "Sin coeficiente")]), new ResultadoDelPromedio([dato privado]m, null, [], [], []), null, []);

        var hoja = CalculoEnPlanilla.Reajuste(conMeses);

        Assert.Equal(Celda.Numero(108.672633m), hoja.Filas[0][2]);
        Assert.Equal(Celda.Texto("Sin coeficiente"), hoja.Filas[1][5]);
        Assert.Equal([Celda.Texto("Promedio reajustado"), Celda.Vacia, Celda.Vacia, Celda.Numero([dato privado]m)], hoja.Filas[^1]);
        Assert.Single(CalculoEnPlanilla.Reajuste(ReajusteCalculado.ConErrores("x")).Filas);
    }

    [Fact]
    public void Reajuste_CasoMixto_AgregaLaComputadaLaRentaYElPromedioDeAutonomos()
    {
        var mes = RemuneracionMensual.DelPrpa(2029, 4, 450m, 900m);
        var promedio = new ResultadoDelPromedio(885m, null, [new MesActualizado(mes, 900m, 750m, false) { Renta = 300m, RentaComputada = 250m, RecorteSimultaneo = true }], [], [])
        {
            Autonomos = new ResultadoDeAutonomos(3_000m, 12, 250m, 12, 12),
        };
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([new RemuneracionReajustada(2029, 4, 450m, 2m, 900m, "E", null)]), promedio, null, []);

        var hoja = CalculoEnPlanilla.Reajuste(reajuste);

        Assert.Equal(["Computada en el promedio", "Renta de autónomo computada"], hoja.Columnas.Skip(6));
        Assert.Equal(Celda.Numero(750m), hoja.Filas[0][6]);
        Assert.Equal(Celda.Numero(250m), hoja.Filas[0][7]);
        Assert.Equal([Celda.Texto("Promedio de autónomos reajustado"), Celda.Vacia, Celda.Vacia, Celda.Numero(250m)], hoja.Filas[^1]);
    }

    [Fact]
    public void Intereses_SinTotal_DejaLasCeldasVacias()
    {
        var intereses = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2026, 1, 20m)], new DateOnly(2026, 3, 31),
            new SerieDeTasaAcumulada("Ficticia", new Dictionary<DateOnly, decimal>())));

        var hoja = CalculoEnPlanilla.Intereses(intereses);

        Assert.Equal(Celda.Vacia, hoja.Filas[^1][2]);
        Assert.Equal("La serie \"Ficticia\" no tiene el valor del 31/01/2026.", ((CeldaDeTexto)hoja.Filas[0][8]).Valor);
    }

    [Fact]
    public void Control_FueraDeAlcance_DiceElMotivo()
    {
        var hoja = CalculoEnPlanilla.Control(new ResultadoControlDelDetalle(true, "Solicitud anterior al 01/07/2007.", null, null, []));

        Assert.Equal([Celda.Texto("Fuera de alcance"), Celda.Texto("Solicitud anterior al 01/07/2007.")], hoja.Filas.Single());
    }

    [Fact]
    public void NombreSugerido_ConLaFecha()
    {
        Assert.Equal("calculo-2026-12-12.xlsx", CalculoEnPlanilla.NombreSugerido(new DateOnly(2026, 12, 12)));
    }
}
