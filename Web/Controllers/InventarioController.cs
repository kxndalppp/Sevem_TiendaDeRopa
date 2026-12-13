using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.Models;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class InventarioController(IInventarioBL inventario) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Categorias = await inventario.ListarCategoriasAsync();
        return View(await inventario.ListarProductosAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarCategoria(string? nombre)
    {
        var categoria = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(categoria) || categoria.Length > 50)
        {
            TempData["Error"] = "La categoría debe tener entre 1 y 50 caracteres.";
            return RedirectToAction(nameof(Index));
        }

        var agregada = await inventario.AgregarCategoriaAsync(categoria);
        TempData[agregada ? "Mensaje" : "Error"] = agregada
            ? "Categoría agregada."
            : "Ya existe una categoría con ese nombre.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Historial(int pagina = 1)
    {
        const int cantidadPorPagina = 50;
        pagina = Math.Max(1, pagina);
        var cantidadMovimientos = await inventario.ContarMovimientosAsync();
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(cantidadMovimientos / (double)cantidadPorPagina));
        if (pagina > totalPaginas)
            pagina = totalPaginas;

        return View(new HistorialInventarioViewModel
        {
            Movimientos = (await inventario.ListarMovimientosAsync(pagina, cantidadPorPagina)).ToList(),
            Pagina = pagina,
            TotalPaginas = totalPaginas
        });
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        await CargarOpcionesAsync();
        return View("Editar", new ProductoInventarioViewModel());
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var producto = await inventario.ObtenerProductoAsync(id);
        if (producto is null)
            return NotFound();

        await CargarOpcionesAsync();
        return View(new ProductoInventarioViewModel
        {
            ProductoId = producto.ProductoId,
            MarcaId = producto.MarcaId,
            CategoriaId = producto.CategoriaId,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            Precio = producto.Precio,
            Imagen = producto.Imagen
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(ProductoInventarioViewModel modelo)
    {
        if (!string.IsNullOrWhiteSpace(modelo.Imagen) &&
            (!Uri.TryCreate(modelo.Imagen, UriKind.Absolute, out var imagenUri) ||
             (imagenUri.Scheme != Uri.UriSchemeHttps && imagenUri.Scheme != Uri.UriSchemeHttp)))
        {
            ModelState.AddModelError(nameof(modelo.Imagen), "Usá una URL completa que empiece con http:// o https://.");
        }

        var marcas = await inventario.ListarMarcasAsync();
        var categorias = await inventario.ListarCategoriasAsync();
        if (!marcas.Any(x => x.Id == modelo.MarcaId))
            ModelState.AddModelError(nameof(modelo.MarcaId), "Seleccioná una marca válida.");
        if (!categorias.Any(x => x.Id == modelo.CategoriaId))
            ModelState.AddModelError(nameof(modelo.CategoriaId), "Seleccioná una categoría válida.");

        if (!ModelState.IsValid)
        {
            PrepararOpciones(marcas, categorias);
            return View("Editar", modelo);
        }

        var productoId = await inventario.GuardarProductoAsync(new ProductoInventario
        {
            ProductoId = modelo.ProductoId,
            MarcaId = modelo.MarcaId,
            CategoriaId = modelo.CategoriaId,
            Nombre = modelo.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(modelo.Descripcion) ? null : modelo.Descripcion.Trim(),
            Precio = modelo.Precio,
            Imagen = string.IsNullOrWhiteSpace(modelo.Imagen) ? null : modelo.Imagen.Trim()
        });

        if (productoId == 0)
            return NotFound();

        TempData["Mensaje"] = "Producto guardado. Ahora podés administrar sus variantes y stock.";
        return RedirectToAction(nameof(Variantes), new { id = productoId });
    }

    [HttpGet]
    public async Task<IActionResult> Variantes(int id)
    {
        var producto = await inventario.ObtenerProductoAsync(id);
        if (producto is null)
            return NotFound();

        ViewBag.Variantes = await inventario.ListarVariantesAsync(id);
        return View(producto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarVariante(VarianteInventarioViewModel modelo)
    {
        var producto = await inventario.ObtenerProductoAsync(modelo.ProductoId);
        if (producto is null)
            return NotFound();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá talla, color y cantidad de stock.";
            return RedirectToAction(nameof(Variantes), new { id = modelo.ProductoId });
        }

        var agregada = await inventario.AgregarVarianteAsync(
            modelo.ProductoId, modelo.Talla.Trim(), modelo.Color.Trim(), modelo.Stock);
        TempData[agregada ? "Mensaje" : "Error"] = agregada
            ? "Variante agregada."
            : "Esa combinación de talla y color ya existe, o el producto está inactivo.";
        return RedirectToAction(nameof(Variantes), new { id = modelo.ProductoId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AjustarStock(AjustarStockViewModel modelo)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var ajustado = await inventario.AjustarStockAsync(modelo.ProductoId, modelo.VarianteId, modelo.Stock);
        if (!ajustado)
            return NotFound();

        TempData["Mensaje"] = "Stock actualizado y registrado en el historial.";
        return RedirectToAction(nameof(Variantes), new { id = modelo.ProductoId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var desactivado = await inventario.DesactivarProductoAsync(id);
        if (!desactivado)
            return NotFound();

        TempData["Mensaje"] = "Producto desactivado; se conserva su historial y sus pedidos.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarOpcionesAsync()
    {
        PrepararOpciones(await inventario.ListarMarcasAsync(), await inventario.ListarCategoriasAsync());
    }

    private void PrepararOpciones(IEnumerable<OpcionInventario> marcas, IEnumerable<OpcionInventario> categorias)
    {
        ViewBag.Marcas = new SelectList(marcas, "Id", "Nombre");
        ViewBag.Categorias = new SelectList(categorias, "Id", "Nombre");
    }
}
