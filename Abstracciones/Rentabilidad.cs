namespace Abstracciones;

public sealed class MetricasVenta
{
    public string Grupo { get; set; } = "";
    public int? Id { get; set; }
    public string Nombre { get; set; } = "";
    public int Transacciones { get; set; }
    public long Unidades { get; set; }
    public decimal Ingresos { get; set; }
    public long UnidadesSinCosto { get; set; }
    public decimal CostoRegistrado { get; set; }
    public decimal? GananciaBruta => UnidadesSinCosto == 0 ? Ingresos - CostoRegistrado : null;
    public decimal? MargenPorcentaje => Ingresos > 0 && GananciaBruta is decimal ganancia
        ? decimal.Round(100m * ganancia / Ingresos, 2, MidpointRounding.AwayFromZero) : null;
    public decimal? TicketPromedio => Transacciones == 0 ? null
        : decimal.Round(Ingresos / Transacciones, 2, MidpointRounding.AwayFromZero);
}

public sealed class ValorInventario
{
    public long Unidades { get; set; }
    public long UnidadesSinCosto { get; set; }
    public decimal CostoRegistrado { get; set; }
    public decimal ValorDeVenta { get; set; }
    public decimal? ValorAlCosto => UnidadesSinCosto == 0 ? CostoRegistrado : null;
}

public sealed record CambioValor(DateTime FechaUtc, decimal? Anterior, decimal Nuevo, int? AdministradorId);
public sealed record HistorialProducto(decimal Precio, decimal? CostoAdquisicion,
    IReadOnlyList<CambioValor> Precios, IReadOnlyList<CambioValor> Costos);
public sealed record DiaComercial(DateTime Fecha, long Unidades, decimal Ingresos);
public sealed record ProductoSinVenta(int Id, string Nombre, long Stock);
public sealed record ReporteRentabilidad(DateTime Desde, DateTime Hasta, MetricasVenta Total,
    MetricasVenta PeriodoAnterior, IReadOnlyList<MetricasVenta> Desglose, ValorInventario InventarioActual,
    decimal? GastosOperativos, decimal? GastosAnteriores)
{
    public long PedidosWeb { get; init; }
    public long PagadosWeb { get; init; }
    public decimal? PorcentajePagado => PedidosWeb == 0 ? null : 100m * PagadosWeb / PedidosWeb;
    public IReadOnlyList<DiaComercial> Dias { get; init; } = [];
    public IReadOnlyList<ProductoSinVenta> SinVenta { get; init; } = [];
    public decimal? ResultadoOperativo => Total.GananciaBruta - GastosOperativos;
    public decimal? ResultadoOperativoAnterior => PeriodoAnterior.GananciaBruta - GastosAnteriores;
}

public sealed record GastoNuevo(Guid IntentoId, DateTime Fecha, string Categoria, string Descripcion,
    decimal Monto, long? MovimientoCajaId);
public sealed record GastoRegistrado(long GastoId, DateTime Fecha, string Categoria, string Descripcion,
    decimal Monto, long? MovimientoCajaId, int AdministradorId, DateTime? AnuladoEnUtc, int? AnuladoPor, string? MotivoAnulacion);

public interface IRentabilidadDA
{
    Task<long> GuardarGastoAsync(GastoNuevo gasto, int administradorId);
    Task<bool> AnularGastoAsync(long gastoId, string motivo, int administradorId);
    Task<IEnumerable<GastoRegistrado>> GastosAsync(DateTime desde, DateTime hasta);
    Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId);
    Task<HistorialProducto?> HistorialAsync(int productoId);
    Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId);
}

public interface IRentabilidadBL
{
    Task<long> GuardarGastoAsync(GastoNuevo gasto, int administradorId);
    Task<bool> AnularGastoAsync(long gastoId, string motivo, int administradorId);
    Task<IEnumerable<GastoRegistrado>> GastosAsync(DateTime desde, DateTime hasta);
    Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId);
    Task<HistorialProducto?> HistorialAsync(int productoId);
    Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId);
}
