using Abstracciones;

namespace LogicaDeNegocio;

public sealed class RentabilidadBL(IRentabilidadDA datos) : IRentabilidadBL
{
    public Task<long> GuardarGastoAsync(GastoNuevo gasto, int administradorId)
    {
        if (gasto.IntentoId == Guid.Empty || administradorId < 1 || gasto.MovimientoCajaId is <= 0 ||
            gasto.Monto is <= 0 or > 9999999999.99m || decimal.Round(gasto.Monto, 2) != gasto.Monto ||
            gasto.Fecha.Year < 1900 || gasto.Fecha.Date > DateTime.UtcNow.AddHours(-6).Date ||
            string.IsNullOrWhiteSpace(gasto.Categoria) || gasto.Categoria.Length > 60 ||
            string.IsNullOrWhiteSpace(gasto.Descripcion) || gasto.Descripcion.Length > 200)
            throw new ArgumentException("Revisá los datos del gasto.");
        return datos.GuardarGastoAsync(gasto with { Fecha = gasto.Fecha.Date, Categoria = gasto.Categoria.Trim(),
            Descripcion = gasto.Descripcion.Trim() }, administradorId);
    }

    public Task<bool> AnularGastoAsync(long gastoId, string motivo, int administradorId)
    {
        if (gastoId < 1 || administradorId < 1 || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 200)
            throw new ArgumentException("Indicá el gasto y un motivo de hasta 200 caracteres.");
        return datos.AnularGastoAsync(gastoId, motivo.Trim(), administradorId);
    }

    public Task<IEnumerable<GastoRegistrado>> GastosAsync(DateTime desde, DateTime hasta)
    {
        ValidarPeriodo(desde, hasta, null);
        return datos.GastosAsync(desde.Date, hasta.Date);
    }

    public Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId)
    {
        if (productoId <= 0 || administradorId <= 0 || costo is < 0 or > 9999999999.99m || decimal.Round(costo, 2) != costo)
            throw new ArgumentException("Revisá el producto y el costo en colones con hasta dos decimales.");
        return datos.RegistrarCostoAsync(productoId, costo, administradorId);
    }

    public Task<HistorialProducto?> HistorialAsync(int productoId) => datos.HistorialAsync(productoId);

    public Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId)
    {
        ValidarPeriodo(desde, hasta, marcaId);
        return datos.ReporteAsync(desde.Date, hasta.Date, marcaId);
    }

    private static void ValidarPeriodo(DateTime desde, DateTime hasta, int? marcaId)
    {
        if (desde.Year < 1900 || hasta.Year >= 9999 || desde.Date > hasta.Date ||
            (hasta.Date - desde.Date).Days > 365 || marcaId is <= 0)
            throw new ArgumentException("Revisá la marca y el período de hasta 366 días.");
    }
}
