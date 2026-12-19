using System.Text.Json;
using System.Threading.RateLimiting;
using Abstracciones;
using AccesoADatos;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Web.Services;
using Serilog;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSerilog(config => config
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console());
builder.Services.AddExceptionHandler<PaginasError>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
var conexion = builder.Configuration.GetConnectionString("Tienda")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Tienda.");
var enAzure = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID"));
if (enAzure)
{
    var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(conexion);
    if (sql.IntegratedSecurity || sql.TrustServerCertificate ||
        sql.Encrypt == Microsoft.Data.SqlClient.SqlConnectionEncryptOption.Optional ||
        string.IsNullOrWhiteSpace(sql.InitialCatalog))
        throw new InvalidOperationException("Configurá ConnectionStrings__Tienda con la base de Azure, cifrado y certificado validado.");
}
builder.Services.AddControllersWithViews(options => options.ModelBinderProviders.Insert(0,new MontoFormulario())).AddRazorOptions(options =>
    options.AreaViewLocationFormats.Insert(0, "/Views/{1}/{0}.cshtml"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ISession>(sp =>
    sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Session
    ?? throw new InvalidOperationException("La sesión requiere una solicitud activa."));
builder.Services.AddScoped<ServicioCarrito>();
builder.Services.AddScoped<ServicioCheckout>();
builder.Services.AddScoped<Web.Areas.Admin.Services.ExportadorReportes>();
builder.Services.AddHostedService<LiberadorReservas>();
builder.Services.AddScoped(sp => new AvisosPedido(conexion, sp.GetRequiredService<IEmailSender>(),
    sp.GetRequiredService<ILogger<AvisosPedido>>()));
builder.Services.AddHostedService<DespachadorAvisos>();
builder.Services.AddScoped(sp => new RecuperacionCarritos(conexion, sp.GetRequiredService<IEmailSender>(),
    sp.GetRequiredService<ILogger<RecuperacionCarritos>>()));
builder.Services.AddHostedService<DespachadorCarritos>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CacheNavegacion>();
builder.Services.AddSingleton<ModelosPrenda>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ["text/css", "text/javascript", "application/javascript", "image/svg+xml"];
});
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "TiendaRopa.Carrito";
    if (enAzure) options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});
builder.Services.AddScoped<ICatalogoDA>(_ => new CatalogoDA(conexion));
builder.Services.AddScoped<ICatalogoBL, CatalogoBL>();
builder.Services.AddScoped<ICompraDA>(_ => new CompraDA(conexion));
builder.Services.AddScoped<ICompraBL, CompraBL>();
builder.Services.AddScoped<IAdministracionDA>(_ => new AdministracionDA(conexion));
builder.Services.AddScoped<IAutenticacionAdminBL, AutenticacionAdminBL>();
builder.Services.AddScoped<IPasswordHasher<CuentaAdministrador>, PasswordHasher<CuentaAdministrador>>();
builder.Services.AddScoped<IFidelidadDA>(_ => new FidelidadDA(conexion));
builder.Services.AddScoped<ICuentaClienteDA>(_ => new CuentaClienteDA(conexion));
builder.Services.AddScoped<ICuentaClienteBL, CuentaClienteBL>();
builder.Services.AddScoped<IPasswordHasher<CuentaCliente>, PasswordHasher<CuentaCliente>>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton<IReviewImageStorage, AzureReviewImageStorage>();
builder.Services.AddScoped<IInventarioDA>(_ => new InventarioDA(conexion));
builder.Services.AddScoped<IInventarioBL, InventarioBL>();
builder.Services.AddScoped<IRentabilidadDA>(_ => new RentabilidadDA(conexion));
builder.Services.AddScoped<IRentabilidadBL, RentabilidadBL>();
builder.Services.AddScoped<IAbastecimientoDA>(_ => new AbastecimientoDA(conexion));
builder.Services.AddScoped<IAbastecimientoBL, AbastecimientoBL>();
builder.Services.AddScoped<IAuditoriaDA>(_ => new AuditoriaDA(conexion));
builder.Services.AddScoped<IAccesosPanelDA>(_ => new AccesosPanelDA(conexion));
builder.Services.AddScoped<AccesosPanel>();
builder.Services.AddScoped<IFactorPanelDA>(_ => new FactorPanelDA(conexion));
builder.Services.AddScoped<DobleFactor>();
builder.Services.AddScoped<IContenidoTiendaDA>(_ => new ContenidoTiendaDA(conexion));
builder.Services.AddScoped<IContenidoTiendaBL, ContenidoTiendaBL>();
builder.Services.AddSingleton<ActiveStorefrontTracker>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TiendaRopa.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = enAzure ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/Cuenta") ||
                context.Request.Path.StartsWithSegments("/Beneficios"))
            {
                var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
                context.Response.Redirect($"/Cuenta/Ingresar?returnUrl={returnUrl}");
            }
            else
            {
                context.Response.Redirect(options.LoginPath + context.Request.QueryString);
            }
            return Task.CompletedTask;
        };
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("factor-panel", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit=8, Window=TimeSpan.FromMinutes(1) }));
    options.AddPolicy("admin-login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("cliente-auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages(ctx => PaginasError.EsPagina(ctx.HttpContext.Request)
    ? PaginasError.Mostrar(ctx.HttpContext, ctx.HttpContext.Response.StatusCode)
    : Task.CompletedTask);
app.UseResponseCompression();
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers["Content-Security-Policy"] = "frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Query.ContainsKey("v") &&
            Path.GetExtension(ctx.File.Name) is ".js" or ".css" or ".webp")
            ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});
