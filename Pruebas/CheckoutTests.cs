using Microsoft.AspNetCore.Http;
using Web.Models;
using Web.Services;
using Xunit;

public sealed class CheckoutTests
{
    private sealed class Sesion : ISession
    {
        private readonly Dictionary<string, byte[]> valores = [];
        public string Id { get; } = Guid.NewGuid().ToString();
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => valores.Keys;
        public void Clear() => valores.Clear();
        public void Remove(string key) => valores.Remove(key);
        public void Set(string key, byte[] value) => valores[key] = value;
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out byte[]? value)
            => valores.TryGetValue(key, out value);
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private static CarritoViewModel Carrito(int cantidad = 1, decimal precio = 5000) => new()
    {
        Items = [new() { VarianteId = 7, Cantidad = cantidad, Precio = precio }]
    };

    [Fact]
    public void IntentoDependeDelClientePrecioYCantidad()
    {
        var checkout = new ServicioCheckout(new Sesion());
        var id = checkout.Iniciar(Carrito(), 1);
        Assert.Equal(id, checkout.Iniciar(Carrito(), 1));
        Assert.True(checkout.Vigente(id, Carrito(), 1));
        Assert.False(checkout.Vigente(id, Carrito(), 2));
        Assert.False(checkout.Vigente(id, Carrito(2), 1));
        Assert.False(checkout.Vigente(id, Carrito(precio: 6000), 1));
        Assert.False(checkout.Vigente(id, new(), 1));
        Assert.NotEqual(id, checkout.Iniciar(Carrito(2), 1));
        Assert.False(checkout.Reconoce(id));
    }

    [Fact]
    public void ConfirmacionAnteriorNoBorraOtraCompra()
    {
        var sesion = new Sesion();
        var checkout = new ServicioCheckout(sesion);
        var id = checkout.Iniciar(Carrito(), null);
        sesion.SetString("Carrito", "anterior");
        checkout.Finalizar(id);
        Assert.Null(sesion.GetString("Carrito"));
        Assert.True(checkout.Reconoce(id));
        sesion.SetString("Carrito", "nuevo");
        var nuevo = checkout.Iniciar(Carrito(), null);
        checkout.Finalizar(id);
        Assert.Equal("nuevo", sesion.GetString("Carrito"));
        Assert.True(checkout.Vigente(nuevo, Carrito(), null));
        checkout.Invalidar();
        Assert.False(checkout.Reconoce(nuevo));
    }
}
