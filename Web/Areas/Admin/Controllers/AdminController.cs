using Web.Areas.Admin.Services;
using LogicaDeNegocio;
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
    AccesosPanel accesos,
    DobleFactor factor,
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] LoginAdminViewModel modelo)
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

        var estado = await factor.EstadoAsync(cuenta.UsuarioId);
        if (estado is null) return Unauthorized();
        if (estado.SecretoProtegido is not null && !await factor.VerificarAsync(cuenta.UsuarioId, estado, modelo.Codigo))
        {
            if (Request.Headers.Accept.ToString().Contains("text/html"))
            {
                ModelState.AddModelError(nameof(modelo.Codigo),"Ingresá un código válido de tu aplicación o de recuperación.");
                Response.StatusCode = StatusCodes.Status401Unauthorized;
                return View(modelo);
            }
            return Unauthorized(new { requiereSegundoFactor = true });
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, cuenta.UsuarioId.ToString()),
            new Claim(ClaimTypes.Name, cuenta.Nombre),
            new Claim(ClaimTypes.Email, cuenta.Correo),
            new Claim(ClaimTypes.Role, "Admin")
        };
        if (estado.VersionAcceso is Guid version) claims.Add(new Claim(DobleFactor.VersionClaim,version.ToString("N")));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrWhiteSpace(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
            return LocalRedirect(modelo.ReturnUrl);

        var perfil = await accesos.BuscarAsync(cuenta.UsuarioId);
        if (AccesosPanel.Permite(perfil,"Resumen")) return RedirectToAction(nameof(Panel));
        if (AccesosPanel.Permite(perfil,"Venta")) return RedirectToAction("VentaPresencial","Inventario");
        if (AccesosPanel.Permite(perfil,"Inventario")) return RedirectToAction("Index","Inventario");
        if (AccesosPanel.Permite(perfil,"Envios")) return RedirectToAction("Envios","Pedidos");
        if (AccesosPanel.Permite(perfil,"Rentabilidad")) return RedirectToAction("Informe","Rentabilidad");
        return LocalRedirect("~/");
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Panel(int dias = 30)
    {
        if (dias is not (7 or 14 or 30 or 90)) dias = 30;
        bool Puede(string permiso) => AccesosPanel.Permite(HttpContext.Items[typeof(PerfilPanel)] as PerfilPanel, permiso);
        var resumen = compra.ObtenerResumenAdministrativoAsync();
        var ventasTask = Puede("Reportes") ? compra.ListarVentasDiariasAsync(dias * 2) : null;
        var stockTask = Puede("Inventario") ? compra.ListarVariantesStockBajoAsync(10) : null;
        var reservasTask = Puede("Pagos") ? compra.ListarPagosPendientesAsync() : null;
        var alertasTask = Puede("Pedidos") ? compra.ListarAlertasOperativasAsync() : null;
        var clientesTask = Puede("Clientes") ? cuentas.ContarClientesAsync() : null;
        await Task.WhenAll(new Task?[] { resumen, ventasTask, stockTask, reservasTask, alertasTask, clientesTask }.OfType<Task>());
        var actividad = storefrontTracker.GetSnapshot(DateTimeOffset.UtcNow);

        return View(new AdminDashboardViewModel
        {
            Resumen = await resumen,
            VisitantesActivos = actividad.Visitors,
            CarritosActivos = actividad.Carts,
            ClientesRegistrados = clientesTask is null ? 0 : await clientesTask,
            Dias = dias,
            VentasDiarias = ventasTask is null ? [] : (await ventasTask).ToList(),
            AlertasStock = stockTask is null ? [] : (await stockTask).ToList(),
            ReservasActivas = reservasTask is null ? [] : (await reservasTask)
                .Where(pedido => pedido.Estado == "Pendiente" && pedido.VenceEn > DateTime.UtcNow)
                .ToList(),
            AlertasOperativas = alertasTask is null ? [] : (await alertasTask).ToList()
        });
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Segmentos()
        => Ok((await cuentas.ListarClientesAdministrativosAsync(null, 1, 1, "todos")).Segmentos);

    [HttpGet]
    public async Task<IActionResult> Clientes(string? busqueda, string? segmento, int pagina = 1)
    {
        const int cantidadPorPagina = 25;
        busqueda = string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim();
        segmento = segmento is "nuevos" or "frecuentes" or "inactivos" ? segmento : "todos";
        if (busqueda?.Length > 100)
            return BadRequest("La búsqueda no puede superar 100 caracteres.");

        var resultado = await cuentas.ListarClientesAdministrativosAsync(busqueda, pagina, cantidadPorPagina, segmento);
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
            ClientesNuevos = resultado.Segmentos.Nuevos,
            ClientesFrecuentes = resultado.Segmentos.Frecuentes,
            ClientesInactivos = resultado.Segmentos.Inactivos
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Exportar(string tipo, string formato, DateTime? desde, DateTime? hasta, int? marcaId)
    {
        var permiso = tipo switch
        {
            "clientes" => "Clientes", "rentabilidad" => "Rentabilidad",
            "inventario" or "productos" => "Inventario", _ => "Reportes"
        };
        if (!AccesosPanel.Permite(HttpContext.Items[typeof(PerfilPanel)] as PerfilPanel, permiso))
            return StatusCode(StatusCodes.Status403Forbidden);
        if (!ModelState.IsValid || tipo is not ("ventas" or "inventario" or "clientes" or "productos" or "rentabilidad") || formato is not ("xlsx" or "pdf"))
            return BadRequest("Seleccioná un tipo y formato de reporte válidos.");

        var hastaFecha = (hasta ?? DateTime.UtcNow.AddHours(-6).Date).Date;
        if (hastaFecha.Year is < 1900 or >= 9999) return BadRequest("Fecha inválida.");
        var desdeFecha = (desde ?? hastaFecha.AddDays(-29)).Date;
        if (desdeFecha.Year < 1900 || desdeFecha > hastaFecha || (hastaFecha - desdeFecha).TotalDays > 365)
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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
            TempData["Error"] = "La tarifa debe ser cero o mayor.";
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
