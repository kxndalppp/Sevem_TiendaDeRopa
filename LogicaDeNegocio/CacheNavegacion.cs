using Abstracciones;
using Microsoft.Extensions.Caching.Memory;

namespace LogicaDeNegocio;

public sealed class CacheNavegacion(IMemoryCache memoria)
{
    private readonly SemaphoreSlim marcas = new(1);
    private readonly SemaphoreSlim categorias = new(1);

    public Task<IEnumerable<OpcionInventario>> MarcasAsync(Func<Task<IEnumerable<OpcionInventario>>> consultar)
        => LeerAsync(marcas, consultar);

    public Task<IEnumerable<OpcionInventario>> CategoriasAsync(Func<Task<IEnumerable<OpcionInventario>>> consultar)
        => LeerAsync(categorias, consultar);

    public async Task InvalidarCategoriasAsync()
    {
        await categorias.WaitAsync();
        try { memoria.Remove(categorias); }
        finally { categorias.Release(); }
    }

    private async Task<IEnumerable<OpcionInventario>> LeerAsync(SemaphoreSlim clave,
        Func<Task<IEnumerable<OpcionInventario>>> consultar)
    {
        await clave.WaitAsync();
        try
        {
            if (!memoria.TryGetValue(clave, out (int Id, string Nombre)[]? filas) || filas is null)
            {
                filas = (await consultar()).Select(x => (x.Id, x.Nombre)).ToArray();
                memoria.Set(clave, filas, TimeSpan.FromMinutes(5));
            }
            return filas.Select(x => new OpcionInventario { Id = x.Id, Nombre = x.Nombre }).ToArray();
        }
        finally { clave.Release(); }
    }
}
