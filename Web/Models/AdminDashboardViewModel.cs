using Abstracciones;

namespace Web.Models;

public sealed class AdminDashboardViewModel
{
    public ResumenAdministrativo Resumen { get; init; } = new();
    public int VisitantesActivos { get; init; }
    public int CarritosActivos { get; init; }
    public int ClientesRegistrados { get; init; }
    public IReadOnlyList<VentaDiaria> VentasSieteDias { get; init; } = [];
    public IReadOnlyList<VarianteStockBajo> AlertasStock { get; init; } = [];
    public IReadOnlyList<PedidoPagoPendiente> ReservasActivas { get; init; } = [];
    public IReadOnlyList<AlertaOperativa> AlertasOperativas { get; init; } = [];
}
