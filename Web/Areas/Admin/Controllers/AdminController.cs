using System.Data;
using System.Net;
using System.Security.Claims;
using ClosedXML.Excel;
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

        var encabezados = new List<string[]>();
        var detalle = new List<string[]>();
        var lineasPdf = new List<string>();
        ReporteVentasResultado? reporteProductos = null;
        List<ClienteAdministrativo>? clientesExport = null;
        if (tipo == "ventas")
        {
            var reporte = await compra.ObtenerReporteVentasAsync(desdeFecha, hastaFecha, marcaId);
            encabezados.Add(["Fecha", "Pedidos", "Ingresos CRC"]);
            detalle.AddRange(reporte.VentasDiarias.Select(venta => new[] { venta.Fecha.ToString("yyyy-MM-dd"), venta.Pedidos.ToString(), venta.Total.ToString("N2") }));
            lineasPdf.Add($"Periodo {desdeFecha:yyyy-MM-dd} a {hastaFecha:yyyy-MM-dd}; ingresos prendas: CRC {reporte.TotalPrendas:N2}; transacciones: {reporte.Transacciones}; unidades: {reporte.UnidadesVendidas}");
            lineasPdf.AddRange(reporte.VentasDiarias.Select(venta => $"{venta.Fecha:yyyy-MM-dd}: {venta.Pedidos} pedidos, CRC {venta.Total:N2}"));
            lineasPdf.AddRange(reporte.ProductosMasVendidos.Select(producto => $"Mas vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
            lineasPdf.AddRange(reporte.ProductosMenosVendidos.Select(producto => $"Menos vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
        }
        else if (tipo is "inventario" or "productos")
        {
            var productos = (await inventario.ListarProductosAsync(marcaId, null, null)).ToList();
            if (tipo == "productos")
            {
                reporteProductos = await compra.ObtenerReporteVentasAsync(desdeFecha, hastaFecha, marcaId);
                encabezados.Add(["ID", "Marca", "Categoría", "Producto", "Precio CRC", "Precio anterior CRC", "Publicado", "Exclusivo"]);
                detalle.AddRange(productos.Select(producto => new[] { producto.ProductoId.ToString(), producto.Marca, producto.Categoria, producto.Nombre, producto.Precio.ToString("N2"), producto.PrecioAnterior?.ToString("N2") ?? "", producto.Publicado ? "Sí" : "No", producto.Exclusivo ? "Sí" : "No" }));
                lineasPdf.AddRange(productos.Select(producto => $"{producto.Marca} - {producto.Nombre}: CRC {producto.Precio:N2}; {(producto.Publicado ? "publicado" : "borrador")}"));
                lineasPdf.AddRange(reporteProductos.ProductosMasVendidos.Select(producto => $"Mas vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
                lineasPdf.AddRange(reporteProductos.ProductosMenosVendidos.Select(producto => $"Menos vendido: {producto.Producto} ({producto.Marca}) - {producto.Unidades} unidades"));
            }
            else
            {
                encabezados.Add(["Producto", "Marca", "Talla", "Color", "Stock", "Mínimo"]);
                foreach (var producto in productos)
                {
                    var variantes = await inventario.ListarVariantesAsync(producto.ProductoId);
                    foreach (var variante in variantes)
                    {
                        detalle.Add([producto.Nombre, producto.Marca, variante.Talla, variante.Color, variante.Stock.ToString(), variante.StockMinimo.ToString()]);
                        lineasPdf.Add($"{producto.Nombre} {variante.Talla}/{variante.Color}: stock {variante.Stock}, mínimo {variante.StockMinimo}");
                    }
                }
            }
        }
        else
        {
            var pagina = 1;
            var clientes = new List<ClienteAdministrativo>();
            (IEnumerable<ClienteAdministrativo> Clientes, int Total) resultado;
            do
            {
                resultado = await cuentas.ListarClientesAdministrativosAsync(null, pagina, 100, "todos");
                clientes.AddRange(resultado.Clientes);
                pagina++;
            } while (clientes.Count < resultado.Total);
            clientesExport = clientes;
            var ahoraUtc = DateTime.UtcNow;
            var nuevos = clientes.Count(cliente => cliente.CreadoEn >= ahoraUtc.AddDays(-30));
            var frecuentes = clientes.Count(cliente => cliente.PedidosAprobados12Meses >= 3);
            var inactivos = clientes.Count(cliente => cliente.UltimoPedidoEn is null || cliente.UltimoPedidoEn < ahoraUtc.AddDays(-180));
            lineasPdf.Add($"Clientes nuevos (30 dias): {nuevos}; frecuentes (3+ compras/12 meses): {frecuentes}; inactivos (180 dias): {inactivos}");
            encabezados.Add(["ID", "Nombre", "Correo", "Teléfono", "Pedidos", "Aprobados últimos 12 meses", "Gastado CRC", "Última compra", "Cuenta"]);
            detalle.AddRange(clientes.Select(cliente => new[] { cliente.UsuarioId.ToString(), cliente.Nombre, cliente.Correo, cliente.Telefono, cliente.PedidosCount.ToString(), cliente.PedidosAprobados12Meses.ToString(), cliente.Gastado.ToString("N2"), cliente.UltimoPedidoEn?.ToString("yyyy-MM-dd") ?? "Sin compras", cliente.Suspendida ? "Suspendida" : "Activa" }));
            lineasPdf.AddRange(clientes.Select(cliente => $"{cliente.Nombre}, {cliente.Correo}; pedidos {cliente.PedidosCount}; gastado CRC {cliente.Gastado:N2}"));
        }

        if (formato == "pdf")
            return File(Web.Services.SimplePdfReport.Create($"Reporte de {tipo}", lineasPdf), "application/pdf", $"reporte-{tipo}.pdf");

        using var workbook = new XLWorkbook();
        var hoja = workbook.Worksheets.Add(tipo);
        var tabla = new DataTable(tipo);
        foreach (var encabezado in encabezados[0]) tabla.Columns.Add(encabezado);
        foreach (var fila in detalle) tabla.Rows.Add(fila.Cast<object>().ToArray());
        hoja.Cell(1, 1).InsertTable(tabla);
        hoja.Columns().AdjustToContents();
        if (clientesExport is not null)
        {
            var resumenClientes = workbook.Worksheets.Add("Resumen");
            var tablaResumenClientes = new DataTable("Resumen");
            tablaResumenClientes.Columns.Add("Segmento");
            tablaResumenClientes.Columns.Add("Cantidad");
            var ahoraUtc = DateTime.UtcNow;
            tablaResumenClientes.Rows.Add("Nuevos (30 días)", clientesExport.Count(cliente => cliente.CreadoEn >= ahoraUtc.AddDays(-30)));
            tablaResumenClientes.Rows.Add("Frecuentes (3+ compras en 12 meses)", clientesExport.Count(cliente => cliente.PedidosAprobados12Meses >= 3));
            tablaResumenClientes.Rows.Add("Inactivos (180 días sin compra aprobada)", clientesExport.Count(cliente => cliente.UltimoPedidoEn is null || cliente.UltimoPedidoEn < ahoraUtc.AddDays(-180)));
            resumenClientes.Cell(1, 1).InsertTable(tablaResumenClientes);
            resumenClientes.Columns().AdjustToContents();
        }
        if (reporteProductos is not null)
        {
            var masVendidos = workbook.Worksheets.Add("Mas vendidos");
            var menosVendidos = workbook.Worksheets.Add("Menos vendidos");
            var tablaMasVendidos = new DataTable("Mas vendidos");
            var tablaMenosVendidos = new DataTable("Menos vendidos");
            foreach (var tablaRanking in new[] { tablaMasVendidos, tablaMenosVendidos })
            {
                tablaRanking.Columns.Add("Producto");
                tablaRanking.Columns.Add("Marca");
                tablaRanking.Columns.Add("Unidades");
                tablaRanking.Columns.Add("Ingresos CRC");
            }
            foreach (var item in reporteProductos.ProductosMasVendidos)
                tablaMasVendidos.Rows.Add(item.Producto, item.Marca, item.Unidades, item.Total);
            foreach (var item in reporteProductos.ProductosMenosVendidos)
                tablaMenosVendidos.Rows.Add(item.Producto, item.Marca, item.Unidades, item.Total);
            masVendidos.Cell(1, 1).InsertTable(tablaMasVendidos);
            menosVendidos.Cell(1, 1).InsertTable(tablaMenosVendidos);
            masVendidos.Columns().AdjustToContents();
            menosVendidos.Columns().AdjustToContents();
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"reporte-{tipo}.xlsx");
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
