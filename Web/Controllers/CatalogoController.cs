using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Web.Controllers;

public class CatalogoController(ICatalogoBL catalogo, ILogger<CatalogoController> logger, IConfiguration configuration) : Controller
{
    public async Task<IActionResult> Index(int? marca, string? q, string? orden)
    {
        var busqueda = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var ordenValidado = orden is "precio-menor" or "precio-mayor" ? orden : "recientes";
        ViewData["Marca"] = marca;
        ViewData["Busqueda"] = busqueda;
        ViewData["Orden"] = ordenValidado;

        try
        {
            return View(await catalogo.Listar(marca, busqueda, ordenValidado));
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "No se pudo consultar el catálogo desde SQL Server.");
            ViewData["Error"] = "No se pudo conectar a SQL Server. Inicia el servicio MSSQLSERVER y ejecuta los scripts de BaseDeDatos.";
            return View(Array.Empty<ProductoCatalogo>());
        }
    }

    [HttpGet]
    public IActionResult Ayuda()
    {
        var whatsapp = configuration["Contacto:WhatsApp"]?.Trim();
        var correo = configuration["Contacto:Correo"]?.Trim();
        if (!string.IsNullOrWhiteSpace(whatsapp)) ViewData["WhatsApp"] = whatsapp;
        if (!string.IsNullOrWhiteSpace(correo)) ViewData["Correo"] = correo;
        return View();
    }
}
