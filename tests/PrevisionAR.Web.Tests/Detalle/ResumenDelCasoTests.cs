using PrevisionAR.Motor;
using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.Detalle;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Tests.Detalle;

/// <summary>Hoja de resumen del caso (diseño en docs/conocimiento/diseno-hoja-de-resumen.md), con importes ficticios.</summary>
public class ResumenDelCasoTests
{
    private static ParteDelResumen Parte(string bloque) => new(bloque, [], [], [$"Frase de {bloque}. (Anexo {ResumenDelCaso.MarcaDelAnexo})"]);

    [Fact]
    public void Numerar_SoloLosCalculados_NumeraEnRomanoEnElOrdenDeLaPagina()
    {
        var anexos = ResumenDelCaso.Numerar([Parte(BloqueDelResumen.Diferencias), null, Parte(BloqueDelResumen.Promedio), Parte(BloqueDelResumen.Reajuste)]);

        Assert.Equal(["I", "II", "III"], anexos.Select(a => a.Numero));
        Assert.Equal(["promedio", "reajuste", "diferencias"], anexos.Select(a => a.Parte.Bloque));
        Assert.Equal("Frase de diferencias. (Anexo III)", Assert.Single(anexos[2].Frases));
        Assert.Equal("Anexo III – Haber reclamado y diferencias", anexos[2].Titulo);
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
        Assert.Throws<ArgumentException>(() => BloqueDelResumen.TituloDe("otro"));
    }

    [Theory]
    [InlineData(null, "Reajuste de las 120 remuneraciones")]
    [InlineData("IV", "Anexo IV – Reajuste de las 120 remuneraciones")]
    public void TituloConAnexo_ConYSinNumero_EsElMismoTitulo(string? numero, string esperado)
    {
        Assert.Equal(esperado, BloqueDelResumen.TituloConAnexo(BloqueDelResumen.Reajuste, numero));
    }

    [Theory]
    [InlineData(3_456_789.12, ", y coincide con el del detalle de ANSES.")]
    [InlineData(3_456_789.35, ", $ 0,23 menos que el del detalle de ANSES.")]
    [InlineData(null, " (Anexo")]
    public void DelPromedio_SegunElDeAnses_LoComparaONoDiceNada(double? anses, string esperado)
    {
        var frase = ResumenDelCaso.DelPromedio(new ResultadoDelPromedio(3_456_789.12m, (decimal?)anses, [], [], []), null).Frases[0];

        Assert.Contains("es $ 3.456.789,12" + (anses is null ? ". (Anexo" : esperado), frase, StringComparison.Ordinal);
    }

    [Fact]
    public void DelPromedio_SinTope_LoDice()
    {
        Assert.Equal("sin tope", ResumenDelCaso.DelPromedio(new ResultadoDelPromedio(1m, null, [], [], []), null).Parametros[0].Valor);
    }

    private static PrestacionRecalculada Prestacion(string nombre, decimal calculada, decimal? liquidada) =>
        new(nombre, 0, 0, 0, 0m, calculada, null, calculada, liquidada, false);

    [Fact]
    public void DelControl_ConLiquidadas_LasNombra()
    {
        var r = new ResultadoControlDelDetalle(false, null, Prestacion("PC", 787_500.00m, 787_500.00m), Prestacion("PAP", 1_575_000.00m, 1_575_000.00m), []);

        Assert.Equal("La PC calculada es $ 787.500,00 y la PAP calculada $ 1.575.000,00; ANSES liquidó $ 787.500,00 y $ 1.575.000,00. (Anexo {anexo})",
            ResumenDelCaso.DelControl(r).Frases[0]);
    }

    [Fact]
    public void DelControl_SinLiquidadas_SoloLasCalculadas()
    {
        var r = new ResultadoControlDelDetalle(false, null, Prestacion("PC", 10m, null), Prestacion("PAP", 20m, null), []);

        Assert.Equal("La PC calculada es $ 10,00 y la PAP calculada $ 20,00. (Anexo {anexo})", ResumenDelCaso.DelControl(r).Frases[0]);
    }

