using Abstracciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace Web.Controllers;

[Authorize(Roles="Cliente")]
[ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public sealed class BeneficiosController(IFidelidadDA datos, IConfiguration config, ICuentaClienteBL cuentas,
    Web.Services.IEmailSender correo) : Controller
{
    private int Usuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private int Premio => int.TryParse(config["Fidelidad:PremioPor100Puntos"],out var valor)
        && valor is >0 and <=99999999 ? valor : 0;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cuenta = await datos.ConsultarAsync(Usuario);
        if (cuenta is null) return Forbid();
        ViewData["Premio"] = Premio;
        ViewData["Correo"] = bool.TryParse(config["Email:RecuperarCarritos"],out var activo) && activo
            && correo.IsConfigured && correo.PublicBaseUri is not null;
        return View(cuenta);
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Canjear(Guid intentoId, int valor)
    {
        var premio = Premio;
        if (!ModelState.IsValid || intentoId==Guid.Empty || premio==0 || valor!=premio)
            TempData["Error"]="Revisá las condiciones vigentes del canje.";
        else
        {
            try
            {
                await datos.CanjearAsync(Usuario,intentoId,premio);
                TempData["Mensaje"]="Tu cupón está en Mis beneficios.";
            }
            catch(SqlException e) when (e.Number is 50136 or 50137)
            {
                TempData["Error"]="No se pudo canjear. Revisá tu saldo disponible.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Recordatorio(bool? habilitar)
    {
        if (!ModelState.IsValid || !habilitar.HasValue) return BadRequest();
        if (!await cuentas.ConfigurarRecordatorioAsync(Usuario,habilitar.Value)) return Forbid();
        TempData["Mensaje"]="Preferencia guardada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int varianteId)
    {
        if (varianteId<1) return BadRequest();
        TempData["Mensaje"]=await cuentas.CancelarAvisoReposicionAsync(Usuario,varianteId)
            ? "Aviso cancelado." : "El aviso ya no estaba pendiente.";
        return RedirectToAction(nameof(Index));
    }
}
