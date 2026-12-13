using System.Text.Json;
using Abstracciones;
using Azure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;
using Web.Services;

namespace Web.Controllers;

public sealed class CompraController(
    ICompraBL compra,
    IAlmacenamientoComprobantes almacenamiento,
    ILogger<CompraController> logger) : Controller
{
    private const string CarritoKey = "Carrito";
    private const int CantidadMaximaPorVariante = 20;
    private const long TamanoMaximoComprobante = 5 * 1024 * 1024;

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> SubirComprobante(SubirComprobanteViewModel modelo)
    {
        var pedido = await compra.ObtenerPedidoPublicoAsync(modelo.Codigo);
        if (pedido is null)
            return NotFound();
        if (pedido.Estado != "Pendiente" || pedido.TieneComprobante)
        {
            TempData["Error"] = "Este pedido ya no admite comprobantes.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
        }

        if (!ModelState.IsValid || modelo.Archivo is null)
        {
            TempData["Error"] = "Escribí la referencia SINPE y seleccioná una imagen válida.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
        }
        if (modelo.Archivo.Length is <= 0 or > TamanoMaximoComprobante)
        {
            TempData["Error"] = "La imagen debe pesar más de 0 y hasta 5 MB.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
        }

        var referencia = modelo.Referencia.Trim();
        if (referencia.Length is 0 or > 50 || referencia.Any(char.IsControl))
        {
            TempData["Error"] = "La referencia SINPE no es válida.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
        }

        var (tipoContenido, extension) = await DetectarImagenAsync(modelo.Archivo, HttpContext.RequestAborted);
        if (tipoContenido is null)
        {
            TempData["Error"] = "El archivo debe ser una imagen JPG, PNG o WebP válida.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
        }

        string? nombreArchivo = null;
        try
        {
            await using var stream = modelo.Archivo.OpenReadStream();
            nombreArchivo = await almacenamiento.GuardarAsync(stream, tipoContenido, extension, HttpContext.RequestAborted);
            await compra.RegistrarComprobanteAsync(modelo.Codigo, referencia, nombreArchivo);
            TempData["Mensaje"] = "Comprobante recibido. Revisaremos el pago manualmente.";
        }
        catch (SqlException ex)
        {
            if (nombreArchivo is not null)
                await IntentarEliminarArchivoAsync(nombreArchivo);

            if (ex.Number is 50003 or 2601 or 2627)
            {
                logger.LogInformation(ex, "No se pudo registrar el comprobante del pedido.");
                TempData["Error"] = ex.Number == 50003
                    ? "El plazo del pedido venció o ya no admite comprobantes. Contactá a la tienda si necesitás ayuda."
                    : "La referencia SINPE ya fue utilizada. Revisá la referencia de tu comprobante.";
                return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
            }

            throw;
        }
        catch (RequestFailedException ex)
        {
            logger.LogError(ex, "Azure Blob Storage no pudo guardar el comprobante del pedido.");
            TempData["Error"] = "No se pudo guardar la imagen en este momento. Intentá nuevamente.";
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "La configuración de Azure Blob Storage está incompleta.");
            TempData["Error"] = "El almacenamiento de comprobantes no está configurado. Contactá a la tienda.";
        }

        return RedirectToAction(nameof(Confirmacion), new { codigo = modelo.Codigo });
    }

    private async Task<(string? TipoContenido, string Extension)> DetectarImagenAsync(IFormFile archivo, CancellationToken cancellationToken)
    {
        if (archivo.Length < 12)
            return (null, "");

        var firma = new byte[12];
        await using var stream = archivo.OpenReadStream();
        await stream.ReadExactlyAsync(firma, cancellationToken);
        if (firma[0] == 0xFF && firma[1] == 0xD8 && firma[2] == 0xFF)
            return ("image/jpeg", ".jpg");
        if (firma.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ("image/png", ".png");
        if (firma.AsSpan(0, 4).SequenceEqual("RIFF"u8) && firma.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return ("image/webp", ".webp");
        return (null, "");
    }

    private async Task IntentarEliminarArchivoAsync(string nombreArchivo)
    {
        try
        {
            await almacenamiento.EliminarAsync(nombreArchivo, CancellationToken.None);
        }
        catch (RequestFailedException ex)
        {
            logger.LogError(ex, "No se pudo limpiar el archivo huérfano {Archivo} de Azure Blob Storage.", nombreArchivo);
        }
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
