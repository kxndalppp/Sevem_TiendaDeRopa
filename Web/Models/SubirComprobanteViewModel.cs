using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Web.Models;

public sealed class SubirComprobanteViewModel
{
    public Guid Codigo { get; set; }

    [Required(ErrorMessage = "Escribí la referencia del SINPE.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "La referencia debe tener entre 1 y 50 caracteres.")]
    public string Referencia { get; set; } = "";

    [Required(ErrorMessage = "Seleccioná una imagen del comprobante.")]
    public IFormFile? Archivo { get; set; }
}
