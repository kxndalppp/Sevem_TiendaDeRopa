using System.Text.Json;
using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Controllers;

public sealed class CompraController(ICompraBL compra, ILogger<CompraController> logger) : Controller
{
    private const string CarritoKey = "Carrito";
    private const int CantidadMaximaPorVariante = 20;

    [HttpGet]
    public async Task<IActionResult> Producto(int id)
    {
        var variantes = (await compra.ListarVariantesProductoAsync(id)).ToList();
        if (variantes.Count == 0)
            return NotFound();
        return View(new ProductoCompraViewModel { Variantes = variantes });
    }

    [HttpGet]
    public async Task<IActionResult> Carrito()
    {
        var modelo = await CargarCarritoAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(int varianteId, int cantidad = 1)
    {
        if (varianteId < 1 || cantidad < 1 || cantidad > CantidadMaximaPorVariante)
            return BadRequest();

        var variante = (await compra.ObtenerItemsCarritoAsync([varianteId])).SingleOrDefault();
        if (variante is null)
            return NotFound();

        var carrito = LeerCarrito();
        carrito.TryGetValue(varianteId, out var cantidadEnCarrito);
        if (cantidadEnCarrito + cantidad > Math.Min(variante.Stock, CantidadMaximaPorVariante))
        {
            TempData["Error"] = "La cantidad solicitada supera el stock disponible.";
            return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
        }

        carrito[varianteId] = cantidadEnCarrito + cantidad;
        GuardarCarrito(carrito);
        TempData["Mensaje"] = "Prenda agregada al carrito.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Quitar(int varianteId)
    {
        var carrito = LeerCarrito();
        carrito.Remove(varianteId);
        GuardarCarrito(carrito);
        return RedirectToAction(nameof(Carrito));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var carrito = await CargarCarritoAsync();
        if (carrito.Items.Count == 0)
            return RedirectToAction(nameof(Carrito));

        ViewBag.Carrito = carrito;
        await CargarZonasAsync();
        return View(new CheckoutViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel modelo)
    {
        var carrito = await CargarCarritoAsync();
        if (carrito.Items.Count == 0)
            return RedirectToAction(nameof(Carrito));

        if (modelo.MetodoEntrega is not ("Correos" or "UberFlash"))
            ModelState.AddModelError(nameof(modelo.MetodoEntrega), "Seleccioná un método de entrega válido.");

        var zonas = (await compra.ListarZonasEnvioAsync()).ToList();
        if (!zonas.Any(zona => zona.ZonaId == modelo.ZonaId))
            ModelState.AddModelError(nameof(modelo.ZonaId), "Seleccioná una zona con tarifa configurada.");

        if (carrito.Items.Any(item => item.Cantidad > item.Stock))
            ModelState.AddModelError(string.Empty, "El stock cambió. Ajustá tu carrito antes de continuar.");

        if (!ModelState.IsValid)
        {
            ViewBag.Zonas = zonas;
            ViewBag.Carrito = carrito;
            return View(modelo);
        }

        try
        {
            var pedido = await compra.CrearPedidoAsync(
                modelo.Nombre.Trim(),
                modelo.Telefono.Trim(),
                string.IsNullOrWhiteSpace(modelo.Correo) ? null : modelo.Correo.Trim(),
                modelo.MetodoEntrega,
                modelo.Direccion.Trim(),
                modelo.ZonaId,
                carrito.Items.Select(item => (item.VarianteId, item.Cantidad)));

            HttpContext.Session.Remove(CarritoKey);
            return RedirectToAction(nameof(Confirmacion), new { codigo = pedido.Codigo });
        }
        catch (SqlException ex) when (ex.Number is 50001 or 50002 or 50004)
        {
            logger.LogInformation(ex, "No se pudo completar el pedido por una validación de stock o envío.");
            ModelState.AddModelError(string.Empty, ex.Number switch
            {
                50001 => "El carrito está vacío.",
                50002 => "Una o más prendas ya no tienen stock suficiente. Revisá el carrito e intentá de nuevo.",
                50004 => "La zona de entrega todavía no tiene una tarifa configurada.",
                _ => "No se pudo completar el pedido."
            });
            carrito = await CargarCarritoAsync();
            ViewBag.Carrito = carrito;
            ViewBag.Zonas = (await compra.ListarZonasEnvioAsync()).ToList();
            return View(modelo);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Confirmacion(Guid codigo)
    {
        var pedido = await compra.ObtenerPedidoPublicoAsync(codigo);
        if (pedido is null)
            return NotFound();

        var items = (await compra.ListarDetallePedidoPublicoAsync(pedido.PedidoId)).ToList();
        return View(new ConfirmacionPedidoViewModel
        {
            Pedido = pedido,
            Items = items,
            Subtotal = items.Sum(item => item.Cantidad * item.PrecioUnitario)
        });
    }

    private async Task<CarritoViewModel> CargarCarritoAsync()
    {
        var carrito = LeerCarrito();
        var variantes = (await compra.ObtenerItemsCarritoAsync(carrito.Keys)).ToDictionary(item => item.VarianteId);
        foreach (var id in carrito.Keys.Where(id => !variantes.ContainsKey(id)).ToList())
            carrito.Remove(id);
        GuardarCarrito(carrito);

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

    private async Task CargarZonasAsync() => ViewBag.Zonas = await compra.ListarZonasEnvioAsync();

    private Dictionary<int, int> LeerCarrito()
    {
        var json = HttpContext.Session.GetString(CarritoKey);
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];
    }

    private void GuardarCarrito(Dictionary<int, int> carrito) =>
        HttpContext.Session.SetString(CarritoKey, JsonSerializer.Serialize(carrito));
}
