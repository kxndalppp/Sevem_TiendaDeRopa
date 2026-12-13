namespace Abstracciones;

public sealed class ProductoInventario
{
    public int ProductoId { get; set; }
    public int MarcaId { get; set; }
    public string Marca { get; set; } = "";
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public bool Activo { get; set; }
    public bool Publicado { get; set; }
    public bool Destacado { get; set; }
    public string? Imagen { get; set; }
    public string? Imagenes { get; set; }
    public int Stock { get; set; }
    public int CantidadVariantes { get; set; }
}

public sealed class VarianteInventario
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Stock { get; set; }
}

public sealed class VarianteParaVenta
{
    public int VarianteId { get; set; }
    public string Marca { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public decimal Precio { get; set; }
    public int Stock { get; set; }
}

public sealed class ItemVentaInventario
{
    public int VarianteId { get; set; }
    public int Cantidad { get; set; }
}

public sealed class OpcionInventario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public interface IInventarioDA
{
    Task<IEnumerable<ProductoInventario>> ListarProductosAsync(int? marcaId, string? estado, string? busqueda);
    Task<ProductoInventario?> ObtenerProductoAsync(int productoId);
    Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId);
    Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina);
    Task<int> ContarMovimientosAsync();
    Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId);
    Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync();
    Task RegistrarVentaPresencialAsync(string metodoPago, IEnumerable<ItemVentaInventario> items);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync();
    Task<bool> AgregarCategoriaAsync(string nombre);
    Task<int> GuardarProductoAsync(ProductoInventario producto);
    Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock);
    Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock);
    Task<bool> DesactivarProductoAsync(int productoId);
    Task<bool> ReactivarProductoAsync(int productoId);
    Task<int> DuplicarProductoAsync(int productoId);
}

public interface IInventarioBL
{
    Task<IEnumerable<ProductoInventario>> ListarProductosAsync(int? marcaId, string? estado, string? busqueda);
    Task<ProductoInventario?> ObtenerProductoAsync(int productoId);
    Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId);
    Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina);
    Task<int> ContarMovimientosAsync();
    Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId);
    Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync();
    Task RegistrarVentaPresencialAsync(string metodoPago, IEnumerable<ItemVentaInventario> items);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync();
    Task<bool> AgregarCategoriaAsync(string nombre);
    Task<int> GuardarProductoAsync(ProductoInventario producto);
    Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock);
    Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock);
    Task<bool> DesactivarProductoAsync(int productoId);
    Task<bool> ReactivarProductoAsync(int productoId);
    Task<int> DuplicarProductoAsync(int productoId);
}
