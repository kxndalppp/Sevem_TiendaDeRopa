using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class PaginaInformativaPublicaViewModel
{
    public required Abstracciones.PaginaInformativa Pagina { get; init; }
    public required string Descripcion { get; init; }
}

public sealed class PreguntaFrecuenteInputViewModel
{
    [Range(0, int.MaxValue)]
    public int PreguntaId { get; set; }

    [Required, StringLength(200)]
    public string Pregunta { get; set; } = "";

    [Required, StringLength(4000)]
    public string Respuesta { get; set; } = "";

    [Range(0, int.MaxValue)]
    public int Orden { get; set; }

    public bool Activa { get; set; } = true;
}

public sealed class PaginaInformativaInputViewModel
{
    [Required, StringLength(30)]
    public string Clave { get; set; } = "";

    [Required, StringLength(120)]
    public string Titulo { get; set; } = "";

    [Required, StringLength(12000)]
    public string Contenido { get; set; } = "";

    public bool Activa { get; set; }
}
