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
public sealed record ReporteRentabilidad(DateTime Desde, DateTime Hasta, MetricasVenta Total,
    MetricasVenta PeriodoAnterior, IReadOnlyList<MetricasVenta> Desglose, ValorInventario InventarioActual);

public interface IRentabilidadDA
{
    Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId);
    Task<HistorialProducto?> HistorialAsync(int productoId);
    Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId);
}

public interface IRentabilidadBL
{
    Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId);
    Task<HistorialProducto?> HistorialAsync(int productoId);
    Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId);
}