app.MapGet("/modelos/{id:int}.glb", async (int id, ModelosPrenda modelos, IInventarioBL inventario, HttpContext context) =>
{
    context.Response.Headers.CacheControl = "private, no-cache";
    if (id <= 0 || modelos.Url(id) is null ||
        await inventario.ObtenerProductoAsync(id) is not { Activo: true, Publicado: true })
        return Results.NotFound();
    var archivo = modelos.Abrir(id);
    return archivo is null ? Results.NotFound() : Results.Stream(archivo, "model/gltf-binary",
        lastModified: File.GetLastWriteTimeUtc(archivo.SafeFileHandle), enableRangeProcessing: true);
});
// Las sondas de App Service no deben crear sesiones ni visitas.
app.Map("/healthz", health => health.Run(async context =>
{
    context.Response.Headers.CacheControl = "no-store";
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
    timeout.CancelAfter(TimeSpan.FromSeconds(5));
    try
    {
        await using var db = new Microsoft.Data.SqlClient.SqlConnection(conexion);
        await db.OpenAsync(timeout.Token);
        await using var command = db.CreateCommand();
        command.CommandText = "SELECT TOP (0) PedidoId FROM dbo.Pedidos";
        await command.ExecuteNonQueryAsync(timeout.Token);
        context.Response.StatusCode = StatusCodes.Status200OK;
    }
    catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or OperationCanceledException or InvalidOperationException)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
    }
}));
app.UseSession();
app.UseRouting();
app.Use(async (context, next) =>
{
    var route = context.Request.RouteValues;
    if (route["area"]?.ToString() == "Admin" ||
        route["controller"]?.ToString() is "Cuenta" or "Beneficios" or "Compra")
        context.Response.Headers.CacheControl = "private, no-store";
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<Web.Areas.Admin.Services.AuditoriaAdmin>();
app.UseMiddleware<Web.Areas.Admin.Services.PermisosPanel>();
app.Use(async (context, next) =>
{
    const string cookieName = "TiendaRopa.Visitante";
    var path = context.Request.Path;
    var isPing = path.Equals("/_activity/ping", StringComparison.OrdinalIgnoreCase);
    var isAdmin = string.Equals(context.Request.RouteValues["area"]?.ToString(), "Admin", StringComparison.OrdinalIgnoreCase);
    var isPageRequest = (context.Request.Method is "GET" or "POST")
        && !isAdmin
        && !System.IO.Path.HasExtension(path.Value);

    if (!isPing && !isPageRequest)
    {
        await next();
        return;
    }

    if (!context.Request.Cookies.TryGetValue(cookieName, out var visitorId)
        || !Guid.TryParseExact(visitorId, "N", out _))
    {
        visitorId = Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(cookieName, visitorId, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = false,
            SameSite = SameSiteMode.Lax,
            Secure = enAzure || context.Request.IsHttps,
            Path = "/",
            MaxAge = TimeSpan.FromDays(1)
        });
    }

    var cartJson = context.Session.GetString("Carrito");
    var hasCart = false;
    if (!string.IsNullOrWhiteSpace(cartJson))
    {
        try
        {
            hasCart = (JsonSerializer.Deserialize<Dictionary<int, int>>(cartJson) ?? [])
                .Any(item => item.Value > 0);
        }
        catch (JsonException)
        {
            hasCart = false;
        }
    }

    context.RequestServices.GetRequiredService<ActiveStorefrontTracker>()
        .RecordActivity(visitorId, hasCart, DateTimeOffset.UtcNow);

    if (isPing)
    {
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return;
    }

    await next();
});
app.MapGet("/robots.txt", (HttpContext context) => Results.Text(
    $"User-agent: *{Environment.NewLine}Allow: /{Environment.NewLine}Sitemap: {SeoCatalogo.Base(context.Request)}/sitemap.xml{Environment.NewLine}",
    "text/plain"));
app.MapControllerRoute("producto", "producto/{id:int}/{slug}", new { controller = "Compra", action = "Producto" });
app.MapAreaControllerRoute("panel", "Admin", "{controller}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Catalogo}/{action=Index}/{id?}");
app.Run();
