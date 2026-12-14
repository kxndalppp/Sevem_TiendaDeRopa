using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Models;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class PromocionesController(ICompraBL compra) : Controller
{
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
            Activo = true
        });
        TempData[creado ? "Mensaje" : "Error"] = creado
            ? "Cupón creado y activado."
            : "Ya existe un cupón con ese código.";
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
