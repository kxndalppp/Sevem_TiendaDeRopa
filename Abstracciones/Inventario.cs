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
    public decimal? PrecioAnterior { get; set; }
    public bool Exclusivo { get; set; }
    public string TipoProducto { get; set; } = "SegundaMano";
    public string EstadoPrenda { get; set; } = "Sin especificar";
    public string? MarcaOriginal { get; set; }
    public string? EpocaEstilo { get; set; }
    public string? MedidasReales { get; set; }
    public string? DetallesEstado { get; set; }
    public string? ReferenciaCalce { get; set; }
    public bool EsPiezaUnica { get; set; }
    public bool Activo { get; set; }
    public bool Publicado { get; set; }
    public bool Destacado { get; set; }
    public string? Imagen { get; set; }
    public string? Imagenes { get; set; }
    public int Stock { get; set; }
    public int CantidadVariantes { get; set; }
}

public sealed record ExistenciaInventario(string Producto, string Marca, string Talla, string Color, int Stock, int StockMinimo);

public sealed class VarianteInventario
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Stock { get; set; }
    public int StockMinimo { get; set; }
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

public sealed class CierreCaja
{
    public DateTime FechaCaja { get; set; }
    public decimal FondoInicial { get; set; }
    public decimal IngresosExtra { get; set; }
    public decimal Egresos { get; set; }
    public int VentasEfectivo { get; set;}
    public int VentasSinpe { get; set; }
    public decimal EfectivoEsperado { get; set; }
    public decimal SinpeEsperado { get; set; }
    public decimal EfectivoContado { get; set; }
    public decimal SinpeContado { get; set; }
    public DateTime? CerradoEnUtc { get; set; }
}

public sealed class TotalesCaja
{
    public decimal IngresosExtra { get; set; }
    public decimal Egresos { get; set; }
    public int VentasEfectivo { get; set;}
    public int VentasSinpe { get; set; }
    public decimal EfectivoEsperado { get; set; }
    public decimal SinpeEsperado { get; set; }
}

public sealed class OpcionInventario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public sealed class MovimientoCaja
{
    public long MovimientoCajaId { get; set; }
    public DateTime FechaCaja { get; set; }
    public string Tipo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal Monto { get; set; }
    public DateTime CreadoEnUtc { get; set; }
}

public interface IInventarioDA
{
    Task<IEnumerable<ProductoInventario>> ListarProductosAsync(int? marcaId, string? estado, string? busqueda);
    Task<ProductoInventario?> ObtenerProductoAsync(int productoId);
    Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId);
    Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina);
    Task<int> ContarMovimientosAsync();
    Task<IEnumerable<ExistenciaInventario>> ListarExistenciasAsync(int? marcaId);
    Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId);
    Task<VarianteParaVenta?> BuscarVarianteAsync(int varianteId);
    Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync();
    Task<bool> RegistrarVentaPresencialAsync(Guid intentoId, int vendedorId, string metodoPago, IEnumerable<ItemVentaInventario> items);
    Task<CierreCaja?> ObtenerCierreCajaAsync(DateTime fechaCaja);
    Task<TotalesCaja> ObtenerTotalesCajaAsync(DateTime desdeUtc, DateTime hastaUtc);
    Task<CierreCaja> CerrarCajaAsync(DateTime fechaCaja, DateTime desdeUtc, DateTime hastaUtc, decimal fondoInicial, decimal efectivoContado, decimal sinpeContado);
    Task<bool> RegistrarMovimientoCajaAsync(DateTime fechaCaja, string tipo, string descripcion, decimal monto);
    Task<IEnumerable<MovimientoCaja>> ListarMovimientosCajaAsync(DateTime fechaCaja);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync();
    Task<bool> AgregarCategoriaAsync(string nombre);
    Task<int> GuardarProductoAsync(ProductoInventario producto);
    Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock);
    Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock, int stockMinimo);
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
    Task<IEnumerable<ExistenciaInventario>> ListarExistenciasAsync(int? marcaId);
    Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId);
    Task<VarianteParaVenta?> BuscarVarianteAsync(int varianteId);
    Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync();
    Task<bool> RegistrarVentaPresencialAsync(Guid intentoId, int vendedorId, string metodoPago, IEnumerable<ItemVentaInventario> items);
    Task<CierreCaja?> ObtenerCierreCajaAsync(DateTime fechaCaja);
    Task<TotalesCaja> ObtenerTotalesCajaAsync(DateTime desdeUtc, DateTime hastaUtc);
    Task<CierreCaja> CerrarCajaAsync(DateTime fechaCaja, DateTime desdeUtc, DateTime hastaUtc, decimal fondoInicial, decimal efectivoContado, decimal sinpeContado);
    Task<bool> RegistrarMovimientoCajaAsync(DateTime fechaCaja, string tipo, string descripcion, decimal monto);
    Task<IEnumerable<MovimientoCaja>> ListarMovimientosCajaAsync(DateTime fechaCaja);
    Task<IEnumerable<OpcionInventario>> ListarMarcasAsync();
    Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync();
    Task<bool> AgregarCategoriaAsync(string nombre);
    Task<int> GuardarProductoAsync(ProductoInventario producto);
    Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock);
    Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock, int stockMinimo);
    Task<bool> DesactivarProductoAsync(int productoId);
    Task<bool> ReactivarProductoAsync(int productoId);
    Task<int> DuplicarProductoAsync(int productoId);
}
