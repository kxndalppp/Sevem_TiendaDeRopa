using System.ComponentModel.DataAnnotations;
using Abstracciones;

namespace Web.Models;

public sealed class MarcaCatalogoViewModel
{
    public OpcionInventario Marca { get; set; } = new();
    public ContenidoMarca Contenido { get; set; } = new();
    public IReadOnlyList<ProductoCatalogo> Productos { get; set; } = [];
    public int Pagina { get; set; } = 1;
    public int Paginas { get; set; } = 1;
}

public sealed class SuscripcionLanzamientoViewModel
{
    [Range(1, int.MaxValue)]
    public int ColeccionId { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string Correo { get; set; } = "";

    public bool AceptaNotificacion { get; set; }
}
