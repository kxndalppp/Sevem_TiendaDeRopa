using Abstracciones;

namespace LogicaDeNegocio;

public sealed class CompraBL(ICompraDA datos) : ICompraBL
{
    public Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId) => datos.ListarVariantesProductoAsync(productoId);
    public Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId) => datos.ListarImagenesProductoAsync(productoId);
    public Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds) => datos.ObtenerItemsCarritoAsync(varianteIds);
    public Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync() => datos.ListarZonasEnvioAsync();
    public Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync() => datos.ListarTodasLasZonasEnvioAsync();
    public Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa) => datos.GuardarTarifaEnvioAsync(zonaId, tarifa);
    public Task<IEnumerable<CuponDescuento>> ListarCuponesAsync() => datos.ListarCuponesAsync();
    public Task<bool> CrearCuponAsync(CuponDescuento cupon) => datos.CrearCuponAsync(cupon);
    public Task<bool> ActualizarCuponAsync(CuponDescuento cupon) => datos.ActualizarCuponAsync(cupon);
    public Task<bool> CambiarEstadoCuponAsync(int cuponId, bool activo) => datos.CambiarEstadoCuponAsync(cuponId, activo);
    public Task<Guid?> BuscarConfirmacionAsync(Guid intentoId, int? usuarioId) => datos.BuscarConfirmacionAsync(intentoId, usuarioId);
    public Task<PedidoCreado> CrearPedidoAsync(Guid intentoId, int? usuarioId, string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, string? codigoCupon, IEnumerable<(int VarianteId, int Cantidad)> items) => datos.CrearPedidoAsync(intentoId, usuarioId, nombre, telefono, correo, metodoEntrega, direccion, zonaId, codigoCupon, items);
    public Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo) => datos.ObtenerPedidoPublicoAsync(codigo);
    public Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId) => datos.ListarDetallePedidoPublicoAsync(pedidoId);
    public Task<IEnumerable<PedidoPagoPendiente>> ListarPagosPendientesAsync() => datos.ListarPagosPendientesAsync();
    public Task AprobarPagoAsync(int pedidoId, int administradorId) => datos.AprobarPagoAsync(pedidoId, administradorId);
    public Task RechazarPedidoAsync(int pedidoId) => datos.RechazarPedidoAsync(pedidoId);
    public Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync() => datos.ListarPedidosEnvioAsync();
    public Task RegistrarEnvioAsync(int pedidoId, string numeroGuia) => datos.RegistrarEnvioAsync(pedidoId, numeroGuia);
    public Task MarcarEntregadoAsync(int pedidoId) => datos.MarcarEntregadoAsync(pedidoId);
    public Task<ResumenAdministrativo> ObtenerResumenAdministrativoAsync() => datos.ObtenerResumenAdministrativoAsync();
    public Task<IEnumerable<VentaDiaria>> ListarVentasDiariasAsync(int dias) => datos.ListarVentasDiariasAsync(dias);
    public Task<IEnumerable<VarianteStockBajo>> ListarVariantesStockBajoAsync(int limite) => datos.ListarVariantesStockBajoAsync(limite);
    public Task<(IEnumerable<PedidoAdministrativo> Pedidos, int Total)> ListarPedidosAdministrativosAsync(string? estado, string? metodoEntrega, DateTime? desde, DateTime? hasta, string? busqueda, int pagina, int cantidadPorPagina) => datos.ListarPedidosAdministrativosAsync(estado, metodoEntrega, desde, hasta, busqueda, pagina, cantidadPorPagina);
    public Task<ReporteVentasResultado> ObtenerReporteVentasAsync(DateTime desde, DateTime hasta, int? marcaId) => datos.ObtenerReporteVentasAsync(desde, hasta, marcaId);
    public Task<IEnumerable<AlertaOperativa>> ListarAlertasOperativasAsync() => datos.ListarAlertasOperativasAsync();
}
