using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Web.Controllers;

public class CatalogoController(ICatalogoBL catalogo, ILogger<CatalogoController> logger) : Controller
{
    public async Task<IActionResult> Index(int? marca)
    {
        try
        {
            return View(await catalogo.Listar(marca));
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "No se pudo consultar el catálogo desde SQL Server.");
            ViewData["Error"] = "No se pudo conectar a SQL Server. Inicia el servicio MSSQLSERVER y ejecuta los scripts de BaseDeDatos.";
            return View(Array.Empty<ProductoCatalogo>());
        }
    }
}
