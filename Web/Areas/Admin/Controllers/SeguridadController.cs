using System.Security.Claims;
using Abstracciones;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SeguridadController(DobleFactor factor, IAutenticacionAdminBL autenticacion) : Controller
{
    private PerfilPanel Perfil => (PerfilPanel)HttpContext.Items[typeof(PerfilPanel)]!;
    private const string Alta = "Panel.AltaFactor";

    private async Task<bool> RevalidarAsync(string password)
    {
        var correo = User.FindFirstValue(ClaimTypes.Email);
        return !string.IsNullOrWhiteSpace(correo) && !string.IsNullOrEmpty(password)
            && (await autenticacion.ValidarCredencialesAsync(correo, password))?.UsuarioId == Perfil.UsuarioId;
    }

    [HttpGet]
    public async Task<IActionResult> Cuenta()
    {
        var estado = await factor.EstadoAsync(Perfil.UsuarioId);
        if (estado is null) return Unauthorized();
        ViewData["Restantes"] = estado.CodigosRestantes;
        return View(estado.SecretoProtegido is not null);
    }

    [HttpGet]
    public async Task<IActionResult> Estado()
    {
        var estado = await factor.EstadoAsync(Perfil.UsuarioId);
        if (estado is null) return Unauthorized();
        return Ok(new { activo = estado.SecretoProtegido is not null, estado.CodigosRestantes });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("factor-panel")]
    public async Task<IActionResult> Iniciar([FromForm] string password)
    {
        if (!await RevalidarAsync(password)) return Unauthorized();
        var estado = await factor.EstadoAsync(Perfil.UsuarioId);
        if (estado is null || estado.SecretoProtegido is not null) return Conflict();
        var alta = factor.Iniciar(Perfil.UsuarioId,Perfil.VersionAcceso);
        HttpContext.Session.SetString(Alta,alta.Solicitud);
        var etiqueta = Uri.EscapeDataString($"RAGESHIT:{User.FindFirstValue(ClaimTypes.Email)}");
        return Ok(new { alta.Clave, uri = $"otpauth://totp/{etiqueta}?secret={alta.Clave}&issuer=RAGESHIT&digits=6&period=30" });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("factor-panel")]
    public async Task<IActionResult> Confirmar([FromForm] string codigo, [FromForm] string password)
    {
        if (!ModelState.IsValid || !await RevalidarAsync(password)) return Unauthorized();
        var solicitud = HttpContext.Session.GetString(Alta);
        if (solicitud is null) return BadRequest();
        var respaldo = await factor.ConfirmarAsync(Perfil.UsuarioId,Perfil.VersionAcceso,solicitud,codigo);
        if (respaldo is null) return BadRequest("Código inválido o solicitud vencida.");
        HttpContext.Session.Remove(Alta);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { codigosRecuperacion = respaldo });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("factor-panel")]
    public async Task<IActionResult> Desactivar([FromForm] string codigo, [FromForm] string password)
    {
        if (!ModelState.IsValid || !await RevalidarAsync(password)) return Unauthorized();
        var estado = await factor.EstadoAsync(Perfil.UsuarioId);
        if (estado is null || estado.VersionAcceso != Perfil.VersionAcceso ||
            !await factor.VerificarAsync(Perfil.UsuarioId,estado,codigo,desactivar:true)) return Unauthorized();
        HttpContext.Session.Remove(Alta);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
