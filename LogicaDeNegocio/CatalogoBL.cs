using Abstracciones;

namespace LogicaDeNegocio;

public class CatalogoBL(ICatalogoDA datos) : ICatalogoBL
{
    public Task<MapaCatalogo> ObtenerMapaAsync() => datos.ObtenerMapaAsync();
    public Task<(IReadOnlyList<ProductoCatalogo> Productos, int Total)> ListarPaginaAsync(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo, string? categoria, bool soloAgotados, string? tipoProducto, string? estadoPrenda, string? marcaOriginal, string? epocaEstilo, int pagina, int tamanoPagina) => datos.ListarPaginaAsync(marcaId, busqueda, orden, talla, color, soloDisponible, precioMinimo, precioMaximo, soloExclusivo, categoria, soloAgotados, tipoProducto, estadoPrenda, marcaOriginal, epocaEstilo, pagina, tamanoPagina);
    public Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo) => datos.Listar(marcaId, busqueda, orden, talla, color, soloDisponible, precioMinimo, precioMaximo, soloExclusivo);
    public Task<IEnumerable<ProductoCatalogo>> ListarRelacionados(int productoId, int limite) => datos.ListarRelacionados(productoId, limite);
    public Task<IEnumerable<ProductoCatalogo>> ListarMasVendidos(int limite) => datos.ListarMasVendidos(limite);
    public Task<IEnumerable<ProductoCatalogo>> ListarNovedades(int limite) => datos.ListarNovedades(limite);
    public Task<IEnumerable<ProductoCatalogo>> ListarUltimasUnidades(int limite) => datos.ListarUltimasUnidades(limite);
    public Task<IEnumerable<ProductoCatalogo>> ListarRecientes(IEnumerable<int> ids, int limite) => datos.ListarRecientes(ids, limite);
    public Task<IEnumerable<ProductoCatalogo>> BuscarSugerencias(string busqueda, int limite) => datos.BuscarSugerencias(busqueda, limite);
}
