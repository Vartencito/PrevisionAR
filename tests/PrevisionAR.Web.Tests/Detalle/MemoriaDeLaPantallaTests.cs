using PrevisionAR.Web.Detalle;

namespace PrevisionAR.Web.Tests.Detalle;

public class MemoriaDeLaPantallaTests
{
    private sealed record EstadoA(int Valor);

    private sealed record EstadoB(string Texto);

    [Fact]
    public void Recuperar_SinNadaGuardado_DevuelveNull()
    {
        Assert.Null(new MemoriaDeLaPantalla().Recuperar<EstadoA>());
    }

    [Fact]
    public void Recuperar_ConDosTipos_DevuelveCadaUnoSinMezclarlos()
    {
        var memoria = new MemoriaDeLaPantalla();
        var a = new EstadoA(1);
        memoria.Guardar(a);
        memoria.Guardar(new EstadoB("x"));

        Assert.Same(a, memoria.Recuperar<EstadoA>());
        Assert.Equal("x", memoria.Recuperar<EstadoB>()!.Texto);
    }

    [Fact]
    public void Guardar_DosVeces_QuedaElUltimo()
    {
        var memoria = new MemoriaDeLaPantalla();
        memoria.Guardar(new EstadoA(1));
        memoria.Guardar(new EstadoA(2));

        Assert.Equal(2, memoria.Recuperar<EstadoA>()!.Valor);
    }

    [Fact]
    public void Vaciar_ConEstados_LosOlvida()
    {
        var memoria = new MemoriaDeLaPantalla();
        memoria.Guardar(new EstadoA(1));

        memoria.Vaciar();

        Assert.Null(memoria.Recuperar<EstadoA>());
    }
}
