using Abstracciones;

namespace Web.Models;

public sealed class CarritoViewModel
{
    public IReadOnlyList<ItemCarritoViewModel> Items { get; set; } = [];
    public decimal Subtotal { get; set; }
}

public sealed class ConfirmacionPedidoViewModel
{
    public PedidoPublico Pedido { get; set; } = new();
    public IReadOnlyList<ItemPedidoPublico> Items { get; set; } = [];
    public decimal Subtotal { get; set; }
}

public sealed class ProductoCompraViewModel
{
    public VarianteCompra Producto { get; set; } = new();
    public IReadOnlyList<string> Imagenes { get; set; } = [];
    public IReadOnlyList<VarianteCompra> Variantes { get; set; } = [];
    public IReadOnlyList<ProductoCatalogo> ProductosRelacionados { get; set; } = [];
    public IReadOnlySet<int> FavoritosIds { get; set; } = new HashSet<int>();
    public bool EsFavorito { get; set; }
    public string? GuiaTallas { get; set; }
    public CalificacionProducto Calificacion { get; set; } = new();
}
