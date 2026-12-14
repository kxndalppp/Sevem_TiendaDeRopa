using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class NotificacionesClienteViewModel
{
    public IReadOnlyList<NotificacionCliente> Notificaciones { get; init; } = [];
}

public sealed class EliminarCuentaClienteViewModel
{
    [Required(ErrorMessage = "Escribí tu contraseña.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