    [Fact]
    public void DelControl_SinPrestacionesNiMotivo_IgualDiceQueNoSeControlaron()
    {
        Assert.Equal("La PC y la PAP no se controlaron. (Anexo {anexo})", ResumenDelCaso.DelControl(new ResultadoControlDelDetalle(true, null, null, null, [])).Frases[0]);
    }

    private static HaberAlPagoCalculado Haber(decimal descuento) => new(
        new DatosDelHaberEnEdicion { PrimerMes = new DateOnly(2026, 1, 1), ZonaAustral = true },
        new ResultadoDelHaberMensual(2_500_000.00m, 0m, 900_000.00m, 3_100_000.00m, descuento, 3_100_000.00m, []), null, null, null);

    [Fact]
    public void DelHaber_ConDescuentoDelMaximo_LoDice()
    {
        var parte = ResumenDelCaso.DelHaber(Haber(300_000.00m));

        Assert.Equal("El haber al pago del primer mes (01/2026) es $ 3.100.000,00, antes de obra social; el haber máximo descuenta $ 300.000,00. (Anexo {anexo}, Haber al pago del primer mes)", parte.Frases[0]);
        Assert.Equal(new ParametroDelResumen("Zona austral", "sí"), parte.Parametros[0]);
    }

    [Fact]
    public void DelHaber_SinDescuento_NoLoNombra()
    {
        Assert.DoesNotContain("haber máximo", ResumenDelCaso.DelHaber(Haber(0m)).Frases[0], StringComparison.Ordinal);
    }

