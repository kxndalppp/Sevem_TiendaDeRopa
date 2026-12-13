using Abstracciones;

namespace LogicaDeNegocio;

public class CatalogoBL(ICatalogoDA datos) : ICatalogoBL
{
    public Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId) => datos.Listar(marcaId);
}
