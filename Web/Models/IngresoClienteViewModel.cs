using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class IngresoClienteViewModel
{
    [Required(ErrorMessage = "Escribí tu correo.")]
    [EmailAddress(ErrorMessage = "Escribí un correo válido.")]
    [StringLength(150)]
    public string Correo { get; set; } = "";

    [Required(ErrorMessage = "Escribí tu contraseña.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
