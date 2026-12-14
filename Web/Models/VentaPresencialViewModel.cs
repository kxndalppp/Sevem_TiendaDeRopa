using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class VentaPresencialViewModel
{
    public Guid IntentoId { get; set; }

    [Required(ErrorMessage = "Seleccioná el método de pago.")]
    [RegularExpression("^(Efectivo|SINPE)$", ErrorMessage = "El método de pago debe ser efectivo o SINPE.")]
    public string MetodoPago { get; set; } = "Efectivo";

    [MinLength(1, ErrorMessage = "Agregá al menos una prenda.")]
    [MaxLength(30, ErrorMessage = "Podés registrar hasta 30 líneas por venta.")]
    public List<ItemVentaPresencialViewModel> Items { get; set; } = [new()];

    public IReadOnlyList<VarianteParaVenta> Variantes { get; set; } = [];
}

public sealed class ItemVentaPresencialViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una variante.")]
    public int VarianteId { get; set; }

    [Range(1, 100, ErrorMessage = "La cantidad debe estar entre 1 y 100 por línea.")]
    public int Cantidad { get; set; } = 1;
}
