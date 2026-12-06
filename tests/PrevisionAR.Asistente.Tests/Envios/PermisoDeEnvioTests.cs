using PrevisionAR.Asistente.Envios;
using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Asistente.Tests.Envios;

/// <summary>ADR 0019, decisión 4: el permiso vale para ese destino y esos pedidos exactos.</summary>
public class PermisoDeEnvioTests
{
    private static readonly Uri Destino = new("https://nube.example.com/v1");

    private static PedidoAlModelo Pedido(params byte[] imagen) => new(
        "Instrucciones", [new MensajeAlModelo(RolDelMensaje.Abogado, "Transcriba") { Imagenes = [new ImagenDelMensaje("image/png", imagen)] }], "transcripcion-1", 100);

    [Fact]
    public void Huella_MismoPedido_MismaHuella()
    {
        Assert.Equal(HuellaDelPedido.De(Pedido(1, 2, 3)), HuellaDelPedido.De(Pedido(1, 2, 3)));
    }

    [Fact]
    public void Huella_UnByteDistinto_OtraHuella()
    {
        Assert.NotEqual(HuellaDelPedido.De(Pedido(1, 2, 3)), HuellaDelPedido.De(Pedido(1, 2, 4)));
    }

    [Fact]
    public void Huella_OtrasInstrucciones_OtraHuella()
    {
        Assert.NotEqual(HuellaDelPedido.De(Pedido(1)), HuellaDelPedido.De(Pedido(1) with { Instrucciones = "Otra" }));
    }

    [Fact]
    public void Cubre_PedidoYDestinoDelPermiso_Verdadero()
    {
        var permiso = PermisoDeEnvio.Conceder(Destino, [Pedido(1), Pedido(2)]);

        Assert.True(permiso.Cubre(new Uri("https://nube.example.com/v1"), Pedido(2)));
        Assert.Equal(2, permiso.CantidadDePedidos);
    }

    [Fact]
    public void Cubre_OtroPedido_Falso()
    {
        Assert.False(PermisoDeEnvio.Conceder(Destino, [Pedido(1)]).Cubre(Destino, Pedido(9)));
    }

    [Fact]
    public void Cubre_OtroDestino_Falso()
    {
        Assert.False(PermisoDeEnvio.Conceder(Destino, [Pedido(1)]).Cubre(new Uri("https://otra.example.com/v1"), Pedido(1)));
    }

    [Fact]
    public void Conceder_SinPedidos_Lanza()
    {
        Assert.Throws<ArgumentException>(() => PermisoDeEnvio.Conceder(Destino, []));
    }
}
