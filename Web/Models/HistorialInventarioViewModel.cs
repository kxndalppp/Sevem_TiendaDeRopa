using Abstracciones;

namespace Web.Models;

public sealed class HistorialInventarioViewModel
{
    public IReadOnlyList<MovimientoInventario> Movimientos { get; set; } = [];
    public int Pagina { get; set; }
    public int TotalPaginas { get; set; }
}
