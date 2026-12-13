using System.ComponentModel.DataAnnotations;

namespace Web.Models;

public sealed class RegistrarEnvioViewModel
{
    [Range(1, int.MaxValue)]
    public int PedidoId { get; set; }

    [Required(ErrorMessage = "Escribí el número de guía.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "La guía debe tener entre 1 y 50 caracteres.")]
    public string NumeroGuia { get; set; } = "";
}
