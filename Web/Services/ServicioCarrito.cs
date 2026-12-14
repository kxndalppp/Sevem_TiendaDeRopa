using System.Security.Claims;
using System.Text.Json;
using Abstracciones;
using Web.Models;

namespace Web.Services;

public sealed class ServicioCarrito(ICompraBL compra, ICuentaClienteBL cuentas,
    IHttpContextAccessor contexto, ServicioCheckout checkout)
{
    private HttpContext Solicitud => contexto.HttpContext ?? throw new InvalidOperationException("Falta el contexto del carrito.");
    private ClaimsPrincipal User => Solicitud.User;
    internal const string CarritoKey = "Carrito";
    private const string CarritoUsuarioKey = "CarritoUsuarioId";

    public async Task<CarritoViewModel> CargarAsync()
    {
        var carrito = await LeerAsync();
        var variantes = (await compra.ObtenerItemsCarritoAsync(carrito.Keys)).ToDictionary(item => item.VarianteId);
        var variantesNoDisponibles = carrito.Keys.Where(id => !variantes.ContainsKey(id)).ToList();
        foreach (var id in variantesNoDisponibles)
            carrito.Remove(id);
        if (variantesNoDisponibles.Count > 0)
            await GuardarAsync(carrito);

        var items = carrito.Select(kvp =>
        {
            var variante = variantes[kvp.Key];
            return new ItemCarritoViewModel
            {
                VarianteId = variante.VarianteId,
                ProductoId = variante.ProductoId,
                Marca = variante.Marca,
                Producto = variante.Producto,
                Talla = variante.Talla,
                Color = variante.Color,
                Cantidad = kvp.Value,
                Stock = variante.Stock,
                Precio = variante.Precio,
                Imagen = variante.Imagen
            };
        }).ToList();

        return new CarritoViewModel { Items = items, Subtotal = items.Sum(item => item.Cantidad * item.Precio) };
    }

    public async Task<Dictionary<int, int>> LeerAsync()
    {
        if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            var carritoPersistente = (await cuentas.ObtenerCarritoPersistenteAsync(usuarioId))
                .ToDictionary(item => item.Key, item => item.Value);
            Solicitud.Session.SetString(CarritoKey, JsonSerializer.Serialize(carritoPersistente));
            Solicitud.Session.SetString(CarritoUsuarioKey, usuarioId.ToString());
            return carritoPersistente;
        }

        if (Solicitud.Session.GetString(CarritoUsuarioKey) is not null)
        {
            Solicitud.Session.Remove(CarritoKey);
            Solicitud.Session.Remove(CarritoUsuarioKey);
        }

        var json = Solicitud.Session.GetString(CarritoKey);
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];
    }

    public async Task GuardarAsync(Dictionary<int, int> carrito)
    {
        checkout.Invalidar();
        Solicitud.Session.SetString(CarritoKey, JsonSerializer.Serialize(carrito));
        if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            Solicitud.Session.SetString(CarritoUsuarioKey, usuarioId.ToString());
            await cuentas.GuardarCarritoPersistenteAsync(usuarioId, carrito);
        }
        else
        {
            Solicitud.Session.Remove(CarritoUsuarioKey);
        }
    }
}
