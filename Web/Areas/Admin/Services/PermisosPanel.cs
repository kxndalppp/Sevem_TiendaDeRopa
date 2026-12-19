using System.Security.Claims;
using LogicaDeNegocio;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Web.Areas.Admin.Services;

public sealed class PermisosPanel(RequestDelegate siguiente)
{
    public static string? Requerido(string controlador, string accion) => (controlador, accion) switch
    {
        ("Admin","Panel" or "LiveStats") => "Resumen",
        ("Admin","Segmentos" or "Clientes" or "Cliente" or "CambiarSuspensionCliente") => "Clientes",
        ("Admin","Ventas" or "Exportar") => "Reportes",
        ("Admin","Resenas" or "CambiarModeracionResena" or "EliminarResena") => "Resenas",
        ("Admin","Envios" or "GuardarTarifa") => "Tarifas",
        ("Inventario","VentaPresencial") => "Venta",
        ("Inventario","Index" or "AgregarCategoria" or "Historial" or "Crear" or "Editar" or "Guardar" or "Modelo"
            or "Variantes" or "AgregarVariante" or "AjustarStock" or "Desactivar" or "Reactivar" or "Duplicar") => "Inventario",
        ("Pedidos","Index") => "Pedidos",
        ("Pedidos","Aprobar" or "Rechazar" or "Comprobantes") => "Pagos",
        ("Pedidos","Envios" or "RegistrarEnvio" or "MarcarEntregado") => "Envios",
        ("Caja","Index" or "Cerrar" or "RegistrarMovimiento") => "Caja",
        ("Codigos","Etiqueta" or "Consultar") => "Codigos",
        ("Abastecimiento","Proveedores" or "GuardarProveedor" or "Compras" or "Detalle" or "Recibir") => "Compras",
        ("Auditoria","Index" or "Registro") => "Auditoria",
        ("Rentabilidad","Egresos" or "Index" or "Informe" or "Gastos" or "RegistrarGasto" or "AnularGasto" or "Historial" or "Costo") => "Rentabilidad",
        ("ContenidoAdmin","Index" or "GuardarBanner" or "CambiarBanner" or "GuardarColeccion" or "GuardarSelecciones"
            or "GuardarPreguntaFrecuente" or "CambiarPreguntaFrecuente" or "EliminarPreguntaFrecuente"
            or "GuardarPaginaInformativa" or "GuardarMarca" or "EnviarAvisosLanzamiento") => "Contenido",
        ("Promociones","Index" or "Crear" or "Actualizar" or "CambiarEstado" or "Reglas" or "GuardarReglas") => "Promociones",
        ("Accesos","Personal" or "Index" or "Asignar") => "Accesos",
        ("Seguridad","Cuenta" or "Estado" or "Iniciar" or "Confirmar" or "Desactivar") => "SeguridadPersonal",
        _ => null
    };

    public async Task InvokeAsync(HttpContext contexto, AccesosPanel accesos)
    {
        var accion = contexto.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (accion is null || !accion.RouteValues.TryGetValue("area", out var area) || area != "Admin"
            || (accion.ControllerName == "Admin" && accion.ActionName is "Login" or "Configurar" or "CerrarSesion"))
        {
            await siguiente(contexto);
            return;
        }
        var perfil = int.TryParse(contexto.User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)
            ? await accesos.BuscarAsync(id) : null;
        if (perfil is null || perfil.VersionAcceso?.ToString("N") != contexto.User.FindFirstValue(DobleFactor.VersionClaim)
            || !AccesosPanel.Permite(perfil, Requerido(accion.ControllerName,accion.ActionName)))
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        contexto.Items[typeof(Abstracciones.PerfilPanel)] = perfil;
        await siguiente(contexto);
    }
}
