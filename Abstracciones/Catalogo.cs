namespace Abstracciones;

public class ProductoCatalogo
{
    public int ProductoId { get; set; }
    public int MarcaId { get; set; }
    public int CategoriaId { get; set; }
    public string Marca { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public decimal? PrecioAnterior { get; set; }
    public int Stock { get; set; }
    public bool Destacado { get; set; }
    public bool Exclusivo { get; set; }
    public string TipoProducto { get; set; } = "SegundaMano";
    public string EstadoPrenda { get; set; } = "Sin especificar";
    public string? MarcaOriginal { get; set; }
    public string? EpocaEstilo { get; set; }
    public bool EsPiezaUnica { get; set; }
    public DateTime? PublicadoEnUtc { get; set; }
    public string? Imagen { get; set; }
    public IReadOnlyList<string> Fotos { get; private set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public string GaleriaJson
    {
        set
        {
            using var doc = System.Text.Json.JsonDocument.Parse(value);
            Fotos = doc.RootElement.EnumerateArray().Select(i => i.GetProperty("Url").GetString())
                .OfType<string>().Where(url => !string.IsNullOrWhiteSpace(url)).Distinct().ToArray();
            Imagen = Fotos.FirstOrDefault();
        }
    }
    public IReadOnlyList<string> Tallas { get; set; } = [];
    public IReadOnlyList<string> Colores { get; set; } = [];
}

public sealed record ProductoMapa(int ProductoId, string Nombre);
public sealed record MapaCatalogo(IEnumerable<ProductoMapa> Productos, IEnumerable<int> Marcas,
    IEnumerable<int> Colecciones, IEnumerable<string> Paginas, IEnumerable<string> Categorias);

public interface ICatalogoDA
{
    Task<MapaCatalogo> ObtenerMapaAsync();
    Task<(IReadOnlyList<ProductoCatalogo> Productos, int Total)> ListarPaginaAsync(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo, string? categoria, bool soloAgotados, string? tipoProducto, string? estadoPrenda, string? marcaOriginal, string? epocaEstilo, int pagina, int tamanoPagina);
    Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo);
    Task<IEnumerable<ProductoCatalogo>> ListarRelacionados(int productoId, int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarMasVendidos(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarNovedades(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarUltimasUnidades(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarRecientes(IEnumerable<int> ids, int limite);
    Task<IEnumerable<ProductoCatalogo>> BuscarSugerencias(string busqueda, int limite);
}

public interface ICatalogoBL
{
    Task<MapaCatalogo> ObtenerMapaAsync();
    Task<(IReadOnlyList<ProductoCatalogo> Productos, int Total)> ListarPaginaAsync(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo, string? categoria, bool soloAgotados, string? tipoProducto, string? estadoPrenda, string? marcaOriginal, string? epocaEstilo, int pagina, int tamanoPagina);
    Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo);
    Task<IEnumerable<ProductoCatalogo>> ListarRelacionados(int productoId, int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarMasVendidos(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarNovedades(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarUltimasUnidades(int limite);
    Task<IEnumerable<ProductoCatalogo>> ListarRecientes(IEnumerable<int> ids, int limite);
    Task<IEnumerable<ProductoCatalogo>> BuscarSugerencias(string busqueda, int limite);
}
