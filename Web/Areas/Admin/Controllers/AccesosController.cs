using System.Security.Claims;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccesosController(AccesosPanel accesos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Personal() => View(await accesos.ListarAsync());

    [HttpGet]
    public async Task<IActionResult> Index() => Ok(await accesos.ListarAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Asignar(int usuarioId, string perfil, string[]? concedidos, string[]? denegados)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)) return Forbid();
        try
        {
            return await accesos.ActualizarAsync(id,usuarioId,perfil,concedidos ?? [],denegados ?? [])
                ? NoContent() : Conflict("No se pudo actualizar esa cuenta.");
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }
}
