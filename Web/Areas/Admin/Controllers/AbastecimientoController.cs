using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AbastecimientoController(IAbastecimientoBL datos) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Proveedores() => Ok(await datos.ProveedoresAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarProveedor(string nombre, string? contacto, bool? activo, int proveedorId = 0)
    {
        if (!ModelState.IsValid || activo is null) return BadRequest("Revisá los datos del proveedor.");
        try
        {
            var id = await datos.GuardarProveedorAsync(new(proveedorId, nombre, contacto, activo.Value));
            return id.HasValue ? Ok(new { proveedorId = id.Value }) : NotFound();
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict("El proveedor ya existe."); }
    }

    [HttpGet]
    public async Task<IActionResult> Compras(int? proveedorId, int pagina = 1)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try { return Ok(await datos.ComprasAsync(proveedorId, pagina)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int compraId)
    {
        if (compraId < 1) return BadRequest();
        var filas = await datos.DetalleAsync(compraId);
        return filas.Any() ? Ok(filas) : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(128 * 1024)]
    public async Task<IActionResult> Recibir([FromBody] Recepcion compra)
    {
        if (!ModelState.IsValid || compra is null) return BadRequest(ModelState);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var admin)) return Forbid();
        try { return Ok(await datos.RecibirAsync(compra, admin)); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (SqlException ex) when (ex.Number == 51100) { return Forbid(); }
        catch (SqlException ex) when (ex.Number == 51111) { return Conflict("La referencia ya tiene otro detalle."); }
        catch (SqlException ex) when (ex.Number is 51110 or >= 51112 and <= 51115) { return BadRequest(ex.Message); }
    }
}
