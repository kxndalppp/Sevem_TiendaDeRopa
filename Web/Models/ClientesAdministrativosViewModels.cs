using Abstracciones;

namespace Web.Models;

public sealed class ClientesAdministrativosIndexViewModel
{
    public IReadOnlyList<ClienteAdministrativo> Clientes { get; init; } = [];
    public string? Busqueda { get; init; }
    public string? Segmento { get; init; }
    public int Pagina { get; init; } = 1;
    public int TotalPaginas { get; init; } = 1;
    public int TotalClientes { get; init; }
    public int ClientesNuevos { get; init; }
    public int ClientesFrecuentes { get; init; }
    public int ClientesInactivos { get; init; }
}

public sealed class ClienteAdministrativoDetalleViewModel
{
    public CuentaCliente Cliente { get; init; } = new();
    public IReadOnlyList<PedidoClienteAdministrativo> Pedidos { get; init; } = [];
    public decimal Gastado { get; init; }
}
