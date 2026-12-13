using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class CheckoutViewModel
{
    [Required(ErrorMessage = "Escribí tu nombre.")]
    [StringLength(100)]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Escribí tu teléfono.")]
    [StringLength(20)]
    [Phone(ErrorMessage = "Escribí un teléfono válido.")]
    public string Telefono { get; set; } = "";

    [EmailAddress(ErrorMessage = "Escribí un correo válido.")]
    [StringLength(150)]
    public string? Correo { get; set; }

    [Required]
    public string MetodoEntrega { get; set; } = "Correos";

    [Required(ErrorMessage = "Escribí la dirección para entregar el pedido.")]
    [StringLength(400)]
    public string Direccion { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una zona de entrega.")]
    public int ZonaId { get; set; }
}

public sealed class ItemCarritoViewModel
{
    public int VarianteId { get; set; }
    public int ProductoId { get; set; }
    public string Marca { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Talla { get; set; } = "";
    public string Color { get; set; } = "";
    public int Cantidad { get; set; }
    public int Stock { get; set; }
    public decimal Precio { get; set; }
    public string? Imagen { get; set; }
}
