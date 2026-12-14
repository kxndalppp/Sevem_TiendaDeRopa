using Abstracciones;

namespace LogicaDeNegocio;

public sealed class RentabilidadBL(IRentabilidadDA datos) : IRentabilidadBL
{
    public Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId)
    {
        if (productoId <= 0 || administradorId <= 0 || costo is < 0 or > 9999999999.99m || decimal.Round(costo, 2) != costo)
            throw new ArgumentException("Revisá el producto y el costo en colones con hasta dos decimales.");
        return datos.RegistrarCostoAsync(productoId, costo, administradorId);
    }

    public Task<HistorialProducto?> HistorialAsync(int productoId) => datos.HistorialAsync(productoId);

    public Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId)
    {
        if (desde.Year < 1900 || hasta.Year >= 9999 || desde.Date > hasta.Date ||
            (hasta.Date - desde.Date).Days > 365 || marcaId is <= 0)
            throw new ArgumentException("Revisá la marca y el período de hasta 366 días.");
        return datos.ReporteAsync(desde.Date, hasta.Date, marcaId);
    }
}
