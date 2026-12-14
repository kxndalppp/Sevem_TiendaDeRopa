using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Net.Mail;

namespace Web.Services;

public sealed class AvisosPedido(string conexion, IEmailSender correo, ILogger<AvisosPedido> log)
{
    private sealed class Aviso
    {
        public int PedidoId { get; set; }
        public string Tipo { get; set; } = "";
        public string Correo { get; set; } = "";
        public DateTime VenceEn { get; set; }
        public string? Guia { get; set; }
        public int Intentos { get; set; }
    }

    public async Task<bool> ProcesarUnoAsync(DateTime desdeUtc, CancellationToken token)
    {
        if (!correo.IsConfigured) return false;
        await using var db = new SqlConnection(conexion);
        var aviso = await db.QuerySingleOrDefaultAsync<Aviso>(new CommandDefinition(
            "dbo.sp_TomarAvisoPedido", new { Desde=desdeUtc }, commandType:CommandType.StoredProcedure,
            cancellationToken:token));
        if (aviso is null) return false;

        var hora = aviso.VenceEn.AddHours(-6).ToString("dd/MM/yyyy HH:mm",System.Globalization.CultureInfo.InvariantCulture);
        var (asunto, texto) = aviso.Tipo switch
        {
            "Reserva" => ("Reserva confirmada", $"Reservamos tus prendas hasta el {hora} (hora de Costa Rica). El pago sigue pendiente."),
            "Vencimiento" => ("Tu reserva vence pronto", $"Tu reserva vence el {hora} (hora de Costa Rica). Si ya reportaste el pago, podés ignorar este aviso."),
            "Pago" => ("Pago aprobado", "Confirmamos el pago de tu pedido."),
            "Envio" => ("Pedido enviado", $"Tu pedido salió de la tienda. Número de guía {aviso.Guia}."),
            _ => throw new InvalidOperationException()
        };
        try
        {
            if (!MailAddress.TryCreate(aviso.Correo,out var destino) || destino.Address != aviso.Correo)
                throw new FormatException();
            await correo.SendAsync(destino.Address,$"RAGESHIT | {asunto} · Pedido #{aviso.PedidoId}",texto);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            log.LogWarning("Aviso {Tipo} del pedido {PedidoId}, intento {Intento} fallido ({Error})",
                aviso.Tipo,aviso.PedidoId,aviso.Intentos,ex.GetType().Name);
            return true;
        }
        await db.ExecuteAsync("""
            UPDATE dbo.AvisosPedido SET EnviadoEn=SYSUTCDATETIME()
            WHERE PedidoId=@PedidoId AND Tipo=@Tipo AND EnviadoEn IS NULL
            """,new { aviso.PedidoId,aviso.Tipo });
        return true;
    }
}

public sealed class DespachadorAvisos(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<DespachadorAvisos> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var inicio = config["Email:PedidosDesdeUtc"];
        if (string.IsNullOrWhiteSpace(inicio)) return;
        if (!DateTimeOffset.TryParseExact(inicio,"yyyy-MM-dd'T'HH:mm:ss'Z'",System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal,out var desde))
        {
            log.LogError("Fecha inválida en Email:PedidosDesdeUtc. Avisos desactivados.");
            return;
        }

        using var reloj = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var servicio = scope.ServiceProvider.GetRequiredService<AvisosPedido>();
                for (int i=0; i<30 && !stoppingToken.IsCancellationRequested; i++)
                    if (!await servicio.ProcesarUnoAsync(desde.UtcDateTime,stoppingToken)) break;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError("No se pudo procesar la cola de avisos de pedidos ({Error})",ex.GetType().Name);
            }
        } while (await reloj.WaitForNextTickAsync(stoppingToken));
    }
}
