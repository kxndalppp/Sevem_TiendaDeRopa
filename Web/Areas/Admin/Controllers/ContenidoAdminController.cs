using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Models;
using Web.Services;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class ContenidoAdminController(
    IContenidoTiendaBL contenido,
    IInventarioBL inventario,
    IReviewImageStorage imageStorage,
    IEmailSender emailSender) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var bannersTask = contenido.ListarBannersAsync(false);
        var coleccionesTask = contenido.ListarColeccionesAsync(false);
        var marcasTask = contenido.ListarMarcasAsync();
        var categoriasTask = inventario.ListarCategoriasAsync();
        var productosTask = inventario.ListarProductosAsync(null, "publicado", null);
        var seleccionTask = contenido.ListarSeleccionesInicioAsync();
        var faqTask = contenido.ListarPreguntasFrecuentesAsync(false);
        var paginasTask = contenido.ListarPaginasInformativasAsync();
        await Task.WhenAll(bannersTask, coleccionesTask, marcasTask, categoriasTask, productosTask, seleccionTask, faqTask, paginasTask);
        var marcas = (await marcasTask).ToList();
        var contenidosMarcaTasks = marcas.Select(marca => contenido.ObtenerContenidoMarcaAsync(marca.Id)).ToArray();
        await Task.WhenAll(contenidosMarcaTasks);
        return View(new ContenidoAdminViewModel
        {
            Banners = await bannersTask,
            Colecciones = await coleccionesTask,
            Marcas = marcas,
            ContenidosMarcas = contenidosMarcaTasks.Select(task => task.Result).Where(perfil => perfil is not null).Cast<ContenidoMarca>().ToList(),
            Categorias = (await categoriasTask).ToList(),
            Productos = (await productosTask).ToList(),
            Selecciones = await seleccionTask,
            PreguntasFrecuentes = await faqTask,
            PaginasInformativas = await paginasTask
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> GuardarBanner(BannerInicioViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá los datos del banner.";
            return RedirectToAction(nameof(Index));
        }
        if (!string.IsNullOrWhiteSpace(modelo.Enlace)
            && !Url.IsLocalUrl(modelo.Enlace)
            && (!Uri.TryCreate(modelo.Enlace, UriKind.Absolute, out var enlace)
                || enlace.Scheme is not ("http" or "https")))
            return BadRequest("El enlace del banner debe ser local o usar HTTPS/HTTP.");

        var banners = await contenido.ListarBannersAsync(false);
        var anterior = banners.SingleOrDefault(banner => banner.BannerId == modelo.BannerId);
        if (modelo.BannerId > 0 && anterior is null)
            return NotFound();
        var blobName = anterior?.ImagenBlobName;
        if (modelo.Imagen is not null)
        {
            if (!imageStorage.IsConfigured)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Configurá BlobStorage para cargar banners.");
            try
            {
                blobName = await imageStorage.UploadAsync(modelo.Imagen, HttpContext.RequestAborted);
            }
            catch (InvalidDataException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }
        if (string.IsNullOrWhiteSpace(blobName))
        {
            TempData["Error"] = "Seleccioná una imagen para el banner.";
            return RedirectToAction(nameof(Index));
        }

        var guardado = await contenido.GuardarBannerAsync(new BannerInicio
        {
            BannerId = modelo.BannerId,
            Titulo = modelo.Titulo.Trim(),
            Enlace = string.IsNullOrWhiteSpace(modelo.Enlace) ? null : modelo.Enlace.Trim(),
            ImagenBlobName = blobName,
            Orden = modelo.Orden,
            Activo = anterior?.Activo ?? true
        });
        if (!guardado)
        {
            if (modelo.Imagen is not null)
                await imageStorage.DeleteAsync(blobName, HttpContext.RequestAborted);
            return NotFound();
        }
        if (modelo.Imagen is not null && anterior is not null && anterior.ImagenBlobName != blobName)
            await imageStorage.DeleteAsync(anterior.ImagenBlobName, HttpContext.RequestAborted);
        TempData["Mensaje"] = "Banner guardado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarBanner(int bannerId, bool activo)
    {
        if (!await contenido.CambiarEstadoBannerAsync(bannerId, activo))
            return NotFound();
        TempData["Mensaje"] = activo ? "Banner activado." : "Banner desactivado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarColeccion(ColeccionViewModel modelo)
    {
        if (modelo.EsLanzamiento && !modelo.LanzamientoLocal.HasValue)
            ModelState.AddModelError(nameof(modelo.LanzamientoLocal), "Indicá fecha y hora del lanzamiento.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá los datos de la colección y la fecha del lanzamiento.";
            return RedirectToAction(nameof(Index));
        }
        if (modelo.Productos.Any(productoId => productoId < 1))
        {
            TempData["Error"] = "La selección contiene un producto inválido.";
            return RedirectToAction(nameof(Index));
        }
        var guardada = await contenido.GuardarColeccionAsync(new ColeccionTienda
        {
            ColeccionId = modelo.ColeccionId,
            Nombre = modelo.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(modelo.Descripcion) ? null : modelo.Descripcion.Trim(),
            Activa = modelo.Activa,
            Destacada = modelo.Destacada,
            Orden = modelo.Orden,
            EsLanzamiento = modelo.EsLanzamiento,
            LanzamientoEnUtc = modelo.EsLanzamiento && modelo.LanzamientoLocal.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(modelo.LanzamientoLocal.Value, DateTimeKind.Unspecified), TimeSpan.FromHours(-6)).UtcDateTime
                : null
        }, modelo.Productos.Distinct().ToArray());
        TempData[guardada ? "Mensaje" : "Error"] = guardada
            ? "Colección guardada."
            : "No se pudo guardar: revisá que el nombre sea único y los productos existan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarSelecciones(int[]? productos, int[]? categorias, int[]? colecciones)
    {
        var selecciones = (productos ?? []).Select(id => new SeleccionInicio { Tipo = "Producto", ReferenciaId = id })
            .Concat((categorias ?? []).Select(id => new SeleccionInicio { Tipo = "Categoria", ReferenciaId = id }))
            .Concat((colecciones ?? []).Select(id => new SeleccionInicio { Tipo = "Coleccion", ReferenciaId = id }))
            .GroupBy(item => (item.Tipo, item.ReferenciaId)).Select(group => group.First()).ToList();
        var guardadas = await contenido.GuardarSeleccionesInicioAsync(selecciones);
        TempData[guardadas ? "Mensaje" : "Error"] = guardadas
            ? "La selección de la portada se guardó."
            : "No se pudo guardar: seleccioná hasta 24 elementos publicados o activos.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarPreguntaFrecuente(PreguntaFrecuenteInputViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá la pregunta, la respuesta y el orden.";
            return RedirectToAction(nameof(Index));
        }
        var guardada = await contenido.GuardarPreguntaFrecuenteAsync(new PreguntaFrecuente
        {
            PreguntaId = modelo.PreguntaId,
            Pregunta = modelo.Pregunta.Trim(),
            Respuesta = modelo.Respuesta.Trim(),
            Orden = modelo.Orden,
            Activa = modelo.Activa
        });
        TempData[guardada ? "Mensaje" : "Error"] = guardada ? "Pregunta frecuente guardada." : "La pregunta ya no existe; actualizá el panel e intentá de nuevo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPreguntaFrecuente(int preguntaId, bool activa)
    {
        if (preguntaId < 1) return BadRequest();
        if (!await contenido.CambiarEstadoPreguntaFrecuenteAsync(preguntaId, activa)) return NotFound();
        TempData["Mensaje"] = activa ? "Pregunta publicada." : "Pregunta desactivada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarPreguntaFrecuente(int preguntaId)
    {
        if (preguntaId < 1) return BadRequest();
        if (!await contenido.EliminarPreguntaFrecuenteAsync(preguntaId)) return NotFound();
        TempData["Mensaje"] = "Pregunta eliminada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarPaginaInformativa(PaginaInformativaInputViewModel modelo)
    {
        var clavesValidas = new HashSet<string>(["cambios", "terminos", "privacidad", "guia-tallas"], StringComparer.Ordinal);
        if (!ModelState.IsValid || !clavesValidas.Contains(modelo.Clave))
        {
            TempData["Error"] = "Revisá los datos de la página informativa.";
            return RedirectToAction(nameof(Index));
        }
        var guardada = await contenido.GuardarPaginaInformativaAsync(new PaginaInformativa
        {
            Clave = modelo.Clave,
            Titulo = modelo.Titulo.Trim(),
            Contenido = modelo.Contenido.Trim(),
            Activa = modelo.Activa
        });
        TempData[guardada ? "Mensaje" : "Error"] = guardada
            ? modelo.Activa ? "Página guardada y publicada." : "Página guardada como no publicada."
            : "No se encontró la página informativa. Aplicá la migración de contenido público y volvé a intentar.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarMarca(MarcaViewModel modelo)
    {
        if (!ModelState.IsValid
            || (!string.IsNullOrWhiteSpace(modelo.ImagenPortadaUrl)
                && (!Uri.TryCreate(modelo.ImagenPortadaUrl, UriKind.Absolute, out var imagen)
                    || imagen.Scheme is not ("http" or "https"))))
        {
            TempData["Error"] = "Revisá el nombre, la historia, el eslogan y la URL de portada de la marca.";
            return RedirectToAction(nameof(Index));
        }
        var guardada = await contenido.GuardarMarcaAsync(modelo.MarcaId, modelo.Nombre);
        if (guardada)
        {
            var marcas = await contenido.ListarMarcasAsync();
            var marca = marcas.SingleOrDefault(item => item.Nombre.Equals(modelo.Nombre.Trim(), StringComparison.OrdinalIgnoreCase));
            if (marca is not null)
            {
                modelo.MarcaId = marca.Id;
                guardada = await contenido.GuardarContenidoMarcaAsync(new ContenidoMarca
                {
                    MarcaId = marca.Id,
                    Eslogan = string.IsNullOrWhiteSpace(modelo.Eslogan) ? null : modelo.Eslogan.Trim(),
                    Historia = string.IsNullOrWhiteSpace(modelo.Historia) ? null : modelo.Historia.Trim(),
                    ImagenPortadaUrl = string.IsNullOrWhiteSpace(modelo.ImagenPortadaUrl) ? null : modelo.ImagenPortadaUrl.Trim()
                });
            }
        }
        TempData[guardada ? "Mensaje" : "Error"] = guardada
            ? "Marca y página pública guardadas."
            : "No se pudo guardar: verificá que la marca exista y que su nombre no esté duplicado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarAvisosLanzamiento(int coleccionId)
    {
        if (coleccionId < 1)
            return BadRequest();
        var coleccion = (await contenido.ListarColeccionesAsync(false)).SingleOrDefault(item => item.ColeccionId == coleccionId);
        if (coleccion is null)
            return NotFound();
        if (!coleccion.EsLanzamiento || !coleccion.Activa)
        {
            TempData["Error"] = "La colección debe estar activa y marcada como lanzamiento.";
            return RedirectToAction(nameof(Index));
        }
        if (coleccion.LanzamientoEnUtc is not DateTime lanzamientoUtc || lanzamientoUtc > DateTime.UtcNow)
        {
            TempData["Error"] = "Los avisos se pueden enviar cuando llegue la fecha de lanzamiento.";
            return RedirectToAction(nameof(Index));
        }
        if (!emailSender.IsConfigured)
        {
            TempData["Error"] = "Configurá SMTP y Email:PublicBaseUrl antes de enviar avisos.";
            return RedirectToAction(nameof(Index));
        }

        var correos = await contenido.ListarSuscripcionesPendientesAsync(coleccionId);
        foreach (var correo in correos)
        {
            await emailSender.SendAsync(correo, $"Ya está disponible: {coleccion.Nombre}",
                $"La colección {coleccion.Nombre} ya está disponible en SEVEM × RAG3SH!T. Explorala en {emailSender.PublicBaseUri}Catalogo/Coleccion/{coleccionId}");
            if (!await contenido.MarcarAvisoLanzamientoEnviadoAsync(coleccionId, correo))
                throw new InvalidOperationException($"No se pudo registrar el aviso enviado a {correo} para la colección {coleccionId}.");
        }
        if (!await contenido.MarcarLanzamientoNotificadoAsync(coleccionId))
            throw new InvalidOperationException($"No se pudo registrar el envío de avisos de la colección {coleccionId}.");
        TempData["Mensaje"] = $"Se enviaron {correos.Count} aviso(s) de lanzamiento.";
        return RedirectToAction(nameof(Index));
    }
}
