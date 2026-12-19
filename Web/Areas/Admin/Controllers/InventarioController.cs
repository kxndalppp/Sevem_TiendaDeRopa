using Abstracciones;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class InventarioController(IInventarioBL inventario) : Controller
{
    [HttpGet]
    public IActionResult Modelo(int id, [FromServices] Web.Services.ModelosPrenda modelos)
    {
        var archivo = modelos.Abrir(id);
        return archivo == null ? NotFound() : File(archivo, "model/gltf-binary");
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? marcaId, string? estado, string? busqueda)
    {
        var estados = new[] { "publicado", "borrador", "desactivado" };
        if (marcaId is < 1 || (!string.IsNullOrWhiteSpace(estado) && !estados.Contains(estado, StringComparer.Ordinal)))
            return BadRequest("El filtro de inventario no es válido.");
        busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();
        if (busqueda?.Length > 100)
            return BadRequest("La búsqueda no puede superar 100 caracteres.");

        var marcas = (await inventario.ListarMarcasAsync()).ToList();
        if (marcaId.HasValue && !marcas.Any(marca => marca.Id == marcaId.Value))
            return BadRequest("La marca seleccionada no existe.");

        return View(new InventarioIndexViewModel
        {
            Categorias = await inventario.ListarCategoriasAsync(),
            Productos = (await inventario.ListarProductosAsync(marcaId, estado, busqueda)).ToList(),
            Marcas = marcas,
            MarcaId = marcaId,
            Estado = estado,
            Busqueda = busqueda
        });
    }

    [HttpGet]
    public async Task<IActionResult> VentaPresencial()
    {
        var modelo = new VentaPresencialViewModel
        {
            IntentoId = Guid.NewGuid(),
            Variantes = (await inventario.ListarVariantesParaVentaAsync()).ToList()
        };
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VentaPresencial(VentaPresencialViewModel modelo)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var vendedor)) return Forbid();
        if (modelo.IntentoId == Guid.Empty) return BadRequest("Volvé a abrir la venta para generar un nuevo intento.");
        modelo.Items ??= [];

        var lineas = modelo.Items;
        if (lineas.Count is < 1 or > 30)
            ModelState.AddModelError(nameof(modelo.Items), "La venta debe incluir entre 1 y 30 prendas.");
        if (lineas.Any(item => item.Cantidad > 0) && lineas
                .Where(item => item.VarianteId > 0 && item.Cantidad > 0)
                .GroupBy(item => item.VarianteId)
                .Any(grupo => grupo.Sum(item => (long)item.Cantidad) > 100))
        {
            ModelState.AddModelError(nameof(modelo.Items), "La cantidad total de una variante no puede superar 100 por venta.");
        }

        if (!ModelState.IsValid)
        {
            modelo.Variantes = (await inventario.ListarVariantesParaVentaAsync()).ToList();
            return View(modelo);
        }

        var itemsAgrupados = lineas
            .GroupBy(item => item.VarianteId)
            .Select(grupo => new ItemVentaInventario
            {
                VarianteId = grupo.Key,
                Cantidad = grupo.Sum(item => item.Cantidad)
            })
            .ToList();

        try
        {
            var repetida = await inventario.RegistrarVentaPresencialAsync(modelo.IntentoId, vendedor, modelo.MetodoPago, itemsAgrupados);
            TempData["Mensaje"] = repetida ? "Esta venta ya estaba registrada." : "Venta presencial registrada y stock actualizado correctamente.";
        }
        catch (SqlException ex) when (ex.Number == 51100) { return Forbid(); }
        catch (SqlException ex) when (ex.Number == 51120) { return BadRequest("Revisá los datos de la venta."); }
        catch (SqlException ex) when (ex.Number is 51121 or 51122) { return Conflict("Revisá la venta antes de repetir el cobro."); }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            ModelState.AddModelError(string.Empty, "No hay stock suficiente para completar la venta. Revisá las cantidades e intentá de nuevo.");
            modelo.Variantes = (await inventario.ListarVariantesParaVentaAsync()).ToList();
            return View(modelo);
        }
        catch (SqlException exception) when (exception.Number == 50013)
        {
            ModelState.AddModelError(string.Empty, "La caja de hoy ya fue cerrada. No se pueden registrar más ventas presenciales para esa fecha.");
            modelo.Variantes = (await inventario.ListarVariantesParaVentaAsync()).ToList();
            return View(modelo);
        }

        return RedirectToAction(nameof(VentaPresencial));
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
        return View("Editar", await CargarOpcionesAsync(new()));
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var producto = await inventario.ObtenerProductoAsync(id);
        if (producto is null)
            return NotFound();

        return View(await CargarOpcionesAsync(new ProductoInventarioViewModel
        {
            ProductoId = producto.ProductoId,
            MarcaId = producto.MarcaId,
            CategoriaId = producto.CategoriaId,
            Nombre = producto.Nombre,
            Descripcion = producto.Descripcion,
            Precio = producto.Precio,
            PrecioAnterior = producto.PrecioAnterior,
            Exclusivo = producto.Exclusivo,
            TipoProducto = producto.TipoProducto,
            EstadoPrenda = producto.EstadoPrenda,
            MarcaOriginal = producto.MarcaOriginal,
            EpocaEstilo = producto.EpocaEstilo,
            MedidasReales = producto.MedidasReales,
            DetallesEstado = producto.DetallesEstado,
            ReferenciaCalce = producto.ReferenciaCalce,
            EsPiezaUnica = producto.EsPiezaUnica,
            Publicado = producto.Publicado,
            Destacado = producto.Destacado,
            Imagenes = string.Join(Environment.NewLine, await inventario.ListarImagenesProductoAsync(id))
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(ProductoInventarioViewModel modelo, [FromServices] Web.Services.ModelosPrenda modelos,
        IFormFile? archivo3D, bool quitar3D = false)
    {
        var imagenes = (modelo.Imagenes ?? "")
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(imagen => !string.IsNullOrWhiteSpace(imagen))
            .ToList();
        if (imagenes.Count > 10)
            ModelState.AddModelError(nameof(modelo.Imagenes), "Podés agregar hasta 10 imágenes por producto.");
        foreach (var imagen in imagenes)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(imagen, @"^/img/hero/[a-zA-Z0-9_-]+\.(webp|png|jpe?g)$"))
                continue;
            if (imagen.Length > 400 || !Uri.TryCreate(imagen, UriKind.Absolute, out var imagenUri) ||
                (imagenUri.Scheme != Uri.UriSchemeHttps && imagenUri.Scheme != Uri.UriSchemeHttp))
            {
                ModelState.AddModelError(nameof(modelo.Imagenes), "Cada imagen debe tener una URL de hasta 400 caracteres que empiece con http:// o https://.");
                break;
            }
        }

        var marcas = await inventario.ListarMarcasAsync();
        var categorias = await inventario.ListarCategoriasAsync();
        if (!marcas.Any(x => x.Id == modelo.MarcaId))
            ModelState.AddModelError(nameof(modelo.MarcaId), "Seleccioná una marca válida.");
        if (!categorias.Any(x => x.Id == modelo.CategoriaId))
            ModelState.AddModelError(nameof(modelo.CategoriaId), "Seleccioná una categoría válida.");
        if (modelo.Destacado && !modelo.Publicado)
            ModelState.AddModelError(nameof(modelo.Destacado), "Publicá el producto antes de marcarlo como destacado.");
        if (modelo.TipoProducto is not ("SegundaMano" or "MarcaPropia"))
            ModelState.AddModelError(nameof(modelo.TipoProducto), "Seleccioná si es una prenda de segunda mano o de marca propia.");
        if (modelo.EstadoPrenda is not ("Sin especificar" or "Nuevo con etiqueta" or "Excelente" or "Muy bueno" or "Bueno" or "Con detalles"))
            ModelState.AddModelError(nameof(modelo.EstadoPrenda), "Seleccioná un estado válido.");
        if (modelo.TipoProducto == "MarcaPropia" && modelo.EsPiezaUnica)
            ModelState.AddModelError(nameof(modelo.EsPiezaUnica), "Una prenda de marca propia no se puede marcar como pieza única de segunda mano.");
        if (modelo.EsPiezaUnica && modelo.ProductoId > 0)
        {
            var productoExistente = await inventario.ObtenerProductoAsync(modelo.ProductoId);
            if (productoExistente is null) return NotFound();
            if (productoExistente.Stock > 1)
                ModelState.AddModelError(nameof(modelo.EsPiezaUnica), "Antes de marcarla como pieza única, ajustá el stock total del producto a una unidad como máximo.");
        }

        string? temporal = null;
        if (archivo3D != null && quitar3D)
            ModelState.AddModelError("archivo3D", "Elegí entre reemplazar el modelo o quitarlo.");
        if (ModelState.IsValid && archivo3D != null)
        {
            try { temporal = await modelos.PrepararAsync(archivo3D); }
            catch (InvalidDataException ex) { ModelState.AddModelError("archivo3D", ex.Message); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { ModelState.AddModelError("archivo3D", "No se pudo guardar el archivo. Revisá el almacenamiento."); }
        }
        if (!ModelState.IsValid)
        {
            PrepararOpciones(modelo, marcas, categorias);
            return View("Editar", modelo);
        }

        int productoId;
        try
        {
        productoId = await inventario.GuardarProductoAsync(new ProductoInventario
        {
            ProductoId = modelo.ProductoId,
            MarcaId = modelo.MarcaId,
            CategoriaId = modelo.CategoriaId,
            Nombre = modelo.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(modelo.Descripcion) ? null : modelo.Descripcion.Trim(),
            Precio = modelo.Precio,
            PrecioAnterior = modelo.PrecioAnterior,
            Exclusivo = modelo.Exclusivo,
            TipoProducto = modelo.TipoProducto,
            EstadoPrenda = modelo.EstadoPrenda,
            MarcaOriginal = string.IsNullOrWhiteSpace(modelo.MarcaOriginal) ? null : modelo.MarcaOriginal.Trim(),
            EpocaEstilo = string.IsNullOrWhiteSpace(modelo.EpocaEstilo) ? null : modelo.EpocaEstilo.Trim(),
            MedidasReales = string.IsNullOrWhiteSpace(modelo.MedidasReales) ? null : modelo.MedidasReales.Trim(),
            DetallesEstado = string.IsNullOrWhiteSpace(modelo.DetallesEstado) ? null : modelo.DetallesEstado.Trim(),
            ReferenciaCalce = string.IsNullOrWhiteSpace(modelo.ReferenciaCalce) ? null : modelo.ReferenciaCalce.Trim(),
            EsPiezaUnica = modelo.EsPiezaUnica,
            Publicado = modelo.Publicado,
            Destacado = modelo.Destacado,
            Imagenes = string.Join(Environment.NewLine, imagenes)
        });

        if (productoId == 0)
            return modelo.EsPiezaUnica ? Conflict("Revisá las unidades disponibles y reservadas de la pieza única.") : NotFound();
        try { modelos.Guardar(productoId, temporal, quitar3D); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TempData["Error"] = "Se guardó la prenda, pero no se pudo actualizar el modelo 3D.";
            return RedirectToAction(nameof(Editar), new { id = productoId });
        }
        }
        finally
        {
            if (temporal != null) System.IO.File.Delete(temporal);
        }

        TempData["Mensaje"] = modelo.Publicado
            ? "Producto publicado y guardado. Ahora podés administrar sus variantes y stock."
            : "Borrador guardado; no aparece en la tienda ni se puede comprar.";
        return RedirectToAction(nameof(Variantes), new { id = productoId });
    }

    [HttpGet]
    public async Task<IActionResult> Variantes(int id)
    {
        var producto = await inventario.ObtenerProductoAsync(id);
        if (producto is null)
            return NotFound();

        return View(new VariantesViewModel(producto, await inventario.ListarVariantesAsync(id)));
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

        if (producto.EsPiezaUnica && (producto.Stock + modelo.Stock) > 1)
        {
            TempData["Error"] = "Una pieza única admite una sola unidad de stock entre todas sus variantes.";
            return RedirectToAction(nameof(Variantes), new { id = modelo.ProductoId });
        }

        var agregada = await inventario.AgregarVarianteAsync(
            modelo.ProductoId, modelo.Talla.Trim(), modelo.Color.Trim(), modelo.Stock);
        TempData[agregada ? "Mensaje" : "Error"] = agregada
            ? "Variante agregada."
            : "Revisá la talla, el color, las reservas de piezas únicas y el estado del producto.";
        return RedirectToAction(nameof(Variantes), new { id = modelo.ProductoId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AjustarStock(AjustarStockViewModel modelo)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        var producto = await inventario.ObtenerProductoAsync(modelo.ProductoId);
        if (producto is null) return NotFound();
        if (producto.EsPiezaUnica)
        {
            var otrasUnidades = (await inventario.ListarVariantesAsync(modelo.ProductoId))
                .Where(variante => variante.VarianteId != modelo.VarianteId)
                .Sum(variante => variante.Stock);
            if (otrasUnidades + modelo.Stock > 1)
                return BadRequest("Una pieza única admite una sola unidad de stock total.");
        }

        var ajustado = await inventario.AjustarStockAsync(modelo.ProductoId, modelo.VarianteId, modelo.Stock, modelo.StockMinimo);
        if (!ajustado)
            return producto.EsPiezaUnica ? Conflict("Revisá las unidades disponibles y reservadas de la pieza única.") : NotFound();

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(int id)
    {
        if (!await inventario.ReactivarProductoAsync(id))
            return NotFound();

        TempData["Mensaje"] = "Producto reactivado. Su estado de publicación y stock se conservaron.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duplicar(int id)
    {
        var nuevoId = await inventario.DuplicarProductoAsync(id);
        if (nuevoId == 0)
            return NotFound();

        TempData["Mensaje"] = "Producto duplicado como borrador; las variantes se copiaron con stock cero.";
        return RedirectToAction(nameof(Editar), new { id = nuevoId });
    }

    private async Task<ProductoInventarioViewModel> CargarOpcionesAsync(ProductoInventarioViewModel modelo)
    {
        PrepararOpciones(modelo, await inventario.ListarMarcasAsync(), await inventario.ListarCategoriasAsync());
        return modelo;
    }

    private static void PrepararOpciones(ProductoInventarioViewModel modelo, IEnumerable<OpcionInventario> marcas, IEnumerable<OpcionInventario> categorias)
    {
        modelo.Marcas = new SelectList(marcas, "Id", "Nombre");
        modelo.Categorias = new SelectList(categorias, "Id", "Nombre");
    }
}
