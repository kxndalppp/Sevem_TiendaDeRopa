using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Controllers;
using Xunit;

public sealed class SeguridadTests
{
    [Fact]
    public void AccionesAdministrativasExigenRol()
    {
        Type[] panel = [typeof(AdminController), typeof(CajaController), typeof(ContenidoAdminController),
            typeof(InventarioController), typeof(PedidosController), typeof(PromocionesController)];
        foreach (var tipo in panel)
        {
            Assert.Equal("Admin", tipo.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
            Assert.Null(tipo.GetCustomAttribute<AllowAnonymousAttribute>());
            foreach (var metodo in tipo.GetMethods().Where(m => m.IsDefined(typeof(AllowAnonymousAttribute))))
                Assert.True(tipo == typeof(AdminController) && metodo.Name is "Login" or "Configurar");
        }
    }

    [Fact]
    public void FormulariosPostExigenAntifalsificacion()
    {
        var acciones = typeof(CompraController).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Controller)))
            .SelectMany(t => t.GetMethods()).Where(m => m.IsDefined(typeof(HttpPostAttribute)));
        Assert.NotEmpty(acciones);
        Assert.All(acciones, m => Assert.True(m.IsDefined(typeof(ValidateAntiForgeryTokenAttribute)), m.Name));
    }
}
