using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Models;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class PromocionesController(ICompraBL compra) : Controller
{
    public sealed class Configuracion
    {
        public required DateOnly? ValidoHasta { get; init; }
        public required int? LimiteUsos { get; init; }
        public required int? LimitePorCliente { get; init; }
        public required bool PrimeraCompra { get; init; }
        public required int? DestinatarioId { get; init; }
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Reglas() => Ok(await compra.ListarCuponesAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarReglas(int cuponId, [FromBody] Configuracion modelo)
    {
        if (!ModelState.IsValid || modelo is null || cuponId < 1) return BadRequest();
        var reglas = new ReglasCupon(modelo.ValidoHasta?.ToDateTime(TimeOnly.MinValue), modelo.LimiteUsos,
            modelo.LimitePorCliente, modelo.PrimeraCompra, modelo.DestinatarioId);
        return await compra.GuardarReglasAsync(cuponId,reglas)
            ? NoContent() : BadRequest("Revisá el cupón, los límites y la cuenta de destino.");
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(new PromocionesViewModel
    {
        Cupones = (await compra.ListarCuponesAsync()).ToList()
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PromocionesViewModel modelo)
    {
        modelo.Nuevo ??= new CuponNuevoViewModel();
        if (modelo.Nuevo.Tipo == "Porcentaje" && modelo.Nuevo.Valor > 100)
            ModelState.AddModelError("Nuevo.Valor", "El porcentaje no puede superar 100.");

        if (!ModelState.IsValid)
            return View("Index", new PromocionesViewModel
            {
                Nuevo = modelo.Nuevo,
                Cupones = (await compra.ListarCuponesAsync()).ToList()
            });

        var codigo = modelo.Nuevo.Codigo.Trim().ToUpperInvariant();
        var creado = await compra.CrearCuponAsync(new CuponDescuento
        {
            Codigo = codigo,
            Tipo = modelo.Nuevo.Tipo,
            Valor = modelo.Nuevo.Valor,
            ValidoHasta = modelo.Nuevo.ValidoHasta?.ToDateTime(TimeOnly.MinValue),
            LimiteUsos = modelo.Nuevo.LimiteUsos,
            LimitePorCliente = modelo.Nuevo.LimitePorCliente,
            PrimeraCompra = modelo.Nuevo.PrimeraCompra,
            DestinatarioId = modelo.Nuevo.DestinatarioId,
            Activo = true
        });
        TempData[creado ? "Mensaje" : "Error"] = creado
            ? "Cupón creado y activado."
            : "Revisá si el código ya existe o si las reglas y la cuenta de destino son válidas.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Actualizar(CuponActualizarViewModel modelo)
    {
        if (modelo.Tipo == "Porcentaje" && modelo.Valor > 100)
            ModelState.AddModelError(nameof(modelo.Valor), "El porcentaje no puede superar 100.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revisá los datos del cupón. El código debe ser único y el descuento válido.";
            return RedirectToAction(nameof(Index));
        }

        var actualizado = await compra.ActualizarCuponAsync(new CuponDescuento
        {
            CuponId = modelo.CuponId,
            Codigo = modelo.Codigo.Trim().ToUpperInvariant(),
            Tipo = modelo.Tipo,
            Valor = modelo.Valor
        });
        TempData[actualizado ? "Mensaje" : "Error"] = actualizado
            ? "Cupón actualizado."
            : "No se pudo actualizar: verificá que exista y que el código no esté en uso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        if (!await compra.CambiarEstadoCuponAsync(id, activo))
            return NotFound();

        TempData["Mensaje"] = activo ? "Cupón activado." : "Cupón desactivado.";
        return RedirectToAction(nameof(Index));
    }
}
