using System.Globalization;
using PrevisionAR.Motor.Avisos;
using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.Requisitos;

namespace PrevisionAR.Motor.Tests.Avisos;

/// <summary>
/// Tests de la ficha R008 (docs/normativa/R008-aviso-regimen-diferencial-o-especial.md).
/// Los casos se numeran igual que en la ficha. Fecha de cálculo 01/01/2026. Datos ficticios.
/// </summary>
public class AvisoDeRegimenDiferencialTests
{
    private static readonly DateOnly FechaDeCalculo = new(2026, 1, 1);

    private static ResultadoRequisitosPbu Pbu(Sexo sexo, string nacimiento, string desde, string hasta) =>
        RequisitosPbu.Verificar(
            new Persona(DateOnly.Parse(nacimiento, CultureInfo.InvariantCulture), sexo),
            new HistoriaLaboral(new PeriodoDeServicio(
                "Empresa (ficticia)", DateOnly.Parse(desde, CultureInfo.InvariantCulture), DateOnly.Parse(hasta, CultureInfo.InvariantCulture),
                TipoDeServicio.RelacionDeDependencia, OrigenDelServicio.ConAportes)),
            FechaDeCalculo);

    // Caso 1 — Criterios 1 y 6.
    [Fact]
    public void Evaluar_ActividadIndicadaYConDerecho_AvisaSinCambiarR002()
    {
        var pbu = Pbu(Sexo.Hombre, "1960-03-15", "1990-01-01", "2019-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: true, pbu);

        Assert.True(pbu.TieneDerecho);
        Assert.True(aviso.Avisa);
        Assert.Equal(MotivoDelAviso.ActividadIndicada, aviso.Motivo);
    }

    // Caso 2 — Criterio 2.
    [Fact]
    public void Evaluar_SinActividadYConDerecho_NoAvisa()
    {
        var pbu = Pbu(Sexo.Hombre, "1960-03-15", "1990-01-01", "2019-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: false, pbu);

        Assert.False(aviso.Avisa);
        Assert.Null(aviso.Texto);
        Assert.Empty(aviso.Regimenes);
    }

    // Caso 3 — Criterio 3.
    [Fact]
    public void Evaluar_SinActividadFaltaEdadY56Anios_Avisa()
    {
        var pbu = Pbu(Sexo.Hombre, "1970-01-01", "2001-01-01", "2025-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: false, pbu);

        Assert.False(pbu.TieneDerecho);
        Assert.Equal(300, pbu.ServiciosAcreditadosMeses);
        Assert.Equal(MotivoDelAviso.NoCumpleRegimenGeneral, aviso.Motivo);
    }

    // Caso 4 — Criterio 3 (faltan servicios, aun compensando).
    [Fact]
    public void Evaluar_SinActividadFaltanServiciosY62Anios_Avisa()
    {
        var pbu = Pbu(Sexo.Mujer, "1964-01-01", "2001-01-01", "2025-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: false, pbu);

        Assert.True(pbu.CumpleEdad);
        Assert.Equal(12, pbu.MesesCompensados);
        Assert.False(pbu.TieneDerecho);
        Assert.Equal(MotivoDelAviso.NoCumpleRegimenGeneral, aviso.Motivo);
    }

    // Caso 5 — Criterio 5.
    [Fact]
    public void Evaluar_CumpleLos50ElDiaDeCalculo_Avisa()
    {
        var pbu = Pbu(Sexo.Mujer, "1976-01-01", "2006-01-01", "2025-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: false, pbu);

        Assert.Equal(AvisoDeRegimenDiferencial.EdadMinimaParaAvisarMeses, pbu.EdadCumplidaMeses);
        Assert.True(aviso.Avisa);
    }

    // Caso 6 — Criterio 4 (50 años: A VALIDAR, pregunta R008-3).
    [Fact]
    public void Evaluar_SinActividadY49AniosY11Meses_NoAvisa()
    {
        var pbu = Pbu(Sexo.Mujer, "1976-01-02", "2006-01-01", "2025-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: false, pbu);

        Assert.Equal((49 * 12) + 11, pbu.EdadCumplidaMeses);
        Assert.False(aviso.Avisa);
    }

    // Caso 7 — Criterios 1 y 6.
    [Fact]
    public void Evaluar_ActividadIndicadaSinDerechoYMenorDe50_AvisaYR002SigueSinDerecho()
    {
        var pbu = Pbu(Sexo.Mujer, "1976-01-02", "2006-01-01", "2025-12-31");

        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada: true, pbu);

        Assert.False(pbu.TieneDerecho);
        Assert.Equal(MotivoDelAviso.ActividadIndicada, aviso.Motivo);
    }

    // Criterio 7.
    [Fact]
    public void Evaluar_ConAviso_DiceQueNoCalculaYMuestraLaListaConNormas()
    {
        var aviso = AvisoDeRegimenDiferencial.Evaluar(true, Pbu(Sexo.Hombre, "1960-03-15", "1990-01-01", "2019-12-31"));

        Assert.Contains("no lo calcula", aviso.Texto, StringComparison.Ordinal);
        Assert.Contains("certificación de servicios", aviso.Texto, StringComparison.Ordinal);
        Assert.Contains("no es completa", AvisoDeRegimenDiferencial.AclaracionDeLaLista, StringComparison.Ordinal);
        Assert.NotEmpty(aviso.Regimenes);
        Assert.All(aviso.Regimenes, r => Assert.Matches(@"(Ley|Decreto) \d", r.Norma));
    }

    // Criterio 8.
    [Fact]
    public void Evaluar_CualquierCaso_IndicaLaReglaYElMotivo()
    {
        var porActividad = AvisoDeRegimenDiferencial.Evaluar(true, Pbu(Sexo.Hombre, "1960-03-15", "1990-01-01", "2019-12-31"));
        var porEdad = AvisoDeRegimenDiferencial.Evaluar(false, Pbu(Sexo.Hombre, "1970-01-01", "2001-01-01", "2025-12-31"));

        Assert.Equal("R008", porActividad.Regla);
        Assert.Equal("R008", porEdad.Regla);
        Assert.Contains("actividad", porActividad.Explicacion, StringComparison.Ordinal);
        Assert.Contains("50 años", porEdad.Explicacion, StringComparison.Ordinal);
    }

    // Criterio 6.
    [Theory]
    [InlineData(true, "1960-03-15", "1990-01-01", "2019-12-31")]
    [InlineData(false, "1970-01-01", "2001-01-01", "2025-12-31")]
    public void Evaluar_ConAviso_NoDiceQueTieneDerechoPorOtroRegimen(bool actividadIndicada, string nacimiento, string desde, string hasta)
    {
        var aviso = AvisoDeRegimenDiferencial.Evaluar(actividadIndicada, Pbu(Sexo.Hombre, nacimiento, desde, hasta));

        Assert.True(aviso.Avisa);
        Assert.DoesNotContain("tiene derecho", aviso.Texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tiene derecho", aviso.Explicacion, StringComparison.OrdinalIgnoreCase);
    }
}
