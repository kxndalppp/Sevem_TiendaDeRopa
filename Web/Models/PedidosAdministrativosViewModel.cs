using Abstracciones;

namespace Web.Models;

public sealed class PedidosAdministrativosViewModel
{
    public IReadOnlyList<PedidoAdministrativo> Pedidos { get; init; } = [];
    public string? Estado { get; init; }
    public string? MetodoEntrega { get; init; }
    public DateTime? Desde { get; init; }
    public DateTime? Hasta { get; init; }
    public string? Busqueda { get; init; }
    public int Pagina { get; init; }
    public int TotalPaginas { get; init; }
    public int TotalPedidos { get; init; }
}
