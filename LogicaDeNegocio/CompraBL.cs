using Abstracciones;

namespace LogicaDeNegocio;

public sealed class CompraBL(ICompraDA datos) : ICompraBL
{
    public async Task<Cotizacion> CotizarAsync(IReadOnlyDictionary<int, int> carrito, string metodo, int zonaId, string? codigo, int? usuarioId = null)
    {
        if (carrito.Count == 0 || carrito.Values.Any(n => n is < 1 or > 20))
            throw new ArgumentException("Revisá las cantidades del carrito.");
        var items = (await datos.ObtenerItemsCarritoAsync(carrito.Keys)).ToList();
        if (items.Count != carrito.Count || items.Any(i => i.Stock < carrito[i.VarianteId]))
            throw new ArgumentException("Alguna prenda ya no está disponible.");

        decimal envio = metodo switch
        {
            "UberFlash" => 0,
            "Correos" => (await datos.ListarZonasEnvioAsync()).SingleOrDefault(z => z.ZonaId == zonaId)?.Tarifa
                ?? throw new ArgumentException("Seleccioná una zona con tarifa disponible."),
            _ => throw new ArgumentException("Método de entrega inválido.")
        };
        var subtotal = items.Sum(i => i.Precio * carrito[i.VarianteId]);
        if (string.IsNullOrWhiteSpace(codigo)) return new(subtotal, 0, envio);
        codigo = codigo.Trim();
        if (codigo.Length > 30 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Código de cupón inválido.");
        var cupon = await datos.BuscarCuponActivoAsync(codigo.ToUpperInvariant(),usuarioId)
            ?? throw new ArgumentException("El cupón no está disponible para este pedido.");
        var descuento = cupon.Tipo == "Porcentaje"
            ? decimal.Round(subtotal * cupon.Valor / 100m, 2, MidpointRounding.AwayFromZero)
            : Math.Min(subtotal, cupon.Valor);
        return new(subtotal, descuento, envio);
    }

    public Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId) => datos.ListarVariantesProductoAsync(productoId);
    public Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId) => datos.ListarImagenesProductoAsync(productoId);
    public Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds) => datos.ObtenerItemsCarritoAsync(varianteIds);
    public Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync() => datos.ListarZonasEnvioAsync();
    public Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync() => datos.ListarTodasLasZonasEnvioAsync();
    public Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa) => datos.GuardarTarifaEnvioAsync(zonaId, tarifa);
    public Task<IEnumerable<CuponDescuento>> ListarCuponesAsync() => datos.ListarCuponesAsync();
    private static bool ReglasValidas(ReglasCupon reglas) =>
        reglas.LimiteUsos is not <= 0 && reglas.LimitePorCliente is not <= 0 &&
        reglas.DestinatarioId is not <= 0 && (reglas.ValidoHasta is not DateTime fecha ||
        (fecha.Year >= 1900 && fecha == fecha.Date));

    public Task<bool> CrearCuponAsync(CuponDescuento cupon) =>
        ReglasValidas(new(cupon.ValidoHasta,cupon.LimiteUsos,cupon.LimitePorCliente,cupon.PrimeraCompra,cupon.DestinatarioId))
            ? datos.CrearCuponAsync(cupon) : Task.FromResult(false);

    public Task<bool> GuardarReglasAsync(int cuponId, ReglasCupon reglas) =>
        cuponId > 0 && ReglasValidas(reglas) ? datos.GuardarReglasAsync(cuponId,reglas) : Task.FromResult(false);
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
