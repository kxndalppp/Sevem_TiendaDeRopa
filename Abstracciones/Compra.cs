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

public interface ICompraDA
{
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
}

public interface ICompraBL
{
    Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId);
    Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds);
    Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync();
    Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync();
    Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa);
    Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items);
    Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo);
    Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId);
}
