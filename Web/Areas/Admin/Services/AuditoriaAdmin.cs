using System.Security.Claims;
using Abstracciones;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Web.Areas.Admin.Services;

public sealed class AuditoriaAdmin(RequestDelegate siguiente, ILogger<AuditoriaAdmin> logger)
{
    public async Task InvokeAsync(HttpContext contexto, IAuditoriaDA auditoria)
    {
        var accion = contexto.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (accion is null || !accion.RouteValues.TryGetValue("area", out var area) || area != "Admin"
            || !contexto.User.IsInRole("Admin")
            || !int.TryParse(contexto.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            || (HttpMethods.IsGet(contexto.Request.Method) && accion.ActionName != "Exportar"))
        {
            await siguiente(contexto);
            return;
        }

        var estado = StatusCodes.Status500InternalServerError;
        try
        {
            await siguiente(contexto);
            estado = contexto.Response.StatusCode;
        }
        finally
        {
            try
            {
                await auditoria.RegistrarAsync(id, accion.ControllerName, accion.ActionName, estado, contexto.TraceIdentifier);
            }
            catch (Exception ex)
            {
                // Una falla de auditoría no debe hacer que se reintente una venta ya confirmada.
                logger.LogError(ex, "Fallo de auditoría de {AdministradorId} en {Controlador}/{Accion}, HTTP {Estado}, solicitud {Solicitud}",
                    id, accion.ControllerName, accion.ActionName, estado, contexto.TraceIdentifier);
            }
        }
    }
}
