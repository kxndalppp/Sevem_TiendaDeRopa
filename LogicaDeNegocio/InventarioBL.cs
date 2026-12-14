using Abstracciones;

namespace LogicaDeNegocio;

public sealed class InventarioBL(IInventarioDA datos, CacheNavegacion cache) : IInventarioBL
{
    public Task<IEnumerable<ExistenciaInventario>> ListarExistenciasAsync(int? marcaId) => datos.ListarExistenciasAsync(marcaId);
    public Task<IEnumerable<ProductoInventario>> ListarProductosAsync(int? marcaId, string? estado, string? busqueda) => datos.ListarProductosAsync(marcaId, estado, busqueda);
    public Task<ProductoInventario?> ObtenerProductoAsync(int productoId) => datos.ObtenerProductoAsync(productoId);
    public Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId) => datos.ListarImagenesProductoAsync(productoId);
    public Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina) => datos.ListarMovimientosAsync(pagina, cantidadPorPagina);
    public Task<int> ContarMovimientosAsync() => datos.ContarMovimientosAsync();
    public Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId) => datos.ListarVariantesAsync(productoId);
    public Task<VarianteParaVenta?> BuscarVarianteAsync(int varianteId) => datos.BuscarVarianteAsync(varianteId);
    public Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync() => datos.ListarVariantesParaVentaAsync();
    public Task<bool> RegistrarVentaPresencialAsync(Guid intentoId, int vendedorId, string metodoPago, IEnumerable<ItemVentaInventario> items) => datos.RegistrarVentaPresencialAsync(intentoId, vendedorId, metodoPago, items);
    public Task<CierreCaja?> ObtenerCierreCajaAsync(DateTime fechaCaja) => datos.ObtenerCierreCajaAsync(fechaCaja);
    public Task<TotalesCaja> ObtenerTotalesCajaAsync(DateTime desdeUtc, DateTime hastaUtc) => datos.ObtenerTotalesCajaAsync(desdeUtc, hastaUtc);
    public Task<CierreCaja> CerrarCajaAsync(DateTime fechaCaja, DateTime desdeUtc, DateTime hastaUtc, decimal fondoInicial, decimal efectivoContado, decimal sinpeContado) => datos.CerrarCajaAsync(fechaCaja, desdeUtc, hastaUtc, fondoInicial, efectivoContado, sinpeContado);
    public Task<bool> RegistrarMovimientoCajaAsync(DateTime fechaCaja, string tipo, string descripcion, decimal monto) => datos.RegistrarMovimientoCajaAsync(fechaCaja, tipo, descripcion, monto);
    public Task<IEnumerable<MovimientoCaja>> ListarMovimientosCajaAsync(DateTime fechaCaja) => datos.ListarMovimientosCajaAsync(fechaCaja);
    public Task<IEnumerable<OpcionInventario>> ListarMarcasAsync() => cache.MarcasAsync(datos.ListarMarcasAsync);
    public Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync() => cache.CategoriasAsync(datos.ListarCategoriasAsync);
    public async Task<bool> AgregarCategoriaAsync(string nombre)
    {
        var agregada = await datos.AgregarCategoriaAsync(nombre);
        if (agregada) await cache.InvalidarCategoriasAsync();
        return agregada;
    }
    public Task<int> GuardarProductoAsync(ProductoInventario producto) => datos.GuardarProductoAsync(producto);
    public Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock) => datos.AgregarVarianteAsync(productoId, talla, color, stock);
    public Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock, int stockMinimo) => datos.AjustarStockAsync(productoId, varianteId, stock, stockMinimo);
    public Task<bool> DesactivarProductoAsync(int productoId) => datos.DesactivarProductoAsync(productoId);
    public Task<bool> ReactivarProductoAsync(int productoId) => datos.ReactivarProductoAsync(productoId);
    public Task<int> DuplicarProductoAsync(int productoId) => datos.DuplicarProductoAsync(productoId);
}
