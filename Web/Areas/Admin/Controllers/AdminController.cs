using Web.Areas.Admin.Services;
using System.Net;
using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Web.Models;
using Web.Services;

namespace Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    ExportadorReportes exportador,
    IAutenticacionAdminBL autenticacion,
    ICompraBL compra,
    IInventarioBL inventario,
    ICuentaClienteBL cuentas,
    IReviewImageStorage reviewImageStorage,
    ActiveStorefrontTracker storefrontTracker) : Controller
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
    public async Task<IActionResult> Panel()
    {
        var resumen = await compra.ObtenerResumenAdministrativoAsync();
        var ventasTask = compra.ListarVentasDiariasAsync(7);
        var stockTask = compra.ListarVariantesStockBajoAsync(10);
        var reservasTask = compra.ListarPagosPendientesAsync();
        var alertasTask = compra.ListarAlertasOperativasAsync();
        var clientesTask = cuentas.ContarClientesAsync();
        await Task.WhenAll(ventasTask, stockTask, reservasTask, alertasTask, clientesTask);
        var actividad = storefrontTracker.GetSnapshot(DateTimeOffset.UtcNow);

        return View(new AdminDashboardViewModel
        {
            Resumen = resumen,
            VisitantesActivos = actividad.Visitors,
            CarritosActivos = actividad.Carts,
            ClientesRegistrados = await clientesTask,
            VentasSieteDias = (await ventasTask).ToList(),
            AlertasStock = (await stockTask).ToList(),
            ReservasActivas = (await reservasTask)
                .Where(pedido => pedido.Estado == "Pendiente" && pedido.VenceEn > DateTime.UtcNow)
                .ToList(),
            AlertasOperativas = (await alertasTask).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Clientes(string? busqueda, string? segmento, int pagina = 1)
    {
        const int cantidadPorPagina = 25;
        busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();
        segmento = segmento is "nuevos" or "frecuentes" or "inactivos" ? segmento : "todos";
        if (busqueda?.Length > 100)
            return BadRequest("La búsqueda no puede superar 100 caracteres.");

        var resultadoTask = cuentas.ListarClientesAdministrativosAsync(busqueda, pagina, cantidadPorPagina, segmento);
        var resumenSegmentosTask = Task.WhenAll(
            cuentas.ListarClientesAdministrativosAsync(null, 1, 1, "nuevos"),
            cuentas.ListarClientesAdministrativosAsync(null, 1, 1, "frecuentes"),
            cuentas.ListarClientesAdministrativosAsync(null, 1, 1, "inactivos"));
        await Task.WhenAll(resultadoTask, resumenSegmentosTask);
        var resultado = await resultadoTask;
        var resumenSegmentos = await resumenSegmentosTask;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(resultado.Total / (double)cantidadPorPagina));
        var paginaCorregida = Math.Clamp(pagina, 1, totalPaginas);
        if (paginaCorregida != pagina)
        {
            pagina = paginaCorregida;
            resultado = await cuentas.ListarClientesAdministrativosAsync(busqueda, pagina, cantidadPorPagina, segmento);
        }

        return View(new ClientesAdministrativosIndexViewModel
        {
            Clientes = resultado.Clientes.ToList(),
            Busqueda = busqueda,
            Segmento = segmento,
            Pagina = pagina,
            TotalPaginas = totalPaginas,
            TotalClientes = resultado.Total,
            ClientesNuevos = resumenSegmentos[0].Total,
            ClientesFrecuentes = resumenSegmentos[1].Total,
            ClientesInactivos = resumenSegmentos[2].Total
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarSuspensionCliente(int usuarioId, bool suspendida)
    {
        if (usuarioId < 1)
            return BadRequest();
        if (!await cuentas.CambiarSuspensionClienteAsync(usuarioId, suspendida))
            return NotFound();
        TempData["Mensaje"] = suspendida ? "Cuenta suspendida; se bloquearon nuevos inicios de sesión." : "Cuenta reactivada.";
        return RedirectToAction(nameof(Cliente), new { id = usuarioId });
    }

    [HttpGet]
    public async Task<IActionResult> Cliente(int id)
    {
        if (id < 1)
            return BadRequest();

        var cliente = await cuentas.ObtenerClienteAdministrativoAsync(id);
        if (cliente is null)
            return NotFound();

        var pedidos = (await cuentas.ListarPedidosClienteAdministrativoAsync(id)).ToList();
        var gastado = pedidos
            .Where(pedido => pedido.Estado is "Pagado" or "Entregado")
            .Sum(pedido => pedido.Total);

        return View(new ClienteAdministrativoDetalleViewModel
        {
            Cliente = cliente,
            Pedidos = pedidos,
            Gastado = gastado
        });
    }

    [HttpGet]
    public async Task<IActionResult> Ventas(DateTime? desde, DateTime? hasta, int? marcaId)
    {
        var hoy = DateTime.UtcNow.AddHours(-6).Date;
        var fechaDesde = (desde ?? hoy.AddDays(-29)).Date;
        var fechaHasta = (hasta ?? hoy).Date;
        if (fechaDesde > fechaHasta || (fechaHasta - fechaDesde).TotalDays > 365)
            return BadRequest("El rango debe ser válido y no puede superar 366 días.");

        var marcas = (await inventario.ListarMarcasAsync()).ToList();
        if (marcaId.HasValue && !marcas.Any(marca => marca.Id == marcaId.Value))
            return BadRequest("La marca seleccionada no existe.");

        var reporte = await compra.ObtenerReporteVentasAsync(fechaDesde, fechaHasta, marcaId);
        return View(new ReporteVentasViewModel
        {
            Desde = fechaDesde,
            Hasta = fechaHasta,
            MarcaId = marcaId,
            Marcas = marcas,
            Reporte = reporte
        });
    }

    [HttpGet]
    public async Task<IActionResult> Exportar(string tipo, string formato, DateTime? desde, DateTime? hasta, int? marcaId)
    {
        if (tipo is not ("ventas" or "inventario" or "clientes" or "productos") || formato is not ("xlsx" or "pdf"))
            return BadRequest("Seleccioná un tipo y formato de reporte válidos.");

        var desdeFecha = (desde ?? DateTime.UtcNow.AddHours(-6).Date.AddDays(-29)).Date;
        var hastaFecha = (hasta ?? DateTime.UtcNow.AddHours(-6).Date).Date;
        if (desdeFecha > hastaFecha || (hastaFecha - desdeFecha).TotalDays > 365)
            return BadRequest("El rango debe ser válido y no puede superar 366 días.");

        if (marcaId.HasValue && !(await inventario.ListarMarcasAsync()).Any(marca => marca.Id == marcaId.Value))
            return BadRequest("La marca seleccionada no existe.");

        var archivo = await exportador.GenerarAsync(tipo, formato, desdeFecha, hastaFecha, marcaId);
        return File(archivo.Contenido, archivo.Tipo, archivo.Nombre);
    }

    [HttpGet]
    public async Task<IActionResult> Resenas() => View(await cuentas.ListarResenasAdministrativasAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarModeracionResena(int usuarioId, int productoId, string estado)
    {
        if (usuarioId < 1 || productoId < 1 || estado is not ("Aprobada" or "Rechazada"))
            return BadRequest();
        if (!await cuentas.CambiarModeracionResenaAsync(usuarioId, productoId, estado))
            return NotFound();
        TempData["Mensaje"] = estado == "Aprobada" ? "Reseña aprobada y visible para clientes." : "Reseña rechazada y oculta para clientes.";
        return RedirectToAction(nameof(Resenas));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarResena(int usuarioId, int productoId)
    {
        var resultado = await cuentas.EliminarResenaAdministrativaAsync(usuarioId, productoId);
        if (!resultado.Eliminada)
            return NotFound();
        if (resultado.ImagenBlobName is not null)
            await reviewImageStorage.DeleteAsync(resultado.ImagenBlobName, HttpContext.RequestAborted);
        TempData["Mensaje"] = "Reseña eliminada.";
        return RedirectToAction(nameof(Resenas));
    }

    [HttpGet]
    public IActionResult LiveStats() => Json(storefrontTracker.GetSnapshot(DateTimeOffset.UtcNow));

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
