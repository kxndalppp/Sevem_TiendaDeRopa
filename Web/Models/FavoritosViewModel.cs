using Abstracciones;

namespace Web.Models;

public sealed class FavoritoButtonViewModel
{
    public int ProductoId { get; set; }
    public bool EsFavorito { get; set; }
    public string ReturnUrl { get; set; } = "/";
}

public sealed class FavoritosClienteViewModel
{
    public IReadOnlyList<ProductoCatalogo> Productos { get; set; } = [];
}
