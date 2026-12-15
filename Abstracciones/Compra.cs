namespace Abstracciones;

public sealed class VarianteCompra
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Marca { get; set; } = "";
    public string Producto { get; set; } = "";
    public string? Descripcion { get; set; }
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Stock { get; set; }
    public decimal Precio { get; set; }
    public decimal? PrecioAnterior { get; set; }
    public string? Categoria { get; set; }
    public bool Exclusivo { get; set; }
    public string TipoProducto { get; set; } = "SegundaMano";
    public string EstadoPrenda { get; set; } = "Sin especificar";
    public string? MarcaOriginal { get; set; }
    public string? EpocaEstilo { get; set; }
    public string? MedidasReales { get; set; }
    public string? DetallesEstado { get; set; }
    public string? ReferenciaCalce { get; set; }
    public bool EsPiezaUnica { get; set; }
    public string? Imagen { get; set; }
}

public sealed class ZonaEnvio
{
    public int ZonaId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal? Tarifa { get; set; }
}

public sealed class PedidoCreado
{
    public bool Repetido { get; set; }
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public DateTime VenceEn { get; set; }
    public decimal Descuento { get; set; }
}

public sealed class PedidoPublico
{
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public string NombreCliente { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Direccion { get; set; } = "";
    public decimal CostoEnvio { get; set; }
    public decimal Descuento { get; set; }
    public string Estado { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public DateTime VenceEn { get; set; }
    public string? NumeroGuia { get; set; }
    public DateTime? EnviadoEn { get; set; }
    public DateTime? EntregadoEn { get; set; }
}

public sealed class ResumenAdministrativo
{
    public int PagosPorVerificar { get; set; }
    public int PedidosPendientes { get; set; }
    public int PedidosPagados { get; set; }
    public int PedidosPorEnviar { get; set; }
    public int VariantesStockBajo { get; set; }
    public decimal VentasAprobadas { get; set; }
}

public sealed class VentaDiaria
{
    public decimal TotalWeb { get; set; }
    public DateTime Fecha { get; set; }
    public int Pedidos { get; set; }
    public decimal Total { get; set; }
}

public sealed class VarianteStockBajo
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Stock { get; set; }
    public int StockMinimo { get; set; }
}

public sealed class PedidoEnvio
{
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public string NombreCliente { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string? NumeroGuia { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime? EnviadoEn { get; set; }
}

public sealed class ItemPedidoPublico
{
    public string Producto { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}

public sealed class PedidoPagoPendiente
{
    public int PedidoId { get; set; }
    public string NombreCliente { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public decimal Total { get; set; }
    public string Estado { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public DateTime VenceEn { get; set; }
}

public sealed class PedidoAdministrativo
{
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public string NombreCliente { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Direccion { get; set; } = "";
    public decimal Total { get; set; }
    public string Estado { get; set; } = "";
    public string Articulos { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public DateTime VenceEn { get; set; }
    public string? NumeroGuia { get; set; }
    public DateTime? EnviadoEn { get; set; }
}

public sealed class AlertaOperativa
{
    public int PedidoId { get; set; }
    public string Tipo { get; set; } = "";
    public string NombreCliente { get; set; } = "";
    public string Estado { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public DateTime? VenceEn { get; set; }
}

public sealed class ProductoMasVendido
{
    public string Producto { get; set; } = "";
    public string Marca { get; set; } = "";
    public int Unidades { get; set; }
    public decimal Total { get; set; }
}

public sealed class ReporteVentasResultado
{
    public decimal TotalPrendas { get; set; }
    public int Transacciones { get; set; }
    public int UnidadesVendidas { get; set; }
    public IReadOnlyList<VentaDiaria> VentasDiarias { get; set; } = [];
    public IReadOnlyList<ProductoMasVendido> ProductosMasVendidos { get; set; } = [];
    public IReadOnlyList<ProductoMasVendido> ProductosMenosVendidos { get; set; } = [];
}

public sealed record ReglasCupon(DateTime? ValidoHasta, int? LimiteUsos, int? LimitePorCliente,
    bool PrimeraCompra, int? DestinatarioId);

public sealed class CuponDescuento
{
    public bool EsCanje { get; set; }
    public DateTime? ValidoHasta { get; set; }
    public int? LimiteUsos { get; set; }
    public int? LimitePorCliente { get; set; }
    public bool PrimeraCompra { get; set; }
    public bool Personalizado { get; set; }
    public int? DestinatarioId { get; set; }
    public long Usos { get; set; }
    public int CuponId { get; set; }
    public string Codigo { get; set; } = "";
    public string Tipo { get; set; } = "";
    public decimal Valor { get; set; }
    public bool Activo { get; set; }
    public DateTime CreadoEnUtc { get; set; }
}

public sealed record Cotizacion(decimal Subtotal, decimal Descuento, decimal Envio)
{
    public decimal Total => Subtotal - Descuento + Envio;
}

public interface ICompraDA
{
    Task<CuponDescuento?> BuscarCuponActivoAsync(string codigo, int? usuarioId);
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<IEnumerable<CuponDescuento>> ListarCuponesAsync();
    Task<bool> GuardarReglasAsync(int cuponId, ReglasCupon reglas);
    Task<bool> CrearCuponAsync(CuponDescuento cupon);
    Task<bool> ActualizarCuponAsync(CuponDescuento cupon);
    Task<bool> CambiarEstadoCuponAsync(int cuponId, bool activo);
    Task<Guid?> BuscarConfirmacionAsync(Guid intentoId, int? usuarioId);
    Task<PedidoCreado> CrearPedidoAsync(Guid intentoId, int? usuarioId, string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, string? codigoCupon, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
    Task<IEnumerable<PedidoPagoPendiente>> ListarPagosPendientesAsync();
    Task AprobarPagoAsync(int pedidoId, int administradorId);
    Task RechazarPedidoAsync(int pedidoId);
    Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync();
    Task RegistrarEnvioAsync(int pedidoId, string numeroGuia);
    Task MarcarEntregadoAsync(int pedidoId);
    Task<ResumenAdministrativo> ObtenerResumenAdministrativoAsync();
    Task<IEnumerable<VentaDiaria>> ListarVentasDiariasAsync(int dias);
    Task<IEnumerable<VarianteStockBajo>> ListarVariantesStockBajoAsync(int limite);
    Task<(IEnumerable<PedidoAdministrativo> Pedidos, int Total)> ListarPedidosAdministrativosAsync(string? estado, string? metodoEntrega, DateTime? desde, DateTime? hasta, string? busqueda, int pagina, int cantidadPorPagina);
    Task<ReporteVentasResultado> ObtenerReporteVentasAsync(DateTime desde, DateTime hasta, int? marcaId);
    Task<IEnumerable<AlertaOperativa>> ListarAlertasOperativasAsync();
}

public interface ICompraBL
{
    Task<Cotizacion> CotizarAsync(IReadOnlyDictionary<int, int> carrito, string metodo, int zonaId, string? codigo, int? usuarioId = null);
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<IEnumerable<CuponDescuento>> ListarCuponesAsync();
    Task<bool> GuardarReglasAsync(int cuponId, ReglasCupon reglas);
    Task<bool> CrearCuponAsync(CuponDescuento cupon);
    Task<bool> ActualizarCuponAsync(CuponDescuento cupon);
    Task<bool> CambiarEstadoCuponAsync(int cuponId, bool activo);
    Task<Guid?> BuscarConfirmacionAsync(Guid intentoId, int? usuarioId);
    Task<PedidoCreado> CrearPedidoAsync(Guid intentoId, int? usuarioId, string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, string? codigoCupon, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
    Task<IEnumerable<PedidoPagoPendiente>> ListarPagosPendientesAsync();
    Task AprobarPagoAsync(int pedidoId, int administradorId);
    Task RechazarPedidoAsync(int pedidoId);
    Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync();
    Task RegistrarEnvioAsync(int pedidoId, string numeroGuia);
    Task MarcarEntregadoAsync(int pedidoId);
    Task<ResumenAdministrativo> ObtenerResumenAdministrativoAsync();
    Task<IEnumerable<VentaDiaria>> ListarVentasDiariasAsync(int dias);
    Task<IEnumerable<VarianteStockBajo>> ListarVariantesStockBajoAsync(int limite);
    Task<(IEnumerable<PedidoAdministrativo> Pedidos, int Total)> ListarPedidosAdministrativosAsync(string? estado, string? metodoEntrega, DateTime? desde, DateTime? hasta, string? busqueda, int pagina, int cantidadPorPagina);
    Task<ReporteVentasResultado> ObtenerReporteVentasAsync(DateTime desde, DateTime hasta, int? marcaId);
    Task<IEnumerable<AlertaOperativa>> ListarAlertasOperativasAsync();
}
