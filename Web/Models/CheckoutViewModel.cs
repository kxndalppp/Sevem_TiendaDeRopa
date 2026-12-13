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

    public string Provincia { get; set; } = "";

    public string Canton { get; set; } = "";

    public string Distrito { get; set; } = "";

    [StringLength(300)]
    public string OtrasSenas { get; set; } = "";

    public string Direccion { get; set; } = "";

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
