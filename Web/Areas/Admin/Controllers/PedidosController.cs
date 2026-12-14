using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class PedidosController(ICompraBL compra) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? estado, string? metodoEntrega, DateTime? desde, DateTime? hasta, string? busqueda, int pagina = 1)
    {
        busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();
        if (busqueda?.Length > 100)
            return BadRequest("La búsqueda no puede superar 100 caracteres.");

        var estados = new[] { "Pendiente", "EnRevision", "Pagado", "Entregado", "Cancelado" };
        if ((!string.IsNullOrWhiteSpace(estado) && !estados.Contains(estado, StringComparer.Ordinal))
            || (!string.IsNullOrWhiteSpace(metodoEntrega) && metodoEntrega is not ("Correos" or "UberFlash")))
            return BadRequest("El filtro de pedidos no es válido.");
        if (desde.HasValue && hasta.HasValue && desde.Value.Date > hasta.Value.Date)
            return BadRequest("La fecha inicial no puede ser posterior a la fecha final.");

        const int cantidadPorPagina = 30;
        var filtros = (await compra.ListarPedidosAdministrativosAsync(
            string.IsNullOrWhiteSpace(estado) ? null : estado,
            string.IsNullOrWhiteSpace(metodoEntrega) ? null : metodoEntrega,
            desde?.Date,
            hasta?.Date,
            busqueda,
            Math.Max(1, pagina),
            cantidadPorPagina));
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(filtros.Total / (double)cantidadPorPagina));
        var paginaActual = Math.Clamp(pagina, 1, totalPaginas);
        if (paginaActual != Math.Max(1, pagina))
            filtros = await compra.ListarPedidosAdministrativosAsync(estado, metodoEntrega, desde?.Date, hasta?.Date, busqueda, paginaActual, cantidadPorPagina);

        return View(new PedidosAdministrativosViewModel
        {
            Pedidos = filtros.Pedidos.ToList(),
            Estado = estado,
            MetodoEntrega = metodoEntrega,
            Desde = desde?.Date,
            Hasta = hasta?.Date,
            Busqueda = busqueda,
            Pagina = paginaActual,
            TotalPaginas = totalPaginas,
            TotalPedidos = filtros.Total
        });
    }

    [HttpGet]
    public async Task<IActionResult> Comprobantes()
    {
        return View(await compra.ListarPagosPendientesAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int pedidoId, string? returnUrl)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var administradorId))
            return Forbid();

        try
        {
            await compra.AprobarPagoAsync(pedidoId, administradorId);
            TempData["Mensaje"] = $"Pago del pedido #{pedidoId} aprobado.";
            return Volver(returnUrl, nameof(Comprobantes));
        }
        catch (SqlException ex) when (ex.Number == 50005)
        {
            TempData["Error"] = "El pedido venció o ya no está pendiente de pago; actualizá la bandeja.";
            return Volver(returnUrl, nameof(Comprobantes));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int pedidoId, string? returnUrl)
    {
        try
        {
            await compra.RechazarPedidoAsync(pedidoId);
            TempData["Mensaje"] = $"Pedido #{pedidoId} cancelado; el stock fue liberado.";
            return Volver(returnUrl, nameof(Comprobantes));
        }
        catch (SqlException ex) when (ex.Number == 50006)
        {
            TempData["Error"] = "El pedido ya no se puede cancelar; actualizá la bandeja.";
            return Volver(returnUrl, nameof(Comprobantes));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Envios()
    {
        return View(await compra.ListarPedidosEnvioAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarEnvio(RegistrarEnvioViewModel modelo, string? returnUrl)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(modelo.NumeroGuia))
        {
            TempData["Error"] = "Ingresá un número de guía válido antes de registrar el envío.";
            return Volver(returnUrl, nameof(Envios));
        }

        try
        {
            await compra.RegistrarEnvioAsync(modelo.PedidoId, modelo.NumeroGuia.Trim());
            TempData["Mensaje"] = $"Envío del pedido #{modelo.PedidoId} registrado.";
        }
        catch (SqlException ex) when (ex.Number == 50007)
        {
            TempData["Error"] = "El pedido ya no está disponible para registrar el envío; actualizá la página.";
        }

        return Volver(returnUrl, nameof(Envios));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarEntregado(int pedidoId, string? returnUrl)
    {
        try
        {
            await compra.MarcarEntregadoAsync(pedidoId);
            TempData["Mensaje"] = $"Pedido #{pedidoId} marcado como entregado.";
        }
        catch (SqlException ex) when (ex.Number == 50008)
        {
            TempData["Error"] = "El pedido todavía no fue enviado o ya cambió de estado.";
        }

        return Volver(returnUrl, nameof(Envios));
    }

    private IActionResult Volver(string? returnUrl, string fallbackAction) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(fallbackAction)!;
}
