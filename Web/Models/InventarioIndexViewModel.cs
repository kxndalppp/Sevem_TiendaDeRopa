using Abstracciones;

namespace Web.Models;

public sealed class InventarioIndexViewModel
{
    public IReadOnlyList<ProductoInventario> Productos { get; init; } = [];
    public IReadOnlyList<OpcionInventario> Marcas { get; init; } = [];
    public int? MarcaId { get; init; }
    public string? Estado { get; init; }
    public string? Busqueda { get; init; }
}
