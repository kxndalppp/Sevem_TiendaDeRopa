using System.Security.Claims;
using Web.Services;
using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Controllers;

public sealed class CompraController(
    ServicioCarrito cesta,
    ServicioCheckout checkout,
    ICompraBL compra,
    ICuentaClienteBL cuentas,
    ICatalogoBL catalogo,
    IContenidoTiendaBL contenido,
    ILogger<CompraController> logger) : Controller
{
    private static readonly string[] OrdenTallas = ["XXS","XS","S","M","L","XL","XXL","3XL","4XL"];
    private static int PosicionTalla(string talla)
    {
        var indice = Array.IndexOf(OrdenTallas, talla.Trim().ToUpperInvariant());
        return indice < 0 ? int.MaxValue : indice;
    }

    private const int CantidadMaximaPorVariante = 20;

    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> VistaRapida(int id)
    {
        if (id <= 0) return NotFound();
        var variantes = (await compra.ListarVariantesProductoAsync(id)).OrderBy(v => PosicionTalla(v.Talla)).ToList();
        if (variantes.Count == 0) return NotFound();
        var fotos = (await compra.ListarImagenesProductoAsync(id)).ToList();
        if (fotos.Count == 0 && !string.IsNullOrWhiteSpace(variantes[0].Imagen))
            fotos.Add(variantes[0].Imagen!);
        return PartialView("_VistaRapida", new ProductoCompraViewModel
        {
            Producto = variantes[0], Imagenes = FotosPrenda.ParaMostrar(variantes[0].Producto,fotos), Variantes = variantes
        });
    }

    [HttpGet]
    public async Task<IActionResult> Producto(int id)
    {
        var variantes = (await compra.ListarVariantesProductoAsync(id)).OrderBy(v => PosicionTalla(v.Talla)).ToList();
        if (variantes.Count == 0)
            return NotFound();

        var imagenes = (await compra.ListarImagenesProductoAsync(id)).ToList();
        if (imagenes.Count == 0 && variantes[0].Imagen is string imagen && !string.IsNullOrWhiteSpace(imagen))
            imagenes.Add(imagen);

        var relacionados = await catalogo.ListarRelacionados(id, 8);
        var guiaTallas = await contenido.ObtenerPaginaInformativaAsync("guia-tallas", true);
        int? usuarioId = null;
        IReadOnlySet<int> favoritosIds = new HashSet<int>();
        if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var idCliente))
        {
            usuarioId = idCliente;
            favoritosIds = (await cuentas.ListarIdsFavoritosAsync(idCliente)).ToHashSet();
        }
        var calificacion = await cuentas.ObtenerCalificacionProductoAsync(id, usuarioId);
        RegistrarProductoReciente(id);
        return View(new ProductoCompraViewModel
        {
            Producto = variantes[0],
            Imagenes = FotosPrenda.ParaMostrar(variantes[0].Producto,imagenes),
            Variantes = variantes,
            ProductosRelacionados = relacionados.ToList(),
            FavoritosIds = favoritosIds,
            EsFavorito = favoritosIds.Contains(id),
            GuiaTallas = guiaTallas?.Contenido,
            Calificacion = calificacion
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Cliente")]
    public async Task<IActionResult> AvisarReposicion(int varianteId)
    {
        if (varianteId < 1) return BadRequest();
        var variante = (await compra.ObtenerItemsCarritoAsync([varianteId])).FirstOrDefault();
        if (variante is null) return NotFound();
        if (variante.EsPiezaUnica)
        {
            TempData["Error"] = "Esta prenda es única y no habrá reposición.";
            return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
        }
        if (variante.Stock > 0)
        {
            TempData["Error"] = "Esta talla está disponible; podés agregarla al carrito.";
            return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
        }
        var usuarioId = int.Parse(User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!);
        try
        {
            if (await cuentas.SolicitarAvisoReposicionAsync(usuarioId, varianteId))
                TempData["Mensaje"] = "Te avisaremos por notificaciones cuando esta talla vuelva a estar disponible.";
            else
                TempData["Error"] = "Esta talla ya está disponible.";
        }
        catch (SqlException ex) when (ex.Number == 50030)
        {
            return Conflict("Ya no se puede solicitar el aviso para esta variante.");
        }
        return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Cliente")]
    public async Task<IActionResult> CancelarAvisoReposicion(int varianteId)
    {
        if (varianteId < 1) return BadRequest();
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return await cuentas.CancelarAvisoReposicionAsync(usuarioId, varianteId) ? NoContent() : NotFound();
    }

    private void RegistrarProductoReciente(int productoId)
    {
        var vistos = Request.Cookies.TryGetValue("ProductosRecientes", out var valor)
            ? valor.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(v => int.TryParse(v, out var id) ? id : 0).Where(id => id > 0).ToList()
            : new List<int>();
        vistos.Remove(productoId);
        vistos.Insert(0, productoId);
        Response.Cookies.Append("ProductosRecientes", string.Join(',', vistos.Take(12).Distinct()), new Microsoft.AspNetCore.Http.CookieOptions
        {
            HttpOnly = true,
            IsEssential = false,
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
            Secure = Request.IsHttps,
            MaxAge = TimeSpan.FromDays(30)
        });
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResumenCarrito() => PartialView("_ResumenCarrito", await cesta.CargarAsync());

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Carrito()
    {
        var modelo = await cesta.CargarAsync();
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Agregar(int varianteId, int cantidad = 1)
    {
        if (varianteId < 1 || cantidad < 1 || cantidad > CantidadMaximaPorVariante)
            return BadRequest();

        var variante = (await compra.ObtenerItemsCarritoAsync([varianteId])).SingleOrDefault();
        if (variante is null)
            return NotFound();

        var carrito = await cesta.LeerAsync();
        carrito.TryGetValue(varianteId, out var cantidadEnCarrito);
        if (cantidadEnCarrito + cantidad > Math.Min(variante.Stock, CantidadMaximaPorVariante))
        {
            TempData["Error"] = "La cantidad solicitada supera el stock disponible.";
            return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
        }

        carrito[varianteId] = cantidadEnCarrito + cantidad;
        await cesta.GuardarAsync(carrito);
        if (Request.Headers["X-Carrito"] == "bolsa")
            return PartialView("_ResumenCarrito", await cesta.CargarAsync());
        TempData["Mensaje"] = "Prenda agregada al carrito.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarCantidad(int varianteId, int cantidad)
    {
        if (varianteId < 1 || cantidad < 1 || cantidad > CantidadMaximaPorVariante)
            return BadRequest();

        var carrito = await cesta.LeerAsync();
        if (!carrito.ContainsKey(varianteId))
            return NotFound();

        var variante = (await compra.ObtenerItemsCarritoAsync([varianteId])).SingleOrDefault();
        if (variante is null)
        {
            carrito.Remove(varianteId);
            await cesta.GuardarAsync(carrito);
            TempData["Error"] = "Una prenda dejó de estar disponible y se quitó del carrito.";
            return RedirectToAction(nameof(Carrito));
        }

        if (variante.Stock == 0)
        {
            TempData["Error"] = "Esta variante se agotó. Quitala del carrito para continuar.";
            return RedirectToAction(nameof(Carrito));
        }

        if (cantidad > Math.Min(variante.Stock, CantidadMaximaPorVariante))
        {
            TempData["Error"] = $"Solo quedan {variante.Stock} unidad(es) disponibles de esta variante.";
            return RedirectToAction(nameof(Carrito));
        }

        carrito[varianteId] = cantidad;
        await cesta.GuardarAsync(carrito);
        if (Request.Headers["X-Carrito"] == "bolsa")
            return PartialView("_ResumenCarrito", await cesta.CargarAsync());
        if (Request.Headers["X-Carrito"] == "parcial")
            return PartialView("_Carrito", await cesta.CargarAsync());
        TempData["Mensaje"] = "Cantidad actualizada.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quitar(int varianteId)
    {
        var carrito = await cesta.LeerAsync();
        var quitada = carrito.Remove(varianteId);
        await cesta.GuardarAsync(carrito);
        if (Request.Headers["X-Carrito"] == "bolsa")
            return PartialView("_ResumenCarrito", await cesta.CargarAsync());
        if (Request.Headers["X-Carrito"] == "parcial")
            return PartialView("_Carrito", await cesta.CargarAsync());
        if (quitada) TempData["Mensaje"] = "Prenda quitada del carrito.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Cotizar(string metodoEntrega, int zonaId, string? codigoCupon)
    {
        if (!ModelState.IsValid) return BadRequest(new { error = "Revisá los datos de envío." });
        var carrito = await cesta.LeerAsync();
        try
        {
            int? cliente = User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id : null;
            return Ok(await compra.CotizarAsync(carrito, metodoEntrega, zonaId, codigoCupon, cliente));
        }
        catch (ArgumentException ex) when (ex.GetType() == typeof(ArgumentException))
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var carrito = await cesta.CargarAsync();
        if (carrito.Items.Count == 0)
            return RedirectToAction(nameof(Carrito));

        ViewBag.Carrito = carrito;
        var zonas = (await compra.ListarZonasEnvioAsync()).ToList();
        ViewBag.Zonas = zonas;
        var cuenta = await ObtenerCuentaAutenticadaAsync();
        if (cuenta?.Suspendida == true)
            return Forbid();
        IReadOnlyList<DireccionCliente> direcciones = cuenta is null
            ? Array.Empty<DireccionCliente>()
            : await cuentas.ListarDireccionesAsync(cuenta.UsuarioId);
        ViewBag.Direcciones = direcciones;
        var predeterminada = direcciones.SingleOrDefault(direccion => direccion.EsPredeterminada);
        var intento = checkout.Iniciar(carrito, cuenta?.UsuarioId);
        return View(new CheckoutViewModel
        {
            IntentoId = intento,
            Nombre = cuenta?.Nombre ?? "",
            Telefono = cuenta?.Telefono ?? "",
            Correo = cuenta?.Correo ?? "",
            DireccionGuardadaId = predeterminada?.DireccionId,
            Provincia = predeterminada?.Provincia ?? "",
            Canton = predeterminada?.Canton ?? "",
            Distrito = predeterminada?.Distrito ?? "",
            OtrasSenas = predeterminada?.OtrasSenas ?? "",
            ZonaId = predeterminada?.ZonaId ?? 0,
            GuardarDireccionPredeterminada = cuenta is not null && direcciones.Count == 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel modelo)
    {
        if (!checkout.Reconoce(modelo.IntentoId))
            return RedirectToAction(nameof(Carrito));

        var cuenta = await ObtenerCuentaAutenticadaAsync();
        if (cuenta?.Suspendida == true)
            return Forbid();

        // Un reintento puede llegar cuando ya se vació el carrito.
        if (await compra.BuscarConfirmacionAsync(modelo.IntentoId, cuenta?.UsuarioId) is Guid codigo)
        {
            checkout.Finalizar(modelo.IntentoId);
            return RedirectToAction(nameof(Confirmacion), new { codigo });
        }

        var carrito = await cesta.CargarAsync();
        if (!checkout.Vigente(modelo.IntentoId, carrito, cuenta?.UsuarioId))
        {
            TempData["Error"] = "Tu carrito cambió. Revisalo antes de confirmar.";
            return RedirectToAction(nameof(Carrito));
        }

        if (modelo.MetodoEntrega is not ("Correos" or "UberFlash"))
            ModelState.AddModelError(nameof(modelo.MetodoEntrega), "Seleccioná un método de entrega válido.");

        var zonas = (await compra.ListarZonasEnvioAsync()).ToList();
        IReadOnlyList<DireccionCliente> direcciones = cuenta is null
            ? Array.Empty<DireccionCliente>()
            : await cuentas.ListarDireccionesAsync(cuenta.UsuarioId);
        if (modelo.MetodoEntrega == "Correos")
        {
            if (modelo.DireccionGuardadaId is int direccionId && direccionId > 0)
            {
                var direccionGuardada = direcciones.SingleOrDefault(direccion => direccion.DireccionId == direccionId);
                if (direccionGuardada is null)
                {
                    ModelState.AddModelError(nameof(modelo.DireccionGuardadaId), "Seleccioná una dirección guardada válida.");
                }
                else
                {
                    modelo.Provincia = direccionGuardada.Provincia;
                    modelo.Canton = direccionGuardada.Canton;
                    modelo.Distrito = direccionGuardada.Distrito;
                    modelo.OtrasSenas = direccionGuardada.OtrasSenas;
                    modelo.ZonaId = direccionGuardada.ZonaId;
                    ModelState.Remove(nameof(modelo.Provincia));
                    ModelState.Remove(nameof(modelo.Canton));
                    ModelState.Remove(nameof(modelo.Distrito));
                    ModelState.Remove(nameof(modelo.OtrasSenas));
                    ModelState.Remove(nameof(modelo.ZonaId));
                }
            }
            else
            {
                modelo.DireccionGuardadaId = null;
                if (modelo.GuardarDireccionPredeterminada && cuenta is not null && string.IsNullOrWhiteSpace(modelo.EtiquetaDireccion))
                    ModelState.AddModelError(nameof(modelo.EtiquetaDireccion), "Escribí una etiqueta para la dirección que querés guardar.");
            }

            if (!zonas.Any(zona => zona.ZonaId == modelo.ZonaId))
                ModelState.AddModelError(nameof(modelo.ZonaId), "Seleccioná si el destino está dentro o fuera de la GAM.");
            if (string.IsNullOrWhiteSpace(modelo.Provincia))
                ModelState.AddModelError(nameof(modelo.Provincia), "Seleccioná una provincia.");
            if (string.IsNullOrWhiteSpace(modelo.Canton))
                ModelState.AddModelError(nameof(modelo.Canton), "Seleccioná un cantón.");
            if (string.IsNullOrWhiteSpace(modelo.Distrito))
                ModelState.AddModelError(nameof(modelo.Distrito), "Seleccioná un distrito.");
            if (string.IsNullOrWhiteSpace(modelo.OtrasSenas))
                ModelState.AddModelError(nameof(modelo.OtrasSenas), "Escribí otras señas para encontrar la dirección.");
            modelo.Direccion = $"{modelo.Distrito.Trim()}, {modelo.Canton.Trim()}, {modelo.Provincia.Trim()}. {modelo.OtrasSenas.Trim()}";
        }
        else if (modelo.MetodoEntrega == "UberFlash")
        {
            ModelState.Remove(nameof(modelo.Provincia));
            ModelState.Remove(nameof(modelo.Canton));
            ModelState.Remove(nameof(modelo.Distrito));
            ModelState.Remove(nameof(modelo.OtrasSenas));
            ModelState.Remove(nameof(modelo.DireccionGuardadaId));
            ModelState.Remove(nameof(modelo.EtiquetaDireccion));
            modelo.DireccionGuardadaId = null;
            modelo.ZonaId = 0;
            modelo.Direccion = "Por coordinar por WhatsApp";
        }

        if (carrito.Items.Any(item => item.Cantidad > item.Stock))
            ModelState.AddModelError(string.Empty, "El stock cambió. Ajustá tu carrito antes de continuar.");

        if (!ModelState.IsValid)
        {
            ViewBag.Zonas = zonas;
            ViewBag.Direcciones = direcciones;
            ViewBag.Carrito = carrito;
            return View(modelo);
        }

        try
        {
            var pedido = await compra.CrearPedidoAsync(
                modelo.IntentoId,
                cuenta?.UsuarioId,
                modelo.Nombre.Trim(),
                modelo.Telefono.Trim(),
                string.IsNullOrWhiteSpace(modelo.Correo) ? null : modelo.Correo.Trim(),
                modelo.MetodoEntrega,
                modelo.Direccion.Trim(),
                modelo.ZonaId,
                string.IsNullOrWhiteSpace(modelo.CodigoCupon) ? null : modelo.CodigoCupon.Trim(),
                carrito.Items.Select(item => (item.VarianteId, item.Cantidad)));

            checkout.Finalizar(modelo.IntentoId);
            if (!pedido.Repetido && modelo.GuardarDireccionPredeterminada && cuenta is not null && modelo.MetodoEntrega == "Correos"
                && modelo.DireccionGuardadaId is null)
            {
                try
                {
                    var guardada = await cuentas.GuardarDireccionAsync(new DireccionCliente
                    {
                        UsuarioId = cuenta.UsuarioId,
                        Etiqueta = modelo.EtiquetaDireccion!.Trim(),
                        Provincia = modelo.Provincia.Trim(),
                        Canton = modelo.Canton.Trim(),
                        Distrito = modelo.Distrito.Trim(),
                        OtrasSenas = modelo.OtrasSenas.Trim(),
                        ZonaId = modelo.ZonaId
                    }, establecerComoPredeterminada: true);
                    TempData["Aviso"] = guardada switch
                    {
                        ResultadoGuardarDireccion.LimiteAlcanzado => "El pedido se creó, pero no se guardó la dirección porque ya tenés cinco. Administrá tus direcciones desde Mi cuenta.",
                        ResultadoGuardarDireccion.NoEncontrada => "El pedido se creó, pero no se pudo guardar la dirección en tu cuenta.",
                        _ => null
                    };
                }
                catch (SqlException exception)
                {
                    logger.LogError(exception, "El pedido {PedidoId} se creó, pero no se pudo guardar la dirección del cliente {UsuarioId}.", pedido.PedidoId, cuenta.UsuarioId);
                    TempData["Aviso"] = "El pedido se creó, pero no se pudo guardar la dirección en tu cuenta. Podés administrarla desde Mi cuenta.";
                }
            }

            if (!pedido.Repetido) TempData["Mensaje"] = $"Pedido #{pedido.PedidoId} reservado. El pago está pendiente.";
            return RedirectToAction(nameof(Confirmacion), new { codigo = pedido.Codigo });
        }
        catch (SqlException ex) when (ex.Number is 50001 or 50002 or 50004 or 50010)
        {
            logger.LogInformation(ex, "No se pudo completar el pedido por una validación de stock, envío o cupón.");
            ModelState.AddModelError(string.Empty, ex.Number switch
            {
                50001 => "El carrito está vacío.",
                50002 => "Una o más prendas ya no tienen stock suficiente. Revisá el carrito e intentá de nuevo.",
                50004 when modelo.MetodoEntrega == "UberFlash" => "La base de datos todavía no tiene habilitado Uber Flash sin tarifa. Ejecutá BaseDeDatos\\tienda_db_05_whatsapp_pagos.sql en SQL Server y volvé a intentar.",
                50004 => "La zona de entrega todavía no tiene una tarifa configurada. Revisá la configuración de tarifas en el panel.",
                50010 => "El cupón no está disponible para este pedido. Revisá el código o quitalo para continuar.",
                _ => "No se pudo completar el pedido."
            });
            carrito = await cesta.CargarAsync();
            ViewBag.Carrito = carrito;
            ViewBag.Zonas = (await compra.ListarZonasEnvioAsync()).ToList();
            ViewBag.Direcciones = direcciones;
            return View(modelo);
        }
        catch (SqlException exception) when (exception.Number is 201 or 207 or 8144)
        {
            logger.LogError(exception, "La base de datos no tiene el esquema o procedimiento requerido para crear pedidos con cupones.");
            ModelState.AddModelError(string.Empty,
                "La base de datos de la tienda está desactualizada. Ejecutá BaseDeDatos\\tienda_db_22_reservas.sql y volvé a intentar.");
            ViewBag.Carrito = await cesta.CargarAsync();
            ViewBag.Zonas = (await compra.ListarZonasEnvioAsync()).ToList();
            ViewBag.Direcciones = direcciones;
            return View(modelo);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Confirmacion(Guid codigo)
    {
        var pedido = await compra.ObtenerPedidoPublicoAsync(codigo);
        if (pedido is null)
            return NotFound();

        var items = (await compra.ListarDetallePedidoPublicoAsync(pedido.PedidoId)).ToList();
        return View(new ConfirmacionPedidoViewModel
        {
            Pedido = pedido,
            Items = items,
            Subtotal = items.Sum(item => item.Cantidad * item.PrecioUnitario)
        });
    }

    private async Task<CuentaCliente?> ObtenerCuentaAutenticadaAsync()
    {
        if (!User.IsInRole("Cliente") || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return null;
        return await cuentas.ObtenerAsync(usuarioId);
    }
}
