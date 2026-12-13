using System.Security.Claims;
using Abstracciones;
using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;
using Web.Services;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class PedidosController(
    ICompraBL compra,
    IAlmacenamientoComprobantes almacenamiento,
    ILogger<PedidosController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Comprobantes()
    {
        return View(await compra.ListarComprobantesPendientesAsync());
    }

    [HttpGet]
    public async Task<IActionResult> ImagenComprobante(int id, CancellationToken cancellationToken)
    {
        var comprobante = await compra.ObtenerComprobanteAsync(id);
        if (comprobante is null)
            return NotFound();

        try
        {
            var archivo = await almacenamiento.LeerAsync(comprobante.Archivo, cancellationToken);
            if (archivo is null)
                return NotFound();

            Response.Headers.XContentTypeOptions = "nosniff";
            return File(archivo.Contenido, archivo.TipoContenido);
        }
        catch (RequestFailedException ex)
        {
            logger.LogError(ex, "No se pudo leer el comprobante {ComprobanteId} desde Azure Blob Storage.", id);
            return Problem("No se pudo cargar la imagen del comprobante.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "La configuración de Azure Blob Storage está incompleta.");
            return Problem("El almacenamiento de comprobantes no está configurado.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int pedidoId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var administradorId))
            return Forbid();

        try
        {
            await compra.AprobarComprobanteAsync(pedidoId, administradorId);
            TempData["Mensaje"] = $"Pago del pedido #{pedidoId} aprobado.";
            return RedirectToAction(nameof(Comprobantes));
        }
        catch (SqlException ex) when (ex.Number == 50005)
        {
            TempData["Error"] = "El pedido ya no está en revisión; actualizá la bandeja.";
            return RedirectToAction(nameof(Comprobantes));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int pedidoId)
    {
        try
        {
            await compra.RechazarComprobanteAsync(pedidoId);
            TempData["Mensaje"] = $"Comprobante rechazado y pedido #{pedidoId} cancelado; el stock fue liberado.";
            return RedirectToAction(nameof(Comprobantes));
        }
        catch (SqlException ex) when (ex.Number == 50006)
        {
            TempData["Error"] = "El pedido ya no se puede cancelar; actualizá la bandeja.";
            return RedirectToAction(nameof(Comprobantes));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Envios()
    {
        return View(await compra.ListarPedidosEnvioAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarEnvio(RegistrarEnvioViewModel modelo)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(modelo.NumeroGuia))
        {
            TempData["Error"] = "Ingresá un número de guía válido antes de registrar el envío.";
            return RedirectToAction(nameof(Envios));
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

        return RedirectToAction(nameof(Envios));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarEntregado(int pedidoId)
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

        return RedirectToAction(nameof(Envios));
    }
}
