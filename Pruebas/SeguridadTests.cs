using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Controllers;
using Web.Areas.Admin.Controllers;
using Xunit;

public sealed class SeguridadTests
{
    [Fact]
    public void AccionesAdministrativasExigenRol()
    {
        var panel = typeof(AdminController).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Controller)) && t.Namespace == typeof(AdminController).Namespace).ToList();
        Assert.Contains(typeof(AdminController), panel);
        Assert.Contains(typeof(InventarioController), panel);
        foreach (var tipo in panel)
        {
            Assert.Equal("Admin", tipo.GetCustomAttribute<AreaAttribute>()?.RouteValue);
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
