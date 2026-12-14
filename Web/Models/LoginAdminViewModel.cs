using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class LoginAdminViewModel
{
    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    public string Correo { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu contraseña.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }

    [Microsoft.AspNetCore.Mvc.FromForm]
    [StringLength(40)]
    public string? Codigo { get; set; }
}
