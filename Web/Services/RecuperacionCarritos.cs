using System.Data;
using System.Net.Mail;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Web.Services;

public sealed class RecuperacionCarritos(string conexion, IEmailSender correo, ILogger<RecuperacionCarritos> log)
{
    public async Task<int> ProcesarAsync(bool enviarCorreo, CancellationToken token)
    {
        await using var db = new SqlConnection(conexion);
        var ids = (await db.QueryAsync<long>(new CommandDefinition("dbo.sp_RecordarCarritos",
            commandType:CommandType.StoredProcedure, cancellationToken:token))).AsList();
        if (!enviarCorreo || !correo.IsConfigured || correo.PublicBaseUri is not { } baseUri)
            return ids.Count;

        var enlace = new Uri(baseUri, "/Cuenta/RetomarCarrito");
        foreach (var id in ids)
        {
            token.ThrowIfCancellationRequested();
            var email = await db.QuerySingleOrDefaultAsync<string>(new CommandDefinition("""
                SELECT u.Correo FROM dbo.NotificacionesCliente n
                JOIN dbo.Usuarios u ON u.UsuarioId=n.UsuarioId
                JOIN dbo.CarritosRecuperables c ON c.UsuarioId=u.UsuarioId
                WHERE n.NotificacionId=@id AND n.Leida=0
                    AND u.RecordatorioCarritoDesde<=c.UltimoCambio AND c.UltimoCambio<=n.CreadaEnUtc
                """, new { id }, cancellationToken:token));
            if (!MailAddress.TryCreate(email,out var destino) || destino.Address!=email) continue;
            try
            {
                await correo.SendAsync(destino.Address,"RAGESHIT | Tu carrito guardado",
                    $"Podés retomar tu compra ingresando con tu cuenta en {enlace}\nLos precios y las existencias pueden cambiar.");
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                log.LogWarning("Falló el correo del recordatorio {Id} ({Error})",id,ex.GetType().Name);
            }
        }
        return ids.Count;
    }
}

public sealed class DespachadorCarritos(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<DespachadorCarritos> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<RecuperacionCarritos>();
                await servicio.ProcesarAsync(bool.TryParse(config["Email:RecuperarCarritos"],out var activo) && activo,
                    stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError("Falló la recuperación de carritos ({Error})",ex.GetType().Name);
            }
        } while (await reloj.WaitForNextTickAsync(stoppingToken));
    }
}
