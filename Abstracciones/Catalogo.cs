namespace Abstracciones;

public class ProductoCatalogo
{
    public int ProductoId { get; set; }
    public string Marca { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public bool Destacado { get; set; }
    public string? Imagen { get; set; }
}

public interface ICatalogoDA { Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden); }
public interface ICatalogoBL { Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden); }
