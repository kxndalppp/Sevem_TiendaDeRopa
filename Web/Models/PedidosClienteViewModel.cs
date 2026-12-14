using Abstracciones;

namespace Web.Models;

public sealed class PedidosClienteViewModel
{
    public IReadOnlyList<PedidoCuentaCliente> Pedidos { get; init; } = [];
}
