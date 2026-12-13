using System.Threading.RateLimiting;
using Abstracciones;
using AccesoADatos;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);
var conexion = builder.Configuration.GetConnectionString("Tienda")!;
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "TiendaRopa.Carrito";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(2);
});
builder.Services.AddScoped<ICatalogoDA>(_ => new CatalogoDA(conexion));
builder.Services.AddScoped<ICatalogoBL, CatalogoBL>();
builder.Services.AddScoped<ICompraDA>(_ => new CompraDA(conexion));
builder.Services.AddScoped<ICompraBL, CompraBL>();
builder.Services.AddSingleton<IAlmacenamientoComprobantes, AzureBlobComprobanteStore>();
builder.Services.AddScoped<IAdministracionDA>(_ => new AdministracionDA(conexion));
builder.Services.AddScoped<IAutenticacionAdminBL, AutenticacionAdminBL>();
builder.Services.AddScoped<IPasswordHasher<CuentaAdministrador>, PasswordHasher<CuentaAdministrador>>();
builder.Services.AddScoped<IInventarioDA>(_ => new InventarioDA(conexion));
builder.Services.AddScoped<IInventarioBL, InventarioBL>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TiendaRopa.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("admin-login", context => RateLimitPartition.GetFixedWindowLimiter(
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
app.UseStaticFiles();
app.UseSession();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Catalogo}/{action=Index}/{id?}");
app.Run();
