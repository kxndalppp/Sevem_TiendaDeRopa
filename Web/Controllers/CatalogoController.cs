using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Web.Controllers;

public class CatalogoController(ICatalogoBL catalogo, ICuentaClienteBL cuentas, IContenidoTiendaBL contenido, ILogger<CatalogoController> logger, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index(int? marca = null, string? q = null, string? orden = null, string? talla = null, string? color = null,
        bool disponible = false, decimal? precioMin = null, decimal? precioMax = null, bool exclusivo = false,
        string? categoria = null, bool soloAgotados = false, string? tipoProducto = null, string? estadoPrenda = null,
        string? marcaOriginal = null, string? epocaEstilo = null, int pagina = 1)
    {
        var busqueda = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        categoria = string.IsNullOrWhiteSpace(categoria) ? null : categoria.Trim();
        tipoProducto = tipoProducto is "SegundaMano" or "MarcaPropia" ? tipoProducto : null;
        estadoPrenda = estadoPrenda is "Nuevo con etiqueta" or "Excelente" or "Muy bueno" or "Bueno" or "Con detalles" or "Sin especificar" ? estadoPrenda : null;
        marcaOriginal = string.IsNullOrWhiteSpace(marcaOriginal) ? null : marcaOriginal.Trim();
        epocaEstilo = string.IsNullOrWhiteSpace(epocaEstilo) ? null : epocaEstilo.Trim();
        pagina = Math.Max(1, pagina);
        var ordenValidado = orden is "precio-menor" or "precio-mayor" or "novedades" ? orden : "recientes";
        ViewData["Marca"] = marca;
        ViewData["Busqueda"] = busqueda;
        ViewData["Orden"] = ordenValidado;
        ViewData["Talla"] = talla;
        ViewData["Color"] = color;
        ViewData["Disponible"] = disponible;
        ViewData["PrecioMin"] = precioMin;
        ViewData["PrecioMax"] = precioMax;
        ViewData["Exclusivo"] = exclusivo;
        ViewData["Categoria"] = categoria;
        ViewData["SoloAgotados"] = soloAgotados;
        ViewData["TipoProducto"] = tipoProducto;
        ViewData["EstadoPrenda"] = estadoPrenda;
        ViewData["MarcaOriginal"] = marcaOriginal;
        ViewData["EpocaEstilo"] = epocaEstilo;

        try
        {
            const int tamanoPagina = 24;
            var paginaCatalogo = await catalogo.ListarPaginaAsync(marca, busqueda, ordenValidado, talla, color, disponible, precioMin, precioMax, exclusivo, categoria, soloAgotados, tipoProducto, estadoPrenda, marcaOriginal, epocaEstilo, pagina, tamanoPagina);
            var totalPaginas = Math.Max(1, (int)Math.Ceiling(paginaCatalogo.Total / (double)tamanoPagina));
            if (pagina > totalPaginas)
            {
                pagina = totalPaginas;
                paginaCatalogo = await catalogo.ListarPaginaAsync(marca, busqueda, ordenValidado, talla, color, disponible, precioMin, precioMax, exclusivo, categoria, soloAgotados, tipoProducto, estadoPrenda, marcaOriginal, epocaEstilo, pagina, tamanoPagina);
            }
            ViewData["Pagina"] = pagina;
            ViewData["Paginas"] = totalPaginas;
            ViewData["TotalProductos"] = paginaCatalogo.Total;
            var productos = paginaCatalogo.Productos.ToList();
            if (marca is null && categoria is null && !soloAgotados && busqueda is null && pagina == 1)
            {
                var masVendidos = (await catalogo.ListarMasVendidos(8)).ToList();
                if (masVendidos.Count == 0)
                {
                    var paginaSinFiltros = ordenValidado == "recientes" && talla is null && color is null &&
                        !disponible && precioMin is null && precioMax is null && !exclusivo &&
                        tipoProducto is null && estadoPrenda is null && marcaOriginal is null && epocaEstilo is null;
                    masVendidos = paginaSinFiltros
                        ? productos.Take(8).ToList()
                        : (await catalogo.ListarPaginaAsync(null, null, "recientes", null, null, false,
                            null, null, false, null, false, null, null, null, null, 1, 8)).Productos.ToList();
                }
                ViewData["MasVendidos"] = masVendidos;
                ViewData["Novedades"] = (await catalogo.ListarNovedades(8)).ToList();
                ViewData["UltimasUnidades"] = (await catalogo.ListarUltimasUnidades(8)).ToList();
                var recientesIds = LeerProductosRecientes();
                ViewData["Recientes"] = (await catalogo.ListarRecientes(recientesIds, 8)).ToList();
            }
            var favoritos = new HashSet<int>();
            if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
                favoritos = (await cuentas.ListarIdsFavoritosAsync(usuarioId)).ToHashSet();
            ViewData["Favoritos"] = favoritos;
            var marcas = (await contenido.ListarMarcasAsync()).ToList();
            ViewData["Marcas"] = marcas;
            var nombreMarca = marcas.SingleOrDefault(item => item.Id == marca)?.Nombre;
            ViewData["CatalogTitle"] = soloAgotados ? "Prendas agotadas" : categoria ?? nombreMarca ?? "Sevem × rag3sh!t | Tienda";
            ViewData["CatalogDescription"] = soloAgotados
                ? "Consultá las prendas agotadas y descubrí otras opciones de Sevem y rag3sh!t."
                : categoria is not null ? $"Explorá prendas de {categoria} en Sevem y rag3sh!t." : $"Descubrí prendas de {nombreMarca ?? "Sevem y rag3sh!t"} en Costa Rica.";
            ViewData["BannersInicio"] = (await contenido.ListarBannersAsync(true)).Select(banner =>
            {
                if (!string.IsNullOrWhiteSpace(banner.Enlace)
                    && !Url.IsLocalUrl(banner.Enlace)
                    && (!Uri.TryCreate(banner.Enlace, UriKind.Absolute, out var enlace)
                        || enlace.Scheme is not ("http" or "https")))
                    banner.Enlace = null;
                return banner;
            }).ToList();
            var selecciones = await contenido.ListarSeleccionesInicioAsync();
            ViewData["SeleccionesInicio"] = selecciones;
            var idsPortada = selecciones.Where(item => item.Tipo == "Producto").Select(item => item.ReferenciaId).ToArray();
            var productosPortada = (await catalogo.ListarRecientes(idsPortada, 12)).ToDictionary(producto => producto.ProductoId);
            ViewData["ProductosPortada"] = idsPortada.Where(productosPortada.ContainsKey).Select(id => productosPortada[id]).ToList();
            return View("Index", productos);
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "No se pudo consultar el catálogo desde SQL Server.");
            ViewData["Error"] = "No se pudo conectar a SQL Server. Inicia el servicio MSSQLSERVER y ejecuta los scripts de BaseDeDatos.";
            return View("Index", Array.Empty<ProductoCatalogo>());
        }
    }

    [HttpGet("Catalogo/Marca/{id:int}")]
    public async Task<IActionResult> Marca(int id, int pagina = 1)
    {
        if (id < 1)
            return BadRequest();
        var marca = (await contenido.ListarMarcasAsync()).SingleOrDefault(item => item.Id == id);
        if (marca is null)
            return NotFound();
        var perfil = await contenido.ObtenerContenidoMarcaAsync(id) ?? new ContenidoMarca { MarcaId = id };
        if (!string.IsNullOrWhiteSpace(perfil.ImagenPortadaUrl)
            && (!Uri.TryCreate(perfil.ImagenPortadaUrl, UriKind.Absolute, out var imagen)
                || imagen.Scheme is not ("http" or "https")))
            perfil.ImagenPortadaUrl = null;
        pagina = Math.Max(1, pagina);
        const int tamanoPagina = 24;
        var productos = await catalogo.ListarPaginaAsync(id, null, "recientes", null, null, false, null, null, false, null, false,
            null, null, null, null, pagina, tamanoPagina);
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(productos.Total / (double)tamanoPagina));
        if (pagina > totalPaginas)
        {
            pagina = totalPaginas;
            productos = await catalogo.ListarPaginaAsync(id, null, "recientes", null, null, false, null, null, false, null, false,
                null, null, null, null, pagina, tamanoPagina);
        }
        ViewData["CatalogTitle"] = $"{marca.Nombre} | SEVEM × RAG3SH!T";
        ViewData["CatalogDescription"] = string.IsNullOrWhiteSpace(perfil.Eslogan)
            ? $"Descubrí la propuesta y las prendas de {marca.Nombre} en SEVEM × RAG3SH!T."
            : perfil.Eslogan;
        return View(new Web.Models.MarcaCatalogoViewModel
        {
            Marca = marca,
            Contenido = perfil,
            Productos = productos.Productos,
            Pagina = pagina,
            Paginas = totalPaginas
        });
    }

    [HttpGet]
    public async Task<IActionResult> Agotados(int pagina = 1) => await Index(soloAgotados: true, pagina: pagina);

    [HttpGet]
    public async Task<IActionResult> Categoria(string categoria, int pagina = 1)
    {
        if (string.IsNullOrWhiteSpace(categoria)) return BadRequest();
        return await Index(categoria: categoria, pagina: pagina);
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var urls = new List<string> { $"{baseUrl}/", $"{baseUrl}/Catalogo/Ayuda", $"{baseUrl}/Catalogo/Agotados" };
        var paginasPublicadas = await contenido.ListarPaginasInformativasAsync();
        if (paginasPublicadas.Any(pagina => pagina.Clave == "cambios" && pagina.Activa)) urls.Add($"{baseUrl}/Catalogo/Devoluciones");
        if (paginasPublicadas.Any(pagina => pagina.Clave == "terminos" && pagina.Activa)) urls.Add($"{baseUrl}/Catalogo/Terminos");
        if (paginasPublicadas.Any(pagina => pagina.Clave == "privacidad" && pagina.Activa)) urls.Add($"{baseUrl}/Catalogo/Privacidad");
        foreach (var marca in await contenido.ListarMarcasAsync())
            urls.Add($"{baseUrl}/Catalogo/Marca/{marca.Id}");
        var pagina = 1;
        (IReadOnlyList<ProductoCatalogo> Productos, int Total) resultado;
        do
        {
            resultado = await catalogo.ListarPaginaAsync(null, null, "recientes", null, null, false, null, null, false, null, false, null, null, null, null, pagina++, 48);
            urls.AddRange(resultado.Productos.Select(producto => $"{baseUrl}/Compra/Producto/{producto.ProductoId}"));
        } while ((pagina - 1) * 48 < resultado.Total);
        var xml = new System.Text.StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        foreach (var url in urls.Distinct())
            xml.Append("<url><loc>").Append(System.Security.SecurityElement.Escape(url)).Append("</loc></url>");
        xml.Append("</urlset>");
        return Content(xml.ToString(), "application/xml; charset=utf-8");
    }

    [HttpGet]
    public async Task<IActionResult> Coleccion(int id)
    {
        if (id < 1)
            return BadRequest();
        var coleccion = (await contenido.ListarColeccionesAsync(true)).SingleOrDefault(item => item.ColeccionId == id);
        if (coleccion is null)
            return NotFound();
        var ids = coleccion.ProductosIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(valor => int.TryParse(valor, out var productoId) ? productoId : 0)
            .Where(productoId => productoId > 0)
            .Take(20)
            .ToArray();
        var productos = (await catalogo.ListarRecientes(ids, 12)).ToDictionary(producto => producto.ProductoId);
        var productosOrdenados = ids.Where(productos.ContainsKey).Select(productoId => productos[productoId]).ToList();
        return View(new Web.Models.ColeccionCatalogoViewModel { Coleccion = coleccion, Productos = productosOrdenados });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuscribirseLanzamiento(Web.Models.SuscripcionLanzamientoViewModel modelo)
    {
        if (!ModelState.IsValid || !modelo.AceptaNotificacion)
        {
            TempData["ErrorSuscripcion"] = "Ingresá un correo válido y aceptá recibir el aviso por correo.";
            return RedirectToAction(nameof(Coleccion), new { id = modelo.ColeccionId });
        }
        var guardada = await contenido.GuardarSuscripcionLanzamientoAsync(modelo.ColeccionId, modelo.Correo);
        TempData[guardada ? "MensajeSuscripcion" : "ErrorSuscripcion"] = guardada
            ? "Listo. Te avisaremos por correo cuando se publique el lanzamiento."
            : "Esta colección ya no acepta suscripciones.";
        return RedirectToAction(nameof(Coleccion), new { id = modelo.ColeccionId });
    }

    [HttpGet]
    public async Task<IActionResult> Sugerencias(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Json(Array.Empty<object>());
        var productos = await catalogo.BuscarSugerencias(q.Trim(), 8);
        return Json(productos.Select(p => new
        {
            id = p.ProductoId,
            nombre = p.Nombre,
            marca = p.Marca,
            precio = p.Precio,
            imagen = p.Imagen
        }));
    }

    private IReadOnlyList<int> LeerProductosRecientes()
    {
        if (!Request.Cookies.TryGetValue("ProductosRecientes", out var valor))
            return [];
        return valor.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .Take(12)
            .ToList();
    }

    [HttpGet]
    public Task<IActionResult> Devoluciones() => ObtenerPaginaInformativaAsync("cambios", "Cambios y devoluciones");

    [HttpGet]
    public Task<IActionResult> Terminos() => ObtenerPaginaInformativaAsync("terminos", "Términos y condiciones");

    [HttpGet]
    public Task<IActionResult> Privacidad() => ObtenerPaginaInformativaAsync("privacidad", "Política de privacidad");

    private async Task<IActionResult> ObtenerPaginaInformativaAsync(string clave, string tituloPredeterminado)
    {
        var pagina = await contenido.ObtenerPaginaInformativaAsync(clave, true)
            ?? new PaginaInformativa { Clave = clave, Titulo = tituloPredeterminado, Contenido = "" };
        var viewModel = new Web.Models.PaginaInformativaPublicaViewModel
        {
            Pagina = pagina,
            Descripcion = $"{pagina.Titulo} de SEVEM × RAG3SH!T. Información para clientes."
        };
        return View("PaginaInformativa", viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Ayuda()
    {
        var whatsapp = configuration["Contacto:WhatsApp"]?.Trim();
        var correo = configuration["Contacto:Correo"]?.Trim();
        if (!string.IsNullOrWhiteSpace(whatsapp)) ViewData["WhatsApp"] = whatsapp;
        if (!string.IsNullOrWhiteSpace(correo)) ViewData["Correo"] = correo;
        ViewData["PreguntasFrecuentes"] = await contenido.ListarPreguntasFrecuentesAsync(true);
        return View();
    }
}
