using Abstracciones;

namespace Web.Models;

public sealed class ColeccionCatalogoViewModel
{
    public ColeccionTienda Coleccion { get; set; } = new();
    public IReadOnlyList<ProductoCatalogo> Productos { get; set; } = [];
}