    [Fact]
    public void DelReajuste_SinPromedio_DiceSinCalcular()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), null, 3_456_789.12m, []);

        Assert.Contains("sin calcular", ResumenDelCaso.DelReajuste(reajuste, "c", "t", "no").Frases[0], StringComparison.Ordinal);
    }

    [Fact]
    public void DelReajuste_IgualQueAnses_LoDice()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), new ResultadoDelPromedio(5m, null, [], [], []), 5m, []);

        Assert.Contains(": igual que con el índice de ANSES.", ResumenDelCaso.DelReajuste(reajuste, "c", "t", "no").Frases[0], StringComparison.Ordinal);
    }

    [Fact]
    public void DelReajuste_SinRehacerElRecorte_DiceQueFueElegido()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), new ResultadoDelPromedio(900m, null, [], [], []), null, []) { RecorteNoRehecho = true };

        Assert.Contains("Por elección del abogado, no se rehízo el recorte", ResumenDelCaso.DelReajuste(reajuste, "c", "t", "sí").Frases[0], StringComparison.Ordinal);
    }

    [Fact]
    public void DelReajuste_CasoMixto_NombraElPromedioDeAutonomosReajustado()
    {
        var promedio = new ResultadoDelPromedio(885m, null, [], [], []) { Autonomos = new ResultadoDeAutonomos(3_000m, 12, 250m, 12, 12) };
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), promedio, null, []) { PromedioDeAutonomosAnses = 300m };

        Assert.Contains("El promedio de autónomos, con el recorte de los meses simultáneos rehecho con la reajustada, es $ 250,00 ($ 50,00 menos que en la sección del promedio).",
            ResumenDelCaso.DelReajuste(reajuste, "c", "t", "sí").Frases[0], StringComparison.Ordinal);
    }

    [Fact]
    public void DelPromedio_ConTope_DiceElPromedioYLaDiferenciaConAnses()
    {
        var promedio = new ResultadoDelPromedio(3_456_789.21m, 3_456_789.12m, [], [], []);

        var parte = ResumenDelCaso.DelPromedio(promedio, "$ 3.823.372,95");

        Assert.Equal("El promedio de las 120 remuneraciones con el índice de ANSES es $ 3.456.789,21, $ 0,09 más que el del detalle de ANSES. (Anexo {anexo}, Mes por mes)", parte.Frases[0]);
        Assert.Equal(new ParametroDelResumen("Tope a la remuneración actualizada (promedio de ANSES)", "$ 3.823.372,95"), parte.Parametros[0]);
        Assert.Equal(CatalogoDeFichas.PromedioDeRemuneraciones.PuntosAValidar.Count + CatalogoDeFichas.ActualizacionDeRemuneraciones.PuntosAValidar.Count, parte.CriteriosAValidar);
    }

    [Fact]
    public void DelReajuste_MenorQueAnses_DiceCuantoMenosDa()
    {
        var reajuste = new ReajusteCalculado(new ResultadoDeReajuste([]), new ResultadoDelPromedio(3_300_000.00m, null, [], [], []), 3_456_789.12m, []);

        var parte = ResumenDelCaso.DelReajuste(reajuste, "ISBIC hasta 02/2009", "trunca", "no");

        Assert.Equal("Con los índices elegidos, el promedio reajustado es $ 3.300.000,00: $ 156.789,12 (4,54 %) menos que con el índice de ANSES. (Anexo {anexo}, Promedio reajustado)", parte.Frases[0]);
    }

    [Fact]
    public void DeLasDiferencias_ConIntereses_DiceElPrimerMesLaSumaYLosIntereses()
    {
        // Ficticio: percibido 3.000.000 y reclamado 3.400.000 en 01/2026, con solicitud el 20/01/2026.
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 3_000_000.00m, 3_400_000.00m, 3_000_000.00m)], CriterioDelHaberMaximo.NoAplicar)
        {
            SolicitudParaElProporcional = new DateOnly(2026, 1, 20),
            PorcentajeDeObraSocial = 0.06m,
        };
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.NoAplicar, Proporcional = true, PorcentajeDeObraSocial = 6m };
        var diferencias = new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 20), 3_800_000.00m, 855_000.00m, 1_710_000.00m, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));
        var (intereses, _) = InteresesDelReajuste.Calcular(diferencias, CargaDeTasasDeInteres.TasaPasivaBcra, new DateOnly(2026, 10, 31), CargaDeTasasDeInteres.DelPrograma());

        var parte = ResumenDelCaso.DeLasDiferencias(diferencias, intereses);

        Assert.Equal(3, parte.Frases.Count);
        Assert.Equal("El primer mes (01/2026), el haber reclamado es $ 3.400.000,00 y el percibido $ 3.000.000,00: diferencia de + $ 400.000,00. (Anexo {anexo}, Diferencias mes a mes)", parte.Frases[0]);
        Assert.StartsWith("Las diferencias de 01/2026 a 01/2026 suman + $ ", parte.Frases[1], StringComparison.Ordinal);
        Assert.StartsWith("Los intereses al 31/10/2026 son $ ", parte.Frases[2], StringComparison.Ordinal);
        Assert.Equal(["no aplicado", "proporcional, 11/30 (solicitud 20/01/2026)", "6 %", "Tasa pasiva promedio del BCRA (Com. 14290), al 31/10/2026"],
            parte.Parametros.Select(p => p.Valor));
        Assert.Equal([Reglas.DiferenciasDeHaberes, Reglas.InteresesDelRetroactivo], parte.Fichas);
    }

    [Fact]
    public void DeLasDiferencias_InteresesSinCalcular_LoDice()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 100m, 120m, 120m)], CriterioDelHaberMaximo.Aplicar);
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.Aplicar, Proporcional = false };
        var diferencias = new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 20), 1m, 1m, 1m, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));
        var intereses = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2026, 1, 20m)], new DateOnly(2026, 3, 31),
            new SerieDeTasaAcumulada("Ficticia", new Dictionary<DateOnly, decimal>())));

        Assert.Equal("Los intereses al 31/03/2026: sin calcular (falta al menos un valor de la serie). (Anexo {anexo}, Intereses mes a mes)",
            ResumenDelCaso.DeLasDiferencias(diferencias, intereses).Frases[^1]);
    }

    [Fact]
    public void DeLasDiferencias_SinIntereses_NoLosNombra()
    {
        var datos = new DatosDeDiferencias([new MesAComparar(2026, 1, 100m, 90m, 90m), new MesAComparar(2026, 2, 100m, 120m, 120m)], CriterioDelHaberMaximo.Aplicar);
        var elegido = new DatosDeLasDiferenciasEnEdicion { Criterio = CriterioDelHaberMaximo.Aplicar, Proporcional = false };
        var diferencias = new DiferenciasCalculadas(elegido, new DateOnly(2026, 1, 20), 1m, 1m, 1m, DiferenciasDeHaberes.Calcular(datos), null, ArmadoDelRetroactivo.Armar(new DatosDelRetroactivo(DiferenciasDeHaberes.Calcular(datos), null, null)));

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
