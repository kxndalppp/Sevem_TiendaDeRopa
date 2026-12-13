using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class ConfigurarAdminViewModel
{
    [Required(ErrorMessage = "Escribe tu nombre.")]
    [StringLength(100)]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    [StringLength(150)]
    public string Correo { get; set; } = "";

    [Required(ErrorMessage = "Crea una contraseña.")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "La contraseña debe tener entre 12 y 100 caracteres.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    public string ConfirmarPassword { get; set; } = "";
}
