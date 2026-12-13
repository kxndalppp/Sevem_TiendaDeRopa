using Abstracciones;

namespace LogicaDeNegocio;

public sealed class InventarioBL(IInventarioDA datos) : IInventarioBL
{
    public Task<IEnumerable<ProductoInventario>> ListarProductosAsync() => datos.ListarProductosAsync();
    public Task<ProductoInventario?> ObtenerProductoAsync(int productoId) => datos.ObtenerProductoAsync(productoId);
    public Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina) => datos.ListarMovimientosAsync(pagina, cantidadPorPagina);
    public Task<int> ContarMovimientosAsync() => datos.ContarMovimientosAsync();
    public Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId) => datos.ListarVariantesAsync(productoId);
    public Task<IEnumerable<OpcionInventario>> ListarMarcasAsync() => datos.ListarMarcasAsync();
    public Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync() => datos.ListarCategoriasAsync();
    public Task<bool> AgregarCategoriaAsync(string nombre) => datos.AgregarCategoriaAsync(nombre);
    public Task<int> GuardarProductoAsync(ProductoInventario producto) => datos.GuardarProductoAsync(producto);
    public Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock) => datos.AgregarVarianteAsync(productoId, talla, color, stock);
    public Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock) => datos.AjustarStockAsync(productoId, varianteId, stock);
    public Task<bool> DesactivarProductoAsync(int productoId) => datos.DesactivarProductoAsync(productoId);
}
