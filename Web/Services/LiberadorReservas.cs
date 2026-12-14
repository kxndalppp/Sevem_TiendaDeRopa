using System.Data;
using Microsoft.Data.SqlClient;

namespace Web.Services;

public sealed class LiberadorReservas(IConfiguration config, ILogger<LiberadorReservas> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var db = new SqlConnection(config.GetConnectionString("Tienda"));
                await db.OpenAsync(stoppingToken);
                await using var command = new SqlCommand("dbo.sp_LiberarPedidosVencidos", db)
                {
                    CommandType = CommandType.StoredProcedure
                };
                await command.ExecuteNonQueryAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Falló la liberación de reservas. Se reintentará en un minuto.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
