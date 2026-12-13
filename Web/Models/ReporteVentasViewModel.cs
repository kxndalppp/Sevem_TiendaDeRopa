using Abstracciones;
using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class ReporteVentasViewModel
{
    [DataType(DataType.Date)]
    public DateTime Desde { get; init; }

    [DataType(DataType.Date)]
    public DateTime Hasta { get; init; }

    public int? MarcaId { get; init; }
    public IReadOnlyList<OpcionInventario> Marcas { get; init; } = [];
    public ReporteVentasResultado Reporte { get; init; } = new();
}
