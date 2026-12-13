namespace Abstracciones;

public sealed class MovimientoInventario
{
    public int MovimientoId { get; set; }
    public DateTime Fecha { get; set; }
    public int ProductoId { get; set; }
    public string Marca { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Cambio { get; set; }
    public int StockResultante { get; set; }
    public string Motivo { get; set; } = "";
}
