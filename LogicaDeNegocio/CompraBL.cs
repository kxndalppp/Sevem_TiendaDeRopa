using Abstracciones;

namespace LogicaDeNegocio;

public sealed class CompraBL(ICompraDA datos) : ICompraBL
{
    public Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId) => datos.ListarVariantesProductoAsync(productoId);
    public Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds) => datos.ObtenerItemsCarritoAsync(varianteIds);
    public Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync() => datos.ListarZonasEnvioAsync();
    public Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync() => datos.ListarTodasLasZonasEnvioAsync();
    public Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa) => datos.GuardarTarifaEnvioAsync(zonaId, tarifa);
    public Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items) => datos.CrearPedidoAsync(nombre, telefono, correo, metodoEntrega, direccion, zonaId, items);
    public Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo) => datos.ObtenerPedidoPublicoAsync(codigo);
    public Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId) => datos.ListarDetallePedidoPublicoAsync(pedidoId);
}
