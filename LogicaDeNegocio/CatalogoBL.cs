using Abstracciones;

namespace LogicaDeNegocio;

public class CatalogoBL(ICatalogoDA datos) : ICatalogoBL
{
    public Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden) => datos.Listar(marcaId, busqueda, orden);
}
