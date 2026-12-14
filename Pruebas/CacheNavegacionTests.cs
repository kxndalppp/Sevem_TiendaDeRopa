using Abstracciones;
using LogicaDeNegocio;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

public sealed class CacheNavegacionTests
{
    [Fact]
    public async Task ConsultasSimultaneasCompartenUnaLecturaPeroNoObjetosMutables()
    {
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        var cache = new CacheNavegacion(memoria);
        var consultas = 0;
        async Task<IEnumerable<OpcionInventario>> Consultar()
        {
            Interlocked.Increment(ref consultas);
            await Task.Yield();
            return [new() { Id = 1, Nombre = "RAGESHIT" }];
        }
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => cache.MarcasAsync(Consultar)));
        respuestas[0].Single().Nombre = "Cambiado";
        Assert.Equal("RAGESHIT", (await cache.MarcasAsync(Consultar)).Single().Nombre);
        Assert.Equal(1, consultas);
    }

    [Fact]
    public async Task InvalidarCategoriasActualizaLaListaSinAfectarMarcas()
    {
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        var cache = new CacheNavegacion(memoria);
        var consultas = 0;
        Task<IEnumerable<OpcionInventario>> Consultar() =>
            Task.FromResult<IEnumerable<OpcionInventario>>([new() { Id = ++consultas }]);
        await cache.MarcasAsync(Consultar);
        await cache.CategoriasAsync(Consultar);
        await cache.InvalidarCategoriasAsync();
        Assert.Equal(3, (await cache.CategoriasAsync(Consultar)).Single().Id);
        Assert.Equal(1, (await cache.MarcasAsync(Consultar)).Single().Id);
    }
}
