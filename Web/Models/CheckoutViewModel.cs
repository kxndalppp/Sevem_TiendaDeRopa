using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class CheckoutViewModel
{
    public Guid IntentoId { get; set; }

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

    [StringLength(80)]
    public string Provincia { get; set; } = "";

    [StringLength(100)]
    public string Canton { get; set; } = "";

    [StringLength(100)]
    public string Distrito { get; set; } = "";

    [StringLength(300)]
    public string OtrasSenas { get; set; } = "";

    public string Direccion { get; set; } = "";

    public int ZonaId { get; set; }

    public int? DireccionGuardadaId { get; set; }

    [StringLength(40)]
    public string? EtiquetaDireccion { get; set; }

    [StringLength(30)]
    [RegularExpression("^[A-Za-z0-9-]*$", ErrorMessage = "El código del cupón solo puede contener letras, números y guiones.")]
    public string? CodigoCupon { get; set; }

    public bool GuardarDireccionPredeterminada { get; set; }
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
