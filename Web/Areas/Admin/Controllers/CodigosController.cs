using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Areas.Admin.Services;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CodigosController(IInventarioBL inventario) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Etiqueta(int varianteId, string formato = "barras")
    {
        if (varianteId <= 0 || formato is not ("barras" or "qr")) return BadRequest();
        if (await inventario.BuscarVarianteAsync(varianteId) is null) return NotFound();
        return File(CodigoVariante.Etiqueta(varianteId, formato == "qr"), "image/png",
            $"{CodigoVariante.Texto(varianteId)}-{formato}.png");
    }

    [HttpGet]
    public async Task<IActionResult> Consultar(string? codigo)
    {
        if (!CodigoVariante.Leer(codigo, out var id)) return BadRequest("Código de variante inválido.");
        var variante = await inventario.BuscarVarianteAsync(id);
        if (variante is null) return NotFound();
        return Ok(new { codigo = CodigoVariante.Texto(id), disponible = variante.Stock > 0, variante });
    }
}
