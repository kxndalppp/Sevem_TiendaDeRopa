namespace Abstracciones;

public sealed class VarianteCompra
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Marca { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Stock { get; set; }
    public decimal Precio { get; set; }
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
    public int PedidoId { get; set; }
    public Guid Codigo { get; set; }
    public DateTime VenceEn { get; set; }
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
    public string Estado { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public DateTime VenceEn { get; set; }
    public bool TieneComprobante { get; set; }
    public string? NumeroGuia { get; set; }
    public DateTime? EnviadoEn { get; set; }
    public DateTime? EntregadoEn { get; set; }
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

public sealed class ComprobanteRevision
{
    public int ComprobanteId { get; set; }
    public int PedidoId { get; set; }
    public string NombreCliente { get; set; } = "";
    public string Referencia { get; set; } = "";
    public string Archivo { get; set; } = "";
    public string MetodoEntrega { get; set; } = "";
    public decimal Total { get; set; }
    public DateTime SubidoEn { get; set; }
}

public interface ICompraDA
{
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task RegistrarComprobanteAsync(Guid codigo, string referencia, string archivo);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
    Task<IEnumerable<ComprobanteRevision>> ListarComprobantesPendientesAsync();
    Task<ComprobanteRevision?> ObtenerComprobanteAsync(int comprobanteId);
    Task AprobarComprobanteAsync(int pedidoId, int administradorId);
    Task RechazarComprobanteAsync(int pedidoId);
    Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync();
    Task RegistrarEnvioAsync(int pedidoId, string numeroGuia);
    Task MarcarEntregadoAsync(int pedidoId);
}

public interface ICompraBL
{
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task RegistrarComprobanteAsync(Guid codigo, string referencia, string archivo);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
    Task<IEnumerable<ComprobanteRevision>> ListarComprobantesPendientesAsync();
    Task<ComprobanteRevision?> ObtenerComprobanteAsync(int comprobanteId);
    Task AprobarComprobanteAsync(int pedidoId, int administradorId);
    Task RechazarComprobanteAsync(int pedidoId);
    Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync();
    Task RegistrarEnvioAsync(int pedidoId, string numeroGuia);
    Task MarcarEntregadoAsync(int pedidoId);
}
