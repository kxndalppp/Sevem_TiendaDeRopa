using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Controllers;
using Web.Areas.Admin.Controllers;
using Web.Areas.Admin.Services;
using LogicaDeNegocio;
using Xunit;

public sealed class SeguridadTests
{
    [Fact]
    public void PanelDeniegaAccionesSinPermisoDeclarado()
    {
        var acciones = typeof(AdminController).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(AdminController).Namespace && t.IsSubclassOf(typeof(Controller)))
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly));
        foreach (var accion in acciones)
        {
            if (accion.DeclaringType == typeof(AdminController) && accion.Name is "Login" or "Configurar" or "CerrarSesion") continue;
            var permiso = PermisosPanel.Requerido(accion.DeclaringType!.Name.Replace("Controller",""),accion.Name);
            Assert.True(AccesosPanel.Permite(new(1,"Propietario","",""), permiso), accion.Name);
        }
        Assert.False(AccesosPanel.Permite(new(1,"Administrador","Accesos",""),"Accesos"));
        Assert.False(AccesosPanel.Permite(new(1,"Propietario","",""),null));
        Assert.True(AccesosPanel.Permite(new(1,"Envios","",""),"Envios"));
        Assert.False(AccesosPanel.Permite(new(1,"Envios","",""),"Pagos"));
        Assert.True(AccesosPanel.Permite(new(1,"Inventario","",""),"Compras"));
        Assert.False(AccesosPanel.Permite(new(1,"Inventario","",""),"Caja"));
    }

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
