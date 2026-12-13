using System.Net;
using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Web.Models;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(IAutenticacionAdminBL autenticacion, ICompraBL compra) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Configurar()
    {
        if (!SolicitudLocal())
            return NotFound();

        if (await autenticacion.TieneAdministradorAsync())
            return RedirectToAction(nameof(Login));

        return View(new ConfigurarAdminViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Configurar(ConfigurarAdminViewModel modelo)
    {
        if (!SolicitudLocal())
            return NotFound();

        if (await autenticacion.TieneAdministradorAsync())
            return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid)
            return View(modelo);

        var resultado = await autenticacion.ConfigurarAdministradorAsync(modelo.Nombre, modelo.Correo, modelo.Password);
        switch (resultado)
        {
            case ResultadoConfiguracionAdmin.Creado:
                return RedirectToAction(nameof(Login));
            case ResultadoConfiguracionAdmin.YaExisteAdministrador:
                return RedirectToAction(nameof(Login));
            case ResultadoConfiguracionAdmin.CorreoEnUso:
                ModelState.AddModelError(nameof(modelo.Correo), "Ese correo ya pertenece a una cuenta.");
                return View(modelo);
            default:
                throw new InvalidOperationException("Resultado de configuración de administrador desconocido.");
        }
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (!await autenticacion.TieneAdministradorAsync())
            return RedirectToAction(nameof(Configurar));

        return View(new LoginAdminViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [EnableRateLimiting("admin-login")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginAdminViewModel modelo)
    {
        if (!await autenticacion.TieneAdministradorAsync())
            return RedirectToAction(nameof(Configurar));

        if (!ModelState.IsValid)
            return View(modelo);

        var cuenta = await autenticacion.ValidarCredencialesAsync(modelo.Correo, modelo.Password);
        if (cuenta is null)
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            return View(modelo);
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, cuenta.UsuarioId.ToString()),
            new Claim(ClaimTypes.Name, cuenta.Nombre),
            new Claim(ClaimTypes.Email, cuenta.Correo),
            new Claim(ClaimTypes.Role, "Admin")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrWhiteSpace(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
            return LocalRedirect(modelo.ReturnUrl);

        return RedirectToAction(nameof(Panel));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public IActionResult Panel() => View();

    [HttpGet]
    public async Task<IActionResult> Envios() => View(new TarifasEnvioViewModel
    {
        Zonas = (await compra.ListarTodasLasZonasEnvioAsync()).ToList()
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarTarifa(TarifaZonaViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Mensaje"] = "La tarifa debe ser cero o mayor.";
            return RedirectToAction(nameof(Envios));
        }

        if (!await compra.GuardarTarifaEnvioAsync(modelo.ZonaId, modelo.Tarifa))
            return NotFound();

        TempData["Mensaje"] = "Tarifa guardada.";
        return RedirectToAction(nameof(Envios));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private bool SolicitudLocal()
    {
        var direccion = HttpContext.Connection.RemoteIpAddress;
        if (direccion is null)
            return false;

        if (direccion.IsIPv4MappedToIPv6)
            direccion = direccion.MapToIPv4();

        return IPAddress.IsLoopback(direccion);
    }
}
