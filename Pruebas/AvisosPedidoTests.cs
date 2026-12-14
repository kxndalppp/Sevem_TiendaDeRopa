using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using Web.Services;
using Xunit;

public sealed partial class ReservasTests
{
    private sealed class CorreoPrueba : IEmailSender
    {
        public bool IsConfigured {get;set;} = true;
        public Uri? PublicBaseUri => new Uri("https://example.org/");
        public bool Fallar {get;set;}
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Mensajes = new();
        public Task SendAsync(string recipient,string subject,string message)
        {
            if (Fallar) throw new IOException();
            Mensajes.Enqueue($"{recipient} {subject} {message}");
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task AvisosPedidoConcurrentesYPago()
    {
        var correo = new CorreoPrueba();
        var servicio = new AvisosPedido(conexion,correo,NullLogger<AvisosPedido>.Instance);
        Task<bool> Tomar() => servicio.ProcesarUnoAsync(DateTime.UnixEpoch,default);
        var pedido = await Comprar(Guid.NewGuid());
        Assert.False(await Tomar());
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET Correo='prueba@example.com'");
        Assert.False(await servicio.ProcesarUnoAsync(DateTime.UtcNow.AddDays(1),default));
        Assert.Single(await Task.WhenAll(Tomar(),Tomar()),x=>x);
        Assert.Contains("Reserva confirmada",Assert.Single(correo.Mensajes));
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET VenceEn=DATEADD(minute,8,SYSUTCDATETIME())");
        Assert.True(await Tomar());
        Assert.Contains("vence pronto",correo.Mensajes.Last());
        Assert.False(await Tomar());
        await compra.AprobarPagoAsync(pedido.PedidoId,1);
        Assert.True(await Tomar());
        Assert.Contains("Pago aprobado",correo.Mensajes.Last());
        await compra.RegistrarEnvioAsync(pedido.PedidoId,"CR-123");
        Assert.True(await Tomar());
        Assert.Contains("CR-123",correo.Mensajes.Last());
        Assert.False(await Tomar());
        Assert.Equal(4,correo.Mensajes.Count);
    }

    [Fact]
    public async Task AvisosPedidoFalloYReservaEnRevision()
    {
        var correo = new CorreoPrueba { IsConfigured=false, Fallar=true };
        var servicio = new AvisosPedido(conexion,correo,NullLogger<AvisosPedido>.Instance);
        Task<bool> Tomar() => servicio.ProcesarUnoAsync(DateTime.UnixEpoch,default);
        await Comprar(Guid.NewGuid());
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET Correo='prueba@example.com'");
        Assert.False(await Tomar());
        correo.IsConfigured=true;
        Assert.True(await Tomar());
        Assert.False(await Tomar());
        Assert.Empty(correo.Mensajes);
        correo.Fallar=false;
        await db.ExecuteAsync("UPDATE dbo.AvisosPedido SET DisponibleDesde=SYSUTCDATETIME()");
        Assert.True(await Tomar());
        Assert.Single(correo.Mensajes);
        Assert.Equal(2,await db.ExecuteScalarAsync<int>("SELECT Intentos FROM dbo.AvisosPedido WHERE EnviadoEn IS NOT NULL"));
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET Estado='EnRevision',VenceEn=DATEADD(minute,5,SYSUTCDATETIME())");
        Assert.False(await Tomar());
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET Estado='Pendiente',VenceEn=DATEADD(minute,-1,SYSUTCDATETIME())");
        Assert.False(await Tomar());
    }
}
