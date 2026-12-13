using Abstracciones;
using AccesoADatos;
using LogicaDeNegocio;

var builder = WebApplication.CreateBuilder(args);
var conexion = builder.Configuration.GetConnectionString("Tienda")!;
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ICatalogoDA>(_ => new CatalogoDA(conexion));
builder.Services.AddScoped<ICatalogoBL, CatalogoBL>();

var app = builder.Build();
app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Catalogo}/{action=Index}/{id?}");
app.Run();
