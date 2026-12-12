using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Hoja de resumen del caso (diseño en docs/conocimiento/diseno-hoja-de-resumen.md), con CD-001 anonimizado.</summary>
public class ResumenDelCasoTests
{
    private static ParteDelResumen Parte(string bloque) => new(bloque, "Título de " + bloque, [], [], [$"Frase de {bloque}. (Anexo {ResumenDelCaso.MarcaDelAnexo})"]);

    [Fact]
    public void Numerar_SoloLosCalculados_NumeraEnRomanoEnElOrdenDeLaPagina()
    {
        var anexos = ResumenDelCaso.Numerar([Parte("diferencias"), null, Parte("promedio"), Parte("reajuste")]);

        Assert.Equal(["I", "II", "III"], anexos.Select(a => a.Numero));
        Assert.Equal(["promedio", "reajuste", "diferencias"], anexos.Select(a => a.Parte.Bloque));
        Assert.Equal("Frase de diferencias. (Anexo III)", Assert.Single(anexos[2].Frases));
        Assert.Equal("Anexo III – Título de diferencias", anexos[2].Titulo);
        Assert.Equal("No calculado en este informe: control del detalle, haber al pago.", ResumenDelCaso.NoCalculado(anexos));
    }

    [Fact]
    public void NoCalculado_EstanTodos_NoDiceNada()
    {
        Assert.Null(ResumenDelCaso.NoCalculado(ResumenDelCaso.Numerar(ResumenDelCaso.Bloques.Select(Parte))));
    }

    [Fact]
    public void Numerar_BloqueDesconocido_EsUnError()
    {
        Assert.Throws<ArgumentException>(() => ResumenDelCaso.Numerar([Parte("otro")]));
    }

    [Fact]
    public void DelPromedio_Cd001_DiceElPromedioYLaDiferenciaConAnses()
    {
        var promedio = new ResultadoDelPromedio(3_712_996.86m, 3_712_996.77m, [], [], []);

        var parte = ResumenDelCaso.DelPromedio(promedio, "$ 3.823.372,80");

        Assert.Equal("El promedio de las 120 remuneraciones con el índice de ANSES es $ 3.712.996,86, $ 0,09 más que el del detalle de ANSES. (Anexo {anexo}, Mes por mes)", parte.Frases[0]);
        Assert.Equal(new ParametroDelResumen("Tope a la remuneración actualizada (promedio de ANSES)", "$ 3.823.372,80"), parte.Parametros[0]);
        Assert.Equal(CatalogoDeFichas.PromedioDeRemuneraciones.PuntosAValidar.Count + CatalogoDeFichas.ActualizacionDeRemuneraciones.PuntosAValidar.Count, parte.CriteriosAValidar);
    }

    [Fact]
    public void DelReajuste_Cd001_DiceCuantoMenosDaQueAnses()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), new ResultadoDelPromedio(3_563_822.07m, null, [], [], []), 3_712_996.77m, []);

        var parte = ResumenDelCaso.DelReajuste(reajuste, "ISBIC hasta 02/2009", "trunca", "no");

        Assert.Equal("Con los índices elegidos, el promedio reajustado es $ 3.563.822,07: $ 149.174,70 (4,02 %) menos que con el índice de ANSES. (Anexo {anexo}, Promedio reajustado)", parte.Frases[0]);
    }

    [Fact]
    public void DeLasDiferencias_Cd001ConIntereses_RepiteLosNumerosDelInforme()
    {
        // R015 caso 6 y R016 caso 5: los haberes del informe "Diferencias" de CD-001.
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 3_290_635.18m, 3_666_356.09m, 3_290_635.18m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 5),
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        var diferencias = new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 5), 3_563_822.15m, 801_859.98m, 1_657_177.29m, DiferenciasDeHaberes.Calcular(datos), null);
        var (intereses, _) = InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2026, 10, 31), CargaDeTasasDeInteres.DelPrograma());

        var parte = ResumenDelCaso.DeLasDiferencias(diferencias, intereses);

        Assert.Equal(
        [
            "El primer mes (01/2026), el haber reclamado es $ 3.666.356,09 y el percibido $ 3.290.635,18: diferencia de + $ 375.720,91. (Anexo {anexo}, Diferencias mes a mes)",
            "El retroactivo de 01/2026 a 01/2026 suma + $ 306.087,30 de capital. (Anexo {anexo}, Diferencias mes a mes)",
            "Los intereses al 31/10/2026 son $ 45.794,95; capital más intereses: + $ 351.882,25. (Anexo {anexo}, Intereses mes a mes)",
        ], parte.Frases);
        Assert.Equal(["no aplicado", "proporcional, 26/30 (solicitud 05/01/2026)", "6 %", "Tasa pasiva promedio del BCRA (Com. 14290), al 31/10/2026"],
            parte.Parametros.Select(p => p.Valor));
        Assert.Equal([Reglas.DiferenciasDeHaberes, Reglas.InteresesDelRetroactivo], parte.Fichas);
    }

    [Fact]
    public void DeLasDiferencias_SinIntereses_NoLosNombra()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 100m, 90m, 90m), new MesAComparar(2026, 2, 100m, 120m, 120m)], CriterioDelHaberMaximo.Aplicar);
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.Aplicar, Proporcional = false };
        var diferencias = new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 5), 1m, 1m, 1m, DiferenciasDeHaberes.Calcular(datos), null);

        var parte = ResumenDelCaso.DeLasDiferencias(diferencias, null);

        Assert.Equal(2, parte.Frases.Count);
        Assert.Contains("con 1 mes en negativo", parte.Frases[1], StringComparison.Ordinal);
        Assert.Equal(["aplicado", "completo", "no se descuenta"], parte.Parametros.Select(p => p.Valor));
    }

    [Fact]
    public void DelControl_FueraDeAlcance_DiceElMotivo()
    {
        var parte = ResumenDelCaso.DelControl(new ResultadoControlDelDetalle(true, "La solicitud es anterior al 01/07/2007.", null, null, []));

        Assert.Equal("La PC y la PAP no se controlaron: La solicitud es anterior al 01/07/2007. (Anexo {anexo})", parte.Frases[0]);
    }
}
