using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RentabilidadController(IRentabilidadBL rentabilidad, IInventarioBL inventario) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, int? marcaId)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (marcaId.HasValue && !(await inventario.ListarMarcasAsync()).Any(m => m.Id == marcaId))
            return BadRequest("La marca seleccionada no existe.");
        var fin = (hasta ?? DateTime.UtcNow.AddHours(-6)).Date;
        if (fin.Year < 1900) return BadRequest("Fecha inválida.");
        try { return Ok(await rentabilidad.ReporteAsync(desde ?? fin.AddDays(-29), fin, marcaId)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Gastos(DateTime desde, DateTime hasta)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try { return Ok(await rentabilidad.GastosAsync(desde, hasta)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarGasto([FromForm] GastoNuevo gasto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var admin)) return Forbid();
        try { return Ok(new { gastoId = await rentabilidad.GuardarGastoAsync(gasto, admin) }); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (SqlException ex) when (ex.Number == 51100) { return Forbid(); }
        catch (SqlException ex) when (ex.Number is 51103 or 51104) { return BadRequest("Revisá la fecha y el egreso de caja."); }
        catch (SqlException ex) when (ex.Number is 51102 or 2601 or 2627) { return Conflict("El intento o egreso ya está registrado."); }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnularGasto(long gastoId, string motivo)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var admin)) return Forbid();
        try { return await rentabilidad.AnularGastoAsync(gastoId, motivo, admin) ? NoContent() : Conflict(); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Historial(int productoId)
    {
        if (productoId < 1) return BadRequest();
        var historial = await rentabilidad.HistorialAsync(productoId);
        return historial is null ? NotFound() : Ok(historial);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Costo(int productoId, decimal? costo)
    {
        if (!ModelState.IsValid || costo is null) return BadRequest("Indicá el costo de adquisición.");
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var admin)) return Forbid();
        try
        {
            await rentabilidad.RegistrarCostoAsync(productoId, costo.Value, admin);
            return NoContent();
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (SqlException ex) when (ex.Number == 51101) { return NotFound(); }
        catch (SqlException ex) when (ex.Number == 51100) { return Forbid(); }
    }
}
