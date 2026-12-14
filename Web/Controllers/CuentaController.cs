using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Abstracciones;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net.Mail;
using Web.Models;
using Web.Services;

namespace Web.Controllers;

public sealed class CuentaController(
    ICuentaClienteBL cuentas,
    ICompraBL compra,
    IEmailSender emailSender,
    IReviewImageStorage reviewImageStorage,
    ILogger<CuentaController> logger) : Controller
{
    [Authorize(Roles = "Cliente"), HttpGet]
    public IActionResult RetomarCarrito() => RedirectToAction("Carrito", "Compra");

    [Authorize(Roles = "Cliente"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordatorioCarrito([FromForm] bool? habilitar)
    {
        if (!ModelState.IsValid || habilitar is null) return BadRequest();
        return await cuentas.ConfigurarRecordatorioAsync(ObtenerUsuarioId(), habilitar.Value)
            ? NoContent() : BadRequest();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Registro() => View(new RegistroClienteViewModel());

    [AllowAnonymous]
    [EnableRateLimiting("cliente-auth")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroClienteViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var resultado = await cuentas.RegistrarAsync(modelo.Nombre, modelo.Correo, modelo.Telefono, modelo.Password);
        if (resultado == ResultadoRegistroCliente.CorreoEnUso)
        {
            ModelState.AddModelError(nameof(modelo.Correo), "Ya existe una cuenta con ese correo.");
            return View(modelo);
        }

        var cuenta = await cuentas.ValidarCredencialesAsync(modelo.Correo, modelo.Password)
            ?? throw new InvalidOperationException("La cuenta recién registrada no pudo validarse.");
        await CombinarCarritosAsync(cuenta.UsuarioId);
        await IniciarSesionAsync(cuenta);
        return RedirectToAction(nameof(Pedidos));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Ingresar(string? returnUrl = null) => View(new IngresoClienteViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [EnableRateLimiting("cliente-auth")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ingresar(IngresoClienteViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var cuenta = await cuentas.ValidarCredencialesAsync(modelo.Correo, modelo.Password);
        if (cuenta is null)
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            return View(modelo);
        }

        await CombinarCarritosAsync(cuenta.UsuarioId);
        await IniciarSesionAsync(cuenta);
        if (!string.IsNullOrWhiteSpace(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
            return LocalRedirect(modelo.ReturnUrl);
        return RedirectToAction(nameof(Pedidos));
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Remove("Carrito");
        HttpContext.Session.Remove("CarritoUsuarioId");
        return RedirectToAction("Index", "Catalogo");
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> Perfil()
    {
        var cuenta = await cuentas.ObtenerAsync(ObtenerUsuarioId());
        if (cuenta is null)
            return NotFound();
        return View(new PerfilClienteViewModel
        {
            Nombre = cuenta.Nombre,
            Correo = cuenta.Correo,
            Telefono = cuenta.Telefono
        });
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Perfil(PerfilClienteViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var usuarioId = ObtenerUsuarioId();
        var resultado = await cuentas.ActualizarDatosAsync(usuarioId, modelo.Nombre, modelo.Correo, modelo.Telefono);
        if (resultado == ResultadoActualizarCuentaCliente.CuentaNoEncontrada)
            return NotFound();
        if (resultado == ResultadoActualizarCuentaCliente.CorreoEnUso)
        {
            ModelState.AddModelError(nameof(modelo.Correo), "Ese correo ya está asociado a otra cuenta.");
            return View(modelo);
        }

        var cuentaActualizada = await cuentas.ObtenerAsync(usuarioId)
            ?? throw new InvalidOperationException("La cuenta actualizada no pudo recuperarse.");
        await IniciarSesionAsync(cuentaActualizada);
        TempData["Mensaje"] = "Tus datos personales se actualizaron correctamente.";
        return RedirectToAction(nameof(Perfil));
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> Notificaciones()
    {
        var usuarioId = ObtenerUsuarioId();
        var notificaciones = await cuentas.ListarNotificacionesAsync(usuarioId);
        await cuentas.MarcarNotificacionesLeidasAsync(usuarioId);
        return View(new NotificacionesClienteViewModel { Notificaciones = notificaciones });
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public IActionResult EliminarCuenta() => View(new EliminarCuentaClienteViewModel());

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("cliente-auth")]
    public async Task<IActionResult> EliminarCuenta(EliminarCuentaClienteViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        var usuarioId = ObtenerUsuarioId();
        var cuenta = await cuentas.ObtenerAsync(usuarioId);
        if (cuenta is null)
            return NotFound();

        var credencial = await cuentas.ValidarCredencialesAsync(cuenta.Correo, modelo.Password);
        if (credencial is null)
        {
            ModelState.AddModelError(nameof(modelo.Password), "La contraseña no es correcta.");
            return View(modelo);
        }

        var resultado = await cuentas.EliminarCuentaAsync(usuarioId);
        if (!resultado.Eliminada)
            return NotFound();

        foreach (var imagen in resultado.ImagenesResena)
            await EliminarImagenResenaAsync(imagen);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Remove("Carrito");
        HttpContext.Session.Remove("CarritoUsuarioId");
        TempData["Mensaje"] = "Tu cuenta fue eliminada permanentemente.";
        return RedirectToAction("Index", "Catalogo");
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> Direcciones(int? direccionId)
    {
        var usuarioId = ObtenerUsuarioId();
        var modelo = new DireccionClienteViewModel();
        if (direccionId.HasValue)
        {
            var direccion = await cuentas.ObtenerDireccionAsync(usuarioId, direccionId.Value);
            if (direccion is null)
                return NotFound();
            modelo = new DireccionClienteViewModel
            {
                DireccionId = direccion.DireccionId,
                Etiqueta = direccion.Etiqueta,
                Provincia = direccion.Provincia,
                Canton = direccion.Canton,
                Distrito = direccion.Distrito,
                OtrasSenas = direccion.OtrasSenas,
                ZonaId = direccion.ZonaId,
                EsPredeterminada = direccion.EsPredeterminada
            };
        }
        return View(await PrepararDireccionesAsync(usuarioId, modelo));
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarDireccion(DireccionClienteViewModel modelo)
    {
        var usuarioId = ObtenerUsuarioId();
        var zonas = (await compra.ListarZonasEnvioAsync()).ToList();
        if (!zonas.Any(zona => zona.ZonaId == modelo.ZonaId))
            ModelState.AddModelError(nameof(modelo.ZonaId), "Seleccioná GAM o fuera de la GAM.");

        if (!ModelState.IsValid)
            return View("Direcciones", await PrepararDireccionesAsync(usuarioId, modelo));

        var resultado = await cuentas.GuardarDireccionAsync(new DireccionCliente
        {
            DireccionId = modelo.DireccionId,
            UsuarioId = usuarioId,
            Etiqueta = modelo.Etiqueta,
            Provincia = modelo.Provincia,
            Canton = modelo.Canton,
            Distrito = modelo.Distrito,
            OtrasSenas = modelo.OtrasSenas,
            ZonaId = modelo.ZonaId
        }, modelo.EsPredeterminada);

        if (resultado == ResultadoGuardarDireccion.NoEncontrada)
            return NotFound();
        if (resultado == ResultadoGuardarDireccion.LimiteAlcanzado)
        {
            ModelState.AddModelError(string.Empty, "Podés guardar hasta cinco direcciones. Eliminá una antes de agregar otra.");
            return View("Direcciones", await PrepararDireccionesAsync(usuarioId, modelo));
        }

        TempData["Mensaje"] = "Dirección guardada correctamente.";
        return RedirectToAction(nameof(Direcciones));
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EstablecerDireccionPredeterminada(int direccionId)
    {
        if (!await cuentas.EstablecerDireccionPredeterminadaAsync(ObtenerUsuarioId(), direccionId))
            return NotFound();
        TempData["Mensaje"] = "Dirección predeterminada actualizada.";
        return RedirectToAction(nameof(Direcciones));
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarDireccion(int direccionId)
    {
        var resultado = await cuentas.EliminarDireccionAsync(ObtenerUsuarioId(), direccionId);
        if (resultado == ResultadoEliminarDireccion.NoEncontrada)
            return NotFound();
        TempData[resultado == ResultadoEliminarDireccion.EsLaUnicaDireccion ? "Error" : "Mensaje"] =
            resultado == ResultadoEliminarDireccion.EsLaUnicaDireccion
                ? "No podés eliminar tu única dirección porque siempre debe haber una predeterminada. Guardá otra dirección primero."
                : "Dirección eliminada. Si era la predeterminada, se seleccionó otra dirección guardada.";
        return RedirectToAction(nameof(Direcciones));
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> Favoritos()
    {
        var productos = await cuentas.ListarFavoritosAsync(ObtenerUsuarioId());
        return View(new FavoritosClienteViewModel { Productos = productos });
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarFavorito(int productoId, string? returnUrl)
    {
        if (productoId < 1)
            return BadRequest();

        var resultado = await cuentas.CambiarFavoritoAsync(ObtenerUsuarioId(), productoId);
        if (resultado is null)
            return NotFound();

        TempData[resultado.Value ? "Mensaje" : "Error"] = resultado.Value
            ? "Prenda agregada a tus favoritos."
            : "Prenda quitada de tus favoritos.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Favoritos));
    }

    [Authorize(Roles = "Cliente")]
    [HttpGet]
    public async Task<IActionResult> Pedidos()
    {
        var pedidos = await cuentas.ListarPedidosAsync(ObtenerUsuarioId());
        return View(new PedidosClienteViewModel { Pedidos = pedidos.ToList() });
    }

    private async Task EliminarImagenResenaAsync(string blobName)
    {
        try
        {
            await reviewImageStorage.DeleteAsync(blobName, CancellationToken.None);
        }
        catch (Azure.RequestFailedException exception)
        {
            logger.LogError(exception, "No se pudo eliminar la imagen {BlobName} de Azure Blob Storage.", blobName);
        }
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> CalificarProducto(
        int productoId, int calificacion, string? resena, IFormFile? foto, bool quitarFoto, CancellationToken cancellationToken)
    {
        if (productoId < 1 || calificacion is < 1 or > 5 || (resena?.Length ?? 0) > 1000 || (foto is not null && quitarFoto))
            return BadRequest();

        var usuarioId = ObtenerUsuarioId();
        var calificacionActual = await cuentas.ObtenerCalificacionProductoAsync(productoId, usuarioId);
        if (!calificacionActual.PuedeCalificar)
        {
            TempData["ErrorCalificacion"] = "Solo podés publicar una reseña si compraste este producto desde tu cuenta y el pago fue aprobado.";
            return RedirectToAction("Producto", "Compra", new { id = productoId });
        }

        if (foto is not null && !reviewImageStorage.IsConfigured)
        {
            TempData["ErrorCalificacion"] = "La carga de fotos todavía no está configurada. Contactá a la tienda.";
            return RedirectToAction("Producto", "Compra", new { id = productoId });
        }

        string? imagenNueva = null;
        var guardada = false;
        GuardarCalificacionResultado resultado;
        try
        {
            if (foto is not null)
                imagenNueva = await reviewImageStorage.UploadAsync(foto, cancellationToken);

            resultado = await cuentas.GuardarCalificacionAsync(
                usuarioId, productoId, calificacion, resena, imagenNueva, quitarFoto);
            if (resultado.Resultado == ResultadoGuardarCalificacion.CompraNoVerificada)
            {
                TempData["ErrorCalificacion"] = "No se pudo verificar una compra pagada de este producto. No se guardó la reseña.";
                return RedirectToAction("Producto", "Compra", new { id = productoId });
            }
            if (resultado.Resultado != ResultadoGuardarCalificacion.Guardada)
                throw new InvalidOperationException("Resultado de calificación de producto desconocido.");
            guardada = true;
        }
        catch (InvalidDataException exception)
        {
            TempData["ErrorCalificacion"] = exception.Message;
            return RedirectToAction("Producto", "Compra", new { id = productoId });
        }
        catch (Azure.RequestFailedException exception)
        {
            logger.LogError(exception, "No se pudo guardar la foto de reseña del producto {ProductoId}.", productoId);
            TempData["ErrorCalificacion"] = "No se pudo guardar la foto en Azure Blob Storage. Intentá de nuevo más tarde.";
            return RedirectToAction("Producto", "Compra", new { id = productoId });
        }
        catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 2812 or 207 or 8144)
        {
            logger.LogError(exception, "Falta actualizar la base de datos para guardar reseñas del producto {ProductoId}.", productoId);
            TempData["ErrorCalificacion"] = "La base de datos todavía no tiene habilitadas las fotos y reseñas. Ejecutá BaseDeDatos\\tienda_db_16_fotos_resenas.sql.";
            return RedirectToAction("Producto", "Compra", new { id = productoId });
        }
        finally
        {
            if (!guardada && imagenNueva is not null)
                await EliminarImagenResenaAsync(imagenNueva);
        }

        if (resultado.ImagenAnterior is not null && (imagenNueva is not null || quitarFoto))
            await EliminarImagenResenaAsync(resultado.ImagenAnterior);

        TempData["MensajeCalificacion"] = "¡Gracias! Tu reseña se publicó y quedó guardada.";
        return RedirectToAction("Producto", "Compra", new { id = productoId });
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> FotoResena(string blobName, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(blobName);
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(blobName), "N", out _)
            || Path.GetFileName(blobName) != blobName
            || extension is not (".jpg" or ".png" or ".webp"))
            return BadRequest();
        if (!reviewImageStorage.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        var stream = await reviewImageStorage.OpenReadAsync(blobName, cancellationToken);
        if (stream is null)
            return NotFound();

        Response.Headers.CacheControl = "public,max-age=86400";
        Response.Headers.XContentTypeOptions = "nosniff";
        var contentType = extension switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => throw new InvalidOperationException("Extensión de imagen de reseña no reconocida.")
        };
        return File(stream, contentType);
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarPedido(int pedidoId)
    {
        if (pedidoId < 1)
            return BadRequest();

        ResultadoCancelarPedidoCliente resultado;
        try
        {
            resultado = await cuentas.CancelarPedidoClienteAsync(ObtenerUsuarioId(), pedidoId);
        }
        catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number == 2812)
        {
            logger.LogError(exception, "No se pudo cancelar el pedido {PedidoId}: falta el procedimiento de cancelación de cliente.", pedidoId);
            TempData["Error"] = "La cancelación de pedidos no está habilitada en la base de datos. Ejecutá BaseDeDatos\\tienda_db_14_cancelacion_cliente.sql.";
            return RedirectToAction(nameof(Pedidos));
        }

        switch (resultado)
        {
            case ResultadoCancelarPedidoCliente.Cancelado:
                TempData["Mensaje"] = "El pedido se canceló y el inventario fue liberado.";
                break;
            case ResultadoCancelarPedidoCliente.NoEncontrado:
                return NotFound();
            case ResultadoCancelarPedidoCliente.ApartadoVencido:
                TempData["Error"] = "El tiempo para pagar venció; el pedido se canceló y el inventario fue liberado.";
                break;
            case ResultadoCancelarPedidoCliente.NoCancelable:
                TempData["Error"] = "Solo podés cancelar pedidos pendientes de pago. Si ya subiste el comprobante, contactá a la tienda.";
                break;
            default:
                throw new InvalidOperationException("Resultado de cancelación de pedido desconocido.");
        }

        return RedirectToAction(nameof(Pedidos));
    }

    [Authorize(Roles = "Cliente")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RepetirPedido(int pedidoId)
    {
        if (pedidoId < 1)
            return BadRequest();

        var usuarioId = ObtenerUsuarioId();
        var pedidoItems = await cuentas.ListarItemsPedidoAsync(usuarioId, pedidoId);
        if (pedidoItems.Count == 0)
            return NotFound();

        var carrito = (await cuentas.ObtenerCarritoPersistenteAsync(usuarioId))
            .ToDictionary(item => item.Key, item => item.Value);
        var disponibles = (await compra.ObtenerItemsCarritoAsync(pedidoItems.Select(item => item.VarianteId)))
            .ToDictionary(item => item.VarianteId);
        var agregadas = 0;
        var noDisponibles = 0;

        foreach (var item in pedidoItems)
        {
            if (!disponibles.TryGetValue(item.VarianteId, out var variante) || variante.Stock < 1)
            {
                noDisponibles += item.Cantidad;
                continue;
            }

            carrito.TryGetValue(item.VarianteId, out var cantidadEnCarrito);
            var limite = Math.Min(variante.Stock, 20);
            var cantidadAgregar = Math.Min(item.Cantidad, Math.Max(0, limite - cantidadEnCarrito));
            carrito[item.VarianteId] = cantidadEnCarrito + cantidadAgregar;
            agregadas += cantidadAgregar;
            noDisponibles += item.Cantidad - cantidadAgregar;
        }

        await cuentas.GuardarCarritoPersistenteAsync(usuarioId, carrito);
        HttpContext.Session.SetString("Carrito", System.Text.Json.JsonSerializer.Serialize(carrito));
        HttpContext.Session.SetString("CarritoUsuarioId", usuarioId.ToString());

        if (agregadas == 0)
            TempData["Error"] = "No se agregaron prendas: ya están al límite de stock en tu carrito o dejaron de estar disponibles.";
        else
            TempData["Mensaje"] = noDisponibles == 0
                ? $"Se agregaron {agregadas} unidad(es) del pedido a tu carrito."
                : $"Se agregaron {agregadas} unidad(es). Otras {noDisponibles} no se agregaron porque no hay stock suficiente o ya no están disponibles.";

        return RedirectToAction("Carrito", "Compra");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult OlvidePassword() => View(new SolicitarRestablecimientoViewModel());

    [AllowAnonymous]
    [EnableRateLimiting("cliente-auth")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OlvidePassword(SolicitarRestablecimientoViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);
        if (!emailSender.IsConfigured)
        {
            logger.LogError("No se puede procesar la recuperación de contraseña: el servicio SMTP no está configurado.");
            ModelState.AddModelError(string.Empty, "El correo de recuperación todavía no está configurado. Contactá a la tienda para recuperar tu cuenta.");
            return View(modelo);
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = CalcularHashToken(token);
        var venceEn = DateTime.UtcNow.AddMinutes(30);
        var cuentaEncontrada = await cuentas.CrearTokenRestablecimientoAsync(modelo.Correo, tokenHash, venceEn);
        if (cuentaEncontrada)
        {
            var rutaRestablecimiento = Url.Action(nameof(RestablecerPassword), "Cuenta", new { token });
            if (string.IsNullOrWhiteSpace(rutaRestablecimiento) || emailSender.PublicBaseUri is not Uri baseUri)
                throw new InvalidOperationException("No se pudo generar el enlace público para restablecer la contraseña.");
            var enlace = new Uri(baseUri, rutaRestablecimiento).AbsoluteUri;

            try
            {
                await emailSender.SendAsync(
                    modelo.Correo.Trim(),
                    "Restablecer contraseña de Sevem × rag3sh!t",
                    $"Recibimos una solicitud para cambiar la contraseña de tu cuenta. Abrí este enlace dentro de los próximos 30 minutos:\n\n{enlace}\n\nSi no solicitaste este cambio, ignorá este correo.");
            }
            catch (SmtpException exception)
            {
                logger.LogError(exception, "No se pudo enviar un correo de restablecimiento. El cliente recibirá la respuesta genérica de recuperación.");
            }
            catch (InvalidOperationException exception)
            {
                logger.LogError(exception, "La configuración SMTP no permitió enviar un correo de restablecimiento.");
            }
        }

        TempData["Mensaje"] = "Si existe una cuenta con ese correo, recibirás un enlace para restablecer la contraseña.";
        return RedirectToAction(nameof(OlvidePassword));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult RestablecerPassword(string token)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (string.IsNullOrWhiteSpace(token) || token.Length != 64)
            return View("EnlaceRestablecimientoInvalido");
        return View(new RestablecimientoPasswordViewModel { Token = token });
    }

    [AllowAnonymous]
    [EnableRateLimiting("cliente-auth")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerPassword(RestablecimientoPasswordViewModel modelo)
    {
        if (!ModelState.IsValid)
            return View(modelo);

        if (!await cuentas.RestablecerPasswordAsync(CalcularHashToken(modelo.Token), modelo.Password))
            return View("EnlaceRestablecimientoInvalido");

        TempData["Mensaje"] = "Tu contraseña se cambió. Ya podés iniciar sesión.";
        return RedirectToAction(nameof(Ingresar));
    }

    private async Task CombinarCarritosAsync(int usuarioId)
    {
        var owner = HttpContext.Session.GetString("CarritoUsuarioId");
        var carritoSesion = new Dictionary<int, int>();
        if (owner is null)
        {
            var json = HttpContext.Session.GetString("Carrito");
            if (!string.IsNullOrWhiteSpace(json))
                carritoSesion = System.Text.Json.JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];
        }
        else if (int.TryParse(owner, out var ownerId) && ownerId == usuarioId)
        {
            carritoSesion.Clear();
        }

        var combinado = (await cuentas.ObtenerCarritoPersistenteAsync(usuarioId))
            .ToDictionary(item => item.Key, item => item.Value);
        foreach (var (varianteId, cantidad) in carritoSesion)
        {
            if (varianteId < 1 || cantidad < 1)
                continue;
            combinado.TryGetValue(varianteId, out var cantidadGuardada);
            combinado[varianteId] = (int)Math.Min(20L, (long)cantidadGuardada + cantidad);
        }

        if (carritoSesion.Count > 0)
            await cuentas.GuardarCarritoPersistenteAsync(usuarioId, combinado);
        HttpContext.Session.SetString("Carrito", System.Text.Json.JsonSerializer.Serialize(combinado));
        HttpContext.Session.SetString("CarritoUsuarioId", usuarioId.ToString());
    }

    private async Task IniciarSesionAsync(CuentaCliente cuenta)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, cuenta.UsuarioId.ToString()),
            new Claim(ClaimTypes.Name, cuenta.Nombre),
            new Claim(ClaimTypes.Email, cuenta.Correo),
            new Claim(ClaimTypes.Role, "Cliente")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private async Task<DireccionClienteViewModel> PrepararDireccionesAsync(int usuarioId, DireccionClienteViewModel modelo)
    {
        modelo.Direcciones = await cuentas.ListarDireccionesAsync(usuarioId);
        modelo.Zonas = (await compra.ListarZonasEnvioAsync()).ToList();
        return modelo;
    }

    private int ObtenerUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var usuarioId) || usuarioId < 1)
            throw new InvalidOperationException("La sesión del cliente no contiene un identificador válido.");
        return usuarioId;
    }

    private static string CalcularHashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
