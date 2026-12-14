using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class CajaController(IInventarioBL inventario) : Controller
{
    private static readonly TimeZoneInfo ZonaCostaRica = TimeZoneInfo.FindSystemTimeZoneById("Central America Standard Time");

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? fecha)
    {
        var hoy = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaCostaRica).Date;
        var fechaCaja = (fecha ?? hoy).Date;
        if (fechaCaja > hoy)
            return BadRequest("No se puede cerrar una fecha futura.");

        return View(await CargarModeloAsync(fechaCaja));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cerrar(CierreCajaViewModel modelo)
    {
        var hoy = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaCostaRica).Date;
        modelo.FechaCaja = modelo.FechaCaja.Date;
        if (modelo.FechaCaja > hoy)
            ModelState.AddModelError(nameof(modelo.FechaCaja), "No se puede cerrar una fecha futura.");

        if (!ModelState.IsValid)
            return View("Index", await CargarModeloAsync(modelo));

        var inicioLocal = DateTime.SpecifyKind(modelo.FechaCaja, DateTimeKind.Unspecified);
        var finLocal = inicioLocal.AddDays(1);
        var desdeUtc = TimeZoneInfo.ConvertTimeToUtc(inicioLocal, ZonaCostaRica);
        var hastaUtc = TimeZoneInfo.ConvertTimeToUtc(finLocal, ZonaCostaRica);

        try
        {
            await inventario.CerrarCajaAsync(modelo.FechaCaja, desdeUtc, hastaUtc, modelo.FondoInicial, modelo.EfectivoContado, modelo.SinpeContado);
            TempData["Mensaje"] = "Cierre de caja guardado. El registro no se puede repetir para esa fecha.";
            return RedirectToAction(nameof(Index), new { fecha = modelo.FechaCaja.ToString("yyyy-MM-dd") });
        }
        catch (SqlException exception) when (exception.Number == 50012)
        {
            ModelState.AddModelError(string.Empty, "La caja de esta fecha ya fue cerrada y no se puede modificar.");
            return View("Index", await CargarModeloAsync(modelo));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarMovimiento(MovimientoCajaViewModel modelo)
    {
        var hoy = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaCostaRica).Date;
        modelo.FechaCaja = modelo.FechaCaja.Date;
        if (modelo.FechaCaja > hoy)
            ModelState.AddModelError(nameof(modelo.FechaCaja), "No se puede registrar un movimiento en una fecha futura.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage));
            return RedirectToAction(nameof(Index), new { fecha = modelo.FechaCaja.ToString("yyyy-MM-dd") });
        }

        try
        {
            await inventario.RegistrarMovimientoCajaAsync(modelo.FechaCaja, modelo.Tipo, modelo.Descripcion.Trim(), modelo.Monto);
            TempData["Mensaje"] = "Movimiento de caja registrado.";
        }
        catch (SqlException exception) when (exception.Number == 50041)
        {
            TempData["Error"] = "La caja de esta fecha ya fue cerrada y no acepta movimientos.";
        }
        return RedirectToAction(nameof(Index), new { fecha = modelo.FechaCaja.ToString("yyyy-MM-dd") });
    }

    private async Task<CierreCajaViewModel> CargarModeloAsync(DateTime fechaCaja)
    {
        var modelo = new CierreCajaViewModel { FechaCaja = fechaCaja.Date };
        var cierre = await inventario.ObtenerCierreCajaAsync(fechaCaja);
        if (cierre is not null)
        {
            modelo.FondoInicial = cierre.FondoInicial;
            modelo.IngresosExtra = cierre.IngresosExtra;
            modelo.Egresos = cierre.Egresos;
            modelo.EfectivoEsperado = cierre.EfectivoEsperado;
            modelo.SinpeEsperado = cierre.SinpeEsperado;
            modelo.EfectivoContado = cierre.EfectivoContado;
            modelo.SinpeContado = cierre.SinpeContado;
            modelo.VentasEfectivo = cierre.VentasEfectivo;
            modelo.VentasSinpe = cierre.VentasSinpe;
            modelo.CerradoEnUtc = cierre.CerradoEnUtc;
            return modelo;
        }

        var (desdeUtc, hastaUtc) = ObtenerIntervaloUtc(fechaCaja);
        var totales = await inventario.ObtenerTotalesCajaAsync(desdeUtc, hastaUtc);
        modelo.Movimientos = (await inventario.ListarMovimientosCajaAsync(fechaCaja)).ToList();
        modelo.IngresosExtra = modelo.Movimientos.Where(movimiento => movimiento.Tipo == "Ingreso").Sum(movimiento => movimiento.Monto);
        modelo.Egresos = modelo.Movimientos.Where(movimiento => movimiento.Tipo == "Egreso").Sum(movimiento => movimiento.Monto);
        modelo.EfectivoEsperado = modelo.FondoInicial + totales.EfectivoEsperado + modelo.IngresosExtra - modelo.Egresos;
        modelo.SinpeEsperado = totales.SinpeEsperado;
        modelo.VentasEfectivo = totales.VentasEfectivo;
        modelo.VentasSinpe = totales.VentasSinpe;
        return modelo;
    }

    private async Task<CierreCajaViewModel> CargarModeloAsync(CierreCajaViewModel modelo)
    {
        var original = await CargarModeloAsync(modelo.FechaCaja);
        if (!original.Cerrada)
        {
            original.FondoInicial = modelo.FondoInicial;
            original.EfectivoEsperado += modelo.FondoInicial;
        }
        original.EfectivoContado = modelo.EfectivoContado;
        original.SinpeContado = modelo.SinpeContado;
        return original;
    }

    private static (DateTime DesdeUtc, DateTime HastaUtc) ObtenerIntervaloUtc(DateTime fechaCaja)
    {
        var inicioLocal = DateTime.SpecifyKind(fechaCaja.Date, DateTimeKind.Unspecified);
        return (
            TimeZoneInfo.ConvertTimeToUtc(inicioLocal, ZonaCostaRica),
            TimeZoneInfo.ConvertTimeToUtc(inicioLocal.AddDays(1), ZonaCostaRica));
    }
}
