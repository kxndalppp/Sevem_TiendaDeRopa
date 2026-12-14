using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class SolicitarRestablecimientoViewModel
{
    [Required(ErrorMessage = "Escribí tu correo.")]
    [EmailAddress(ErrorMessage = "Escribí un correo válido.")]
    [StringLength(150)]
    public string Correo { get; set; } = "";
}

public sealed class RestablecimientoPasswordViewModel
{
    [Required]
    [StringLength(64, MinimumLength = 64)]
    [RegularExpression("^[A-Fa-f0-9]{64}$", ErrorMessage = "El enlace de recuperación no es válido.")]
    public string Token { get; set; } = "";

    [Required(ErrorMessage = "Escribí una contraseña nueva.")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "La contraseña debe tener entre 12 y 100 caracteres.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirmá tu contraseña.")]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    public string ConfirmarPassword { get; set; } = "";
}

public sealed class PerfilClienteViewModel
{
    [Required(ErrorMessage = "Escribí tu nombre.")]
    [StringLength(100)]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Escribí tu correo.")]
    [EmailAddress(ErrorMessage = "Escribí un correo válido.")]
    [StringLength(150)]
    public string Correo { get; set; } = "";

    [Required(ErrorMessage = "Escribí tu teléfono.")]
    [Phone(ErrorMessage = "Escribí un teléfono válido.")]
    [StringLength(20)]
    public string Telefono { get; set; } = "";
}
