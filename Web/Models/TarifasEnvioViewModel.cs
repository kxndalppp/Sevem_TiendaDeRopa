using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class TarifasEnvioViewModel
{
    public IReadOnlyList<ZonaEnvio> Zonas { get; set; } = [];
}

public sealed class TarifaZonaViewModel
{
    [Range(1, int.MaxValue)]
    public int ZonaId { get; set; }

    [Range(typeof(decimal), "0", "99999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "La tarifa no puede ser negativa.")]
    public decimal Tarifa { get; set; }
}
