using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuditoriaController(IAuditoriaDA datos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? administradorId, long? antesDe)
    {
        if (!ModelState.IsValid || administradorId is <= 0 || antesDe is <= 0) return BadRequest();
        return Ok(await datos.ConsultarAsync(administradorId, antesDe));
    }
}
