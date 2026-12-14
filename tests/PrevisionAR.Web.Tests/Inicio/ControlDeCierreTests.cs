using PrevisionAR.Web.Inicio;

namespace PrevisionAR.Web.Tests.Inicio;

/// <summary>ADR 0028, decisión 8: el programa se cierra solo tras 10 controles seguidos sin ninguna pestaña.</summary>
public class ControlDeCierreTests
{
    [Fact]
    public void Control_DiezSeguidosSinPestanas_Cierra()
    {
        var control = new ControlDeCierre();

        var resultados = Enumerable.Range(0, 10).Select(_ => control.Control()).ToList();

        Assert.All(resultados.Take(9), Assert.False);
        Assert.True(resultados[9]);
    }

    [Fact]
    public void Control_ConUnaPestanaConectada_NoCierraNunca()
    {
        var control = new ControlDeCierre(controlesSinPestanas: 2);
        control.Conectada();

        Assert.All(Enumerable.Range(0, 50).Select(_ => control.Control()), Assert.False);
    }

    [Fact]
    public void Control_ReconectaAntesDelUltimo_EmpiezaDeNuevo()
    {
        var control = new ControlDeCierre(controlesSinPestanas: 3);
        control.Control();
        control.Control();

        control.Conectada();
        control.Desconectada();

        Assert.False(control.Control());
        Assert.False(control.Control());
        Assert.True(control.Control());
    }

    [Fact]
    public void Control_DosPestanasYSeCierraUna_NoCierra()
    {
        var control = new ControlDeCierre(controlesSinPestanas: 1);
        control.Conectada();
        control.Conectada();

        control.Desconectada();

        Assert.False(control.Control());
    }

    [Fact]
    public void Desconectada_MasVecesQueConectada_NoQuedaNegativo()
    {
        var control = new ControlDeCierre(controlesSinPestanas: 1);
        control.Desconectada();
        control.Conectada();

        Assert.False(control.Control());
    }

    [Fact]
    public void Constructor_CeroControles_LanzaError()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ControlDeCierre(0));
    }
}
