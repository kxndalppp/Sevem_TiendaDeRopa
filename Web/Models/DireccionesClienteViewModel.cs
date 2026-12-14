using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class DireccionClienteViewModel
{
    public int DireccionId { get; set; }

    [Required(ErrorMessage = "Escribí una etiqueta para identificar la dirección.")]
    [StringLength(40)]
    public string Etiqueta { get; set; } = "";

    [Required(ErrorMessage = "Seleccioná una provincia.")]
    [StringLength(80)]
    public string Provincia { get; set; } = "";

    [Required(ErrorMessage = "Seleccioná un cantón.")]
    [StringLength(100)]
    public string Canton { get; set; } = "";

    [Required(ErrorMessage = "Seleccioná un distrito.")]
    [StringLength(100)]
    public string Distrito { get; set; } = "";

    [Required(ErrorMessage = "Escribí otras señas.")]
    [StringLength(300)]
    public string OtrasSenas { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná la zona GAM o fuera de la GAM.")]
    public int ZonaId { get; set; }

    public bool EsPredeterminada { get; set; }
    public IReadOnlyList<DireccionCliente> Direcciones { get; set; } = [];
    public IReadOnlyList<ZonaEnvio> Zonas { get; set; } = [];
}
