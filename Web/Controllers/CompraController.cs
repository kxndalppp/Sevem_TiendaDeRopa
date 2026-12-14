using System.Security.Claims;
using System.Text.Json;
using Abstracciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Web.Models;

namespace Web.Controllers;

public sealed class CompraController(
    ICompraBL compra,
    ICuentaClienteBL cuentas,
    ICatalogoBL catalogo,
    IContenidoTiendaBL contenido,
    ILogger<CompraController> logger) : Controller
{
    private const string IntentoKey = "Checkout.Intento";
    private const string ConfirmadoKey = "Checkout.Confirmado";

    private static string FirmaCarrito(CarritoViewModel carrito, int? usuarioId) =>
        JsonSerializer.Serialize(new
        {
            usuarioId,
            items = carrito.Items.OrderBy(i => i.VarianteId).Select(i => new { i.VarianteId, i.Cantidad, i.Precio })
        });

    private const string CarritoKey = "Carrito";
    private const string CarritoUsuarioKey = "CarritoUsuarioId";
    private const int CantidadMaximaPorVariante = 20;

    [HttpGet]
    public async Task<IActionResult> Producto(int id)
    {
        var variantes = (await compra.ListarVariantesProductoAsync(id)).ToList();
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
            Imagenes = imagenes,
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
        await cuentas.SolicitarAvisoReposicionAsync(usuarioId, varianteId);
        TempData["Mensaje"] = "Te avisaremos por notificaciones cuando esta talla vuelva a estar disponible.";
        return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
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

    [HttpGet]
    public async Task<IActionResult> Carrito()
    {
        var modelo = await CargarCarritoAsync();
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

        var carrito = await LeerCarritoAsync();
        carrito.TryGetValue(varianteId, out var cantidadEnCarrito);
        if (cantidadEnCarrito + cantidad > Math.Min(variante.Stock, CantidadMaximaPorVariante))
        {
            TempData["Error"] = "La cantidad solicitada supera el stock disponible.";
            return RedirectToAction(nameof(Producto), new { id = variante.ProductoId });
        }

        carrito[varianteId] = cantidadEnCarrito + cantidad;
        await GuardarCarritoAsync(carrito);
        TempData["Mensaje"] = "Prenda agregada al carrito.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarCantidad(int varianteId, int cantidad)
    {
        if (varianteId < 1 || cantidad < 1 || cantidad > CantidadMaximaPorVariante)
            return BadRequest();

        var carrito = await LeerCarritoAsync();
        if (!carrito.ContainsKey(varianteId))
            return NotFound();

        var variante = (await compra.ObtenerItemsCarritoAsync([varianteId])).SingleOrDefault();
        if (variante is null)
        {
            carrito.Remove(varianteId);
            await GuardarCarritoAsync(carrito);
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
        await GuardarCarritoAsync(carrito);
        TempData["Mensaje"] = "Cantidad actualizada.";
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quitar(int varianteId)
    {
        var carrito = await LeerCarritoAsync();
        carrito.Remove(varianteId);
        await GuardarCarritoAsync(carrito);
        return RedirectToAction(nameof(Carrito));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Cotizar(string metodoEntrega, int zonaId, string? codigoCupon)
    {
        if (!ModelState.IsValid) return BadRequest(new { error = "Revisá los datos de envío." });
        var carrito = await LeerCarritoAsync();
        try
        {
            return Ok(await compra.CotizarAsync(carrito, metodoEntrega, zonaId, codigoCupon));
        }
        catch (ArgumentException ex) when (ex.GetType() == typeof(ArgumentException))
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var carrito = await CargarCarritoAsync();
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
        var firma = FirmaCarrito(carrito, cuenta?.UsuarioId);
        var sesion = HttpContext.Session;
        if (!Guid.TryParse(sesion.GetString(IntentoKey), out var intento)
            || sesion.GetString("Checkout.Firma") != firma)
        {
            intento = Guid.NewGuid();
            sesion.SetString(IntentoKey, intento.ToString());
            sesion.SetString("Checkout.Firma", firma);
        }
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
        var sesion = HttpContext.Session;
        var intento = modelo.IntentoId.ToString();
        if (modelo.IntentoId == Guid.Empty ||
            (sesion.GetString(IntentoKey) != intento && sesion.GetString(ConfirmadoKey) != intento))
            return RedirectToAction(nameof(Carrito));

        var cuenta = await ObtenerCuentaAutenticadaAsync();
        if (cuenta?.Suspendida == true)
            return Forbid();

        // Un reintento puede llegar cuando ya se vació el carrito.
        if (await compra.BuscarConfirmacionAsync(modelo.IntentoId, cuenta?.UsuarioId) is Guid codigo)
        {
            if (sesion.GetString(IntentoKey) == intento)
                FinalizarIntento(intento);
            return RedirectToAction(nameof(Confirmacion), new { codigo });
        }

        var carrito = await CargarCarritoAsync();
        if (sesion.GetString(IntentoKey) != intento || carrito.Items.Count == 0 ||
            sesion.GetString("Checkout.Firma") != FirmaCarrito(carrito, cuenta?.UsuarioId))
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

            FinalizarIntento(intento);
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
                50010 => "El cupón no existe o está inactivo. Revisá el código o quitálo para continuar.",
                _ => "No se pudo completar el pedido."
            });
            carrito = await CargarCarritoAsync();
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
            ViewBag.Carrito = await CargarCarritoAsync();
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

    private async Task<CarritoViewModel> CargarCarritoAsync()
    {
        var carrito = await LeerCarritoAsync();
        var variantes = (await compra.ObtenerItemsCarritoAsync(carrito.Keys)).ToDictionary(item => item.VarianteId);
        var variantesNoDisponibles = carrito.Keys.Where(id => !variantes.ContainsKey(id)).ToList();
        foreach (var id in variantesNoDisponibles)
            carrito.Remove(id);
        if (variantesNoDisponibles.Count > 0)
            await GuardarCarritoAsync(carrito);

        var items = carrito.Select(kvp =>
        {
            var variante = variantes[kvp.Key];
            return new ItemCarritoViewModel
            {
                VarianteId = variante.VarianteId,
                ProductoId = variante.ProductoId,
                Marca = variante.Marca,
                Producto = variante.Producto,
                Talla = variante.Talla,
                Color = variante.Color,
                Cantidad = kvp.Value,
                Stock = variante.Stock,
                Precio = variante.Precio,
                Imagen = variante.Imagen
            };
        }).ToList();

        return new CarritoViewModel { Items = items, Subtotal = items.Sum(item => item.Cantidad * item.Precio) };
    }

    private async Task CargarZonasAsync() => ViewBag.Zonas = await compra.ListarZonasEnvioAsync();

    private async Task<CuentaCliente?> ObtenerCuentaAutenticadaAsync()
    {
        if (!User.IsInRole("Cliente") || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
            return null;
        return await cuentas.ObtenerAsync(usuarioId);
    }

    private async Task<Dictionary<int, int>> LeerCarritoAsync()
    {
        if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            var carritoPersistente = (await cuentas.ObtenerCarritoPersistenteAsync(usuarioId))
                .ToDictionary(item => item.Key, item => item.Value);
            HttpContext.Session.SetString(CarritoKey, JsonSerializer.Serialize(carritoPersistente));
            HttpContext.Session.SetString(CarritoUsuarioKey, usuarioId.ToString());
            return carritoPersistente;
        }

        if (HttpContext.Session.GetString(CarritoUsuarioKey) is not null)
        {
            HttpContext.Session.Remove(CarritoKey);
            HttpContext.Session.Remove(CarritoUsuarioKey);
        }

        var json = HttpContext.Session.GetString(CarritoKey);
        return string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];
    }

    private void FinalizarIntento(string intento)
    {
        HttpContext.Session.SetString(ConfirmadoKey, intento);
        HttpContext.Session.Remove(IntentoKey);
        HttpContext.Session.Remove("Checkout.Firma");
        HttpContext.Session.Remove(CarritoKey);
    }

    private async Task GuardarCarritoAsync(Dictionary<int, int> carrito)
    {
        HttpContext.Session.Remove(IntentoKey);
        HttpContext.Session.SetString(CarritoKey, JsonSerializer.Serialize(carrito));
        if (User.IsInRole("Cliente") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            HttpContext.Session.SetString(CarritoUsuarioKey, usuarioId.ToString());
            await cuentas.GuardarCarritoPersistenteAsync(usuarioId, carrito);
        }
        else
        {
            HttpContext.Session.Remove(CarritoUsuarioKey);
        }
    }
}
