using Abstracciones;

namespace Web.Models;

public sealed record VariantesViewModel(ProductoInventario Producto, IEnumerable<VarianteInventario> Variantes);

public sealed class InventarioIndexViewModel
{
    public IReadOnlyList<ProductoInventario> Productos { get; init; } = [];
    public IReadOnlyList<OpcionInventario> Marcas { get; init; } = [];
    public IEnumerable<OpcionInventario> Categorias { get; init; } = [];
    public int? MarcaId { get; init; }
    public string? Estado { get; init; }
    public string? Busqueda { get; init; }
}
