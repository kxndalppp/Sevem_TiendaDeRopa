using AccesoADatos;
using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using Web.Services;
using Xunit;

public sealed partial class ReservasTests
{
    private async Task<int> CarritoInactivo()
    {
        return await db.QuerySingleAsync<int>("""
            INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) VALUES ('Cliente','carrito@example.org','sin-acceso');
            DECLARE @id int=SCOPE_IDENTITY();
            INSERT dbo.CarritoCliente(UsuarioId,VarianteId,Cantidad,ActualizadoEnUtc)
            VALUES(@id,2,1,DATEADD(hour,-25,SYSUTCDATETIME()));
            SELECT @id;
            """);
    }

    [Fact]
    public async Task RecuperacionCarritoRespetaUltimoCambioStockYEstado()
    {
        int id = await CarritoInactivo();
        var correo = new CorreoPrueba();
        var servicio = new RecuperacionCarritos(conexion,correo,NullLogger<RecuperacionCarritos>.Instance);
        Task<int> Tomar() => servicio.ProcesarAsync(true,default);
        await db.ExecuteAsync("INSERT dbo.CarritoCliente(UsuarioId,VarianteId,Cantidad) VALUES(@id,1,1)",new{id});
        Assert.Equal(0,await Tomar());
        await db.ExecuteAsync("DELETE dbo.CarritoCliente WHERE VarianteId=1; UPDATE dbo.CarritoCliente SET Cantidad=20");
        Assert.Equal(0,await Tomar());
        await db.ExecuteAsync("UPDATE dbo.CarritoCliente SET Cantidad=1; UPDATE dbo.Usuarios SET Suspendida=1 WHERE UsuarioId=@id",new{id});
        Assert.Equal(0,await Tomar());
        await db.ExecuteAsync("UPDATE dbo.Usuarios SET Suspendida=0 WHERE UsuarioId=@id",new{id});
        Assert.Equal(1,await Tomar());
        Assert.Empty(correo.Mensajes);
        Assert.Equal(0,await Tomar());
        await db.ExecuteAsync("DELETE dbo.CarritoCliente");
        Assert.Equal(0,await Tomar());
    }

    [Theory]
    [InlineData(true,true,1)]
    [InlineData(true,false,0)]
    [InlineData(false,true,0)]
    public async Task RecuperacionCarritoUnSoloAvisoConPreferencia(bool activo,bool permiso,int cantidad)
    {
        var id = await CarritoInactivo();
        var cuentas = new CuentaClienteDA(conexion);
        Assert.True(await cuentas.ConfigurarRecordatorioAsync(id,true));
        await db.ExecuteAsync("UPDATE dbo.Usuarios SET RecordatorioCarritoDesde=DATEADD(day,-2,SYSUTCDATETIME()) WHERE UsuarioId=@id",new{id});
        if (!permiso) Assert.True(await cuentas.ConfigurarRecordatorioAsync(id,false));
        var correo = new CorreoPrueba();
        var servicio = new RecuperacionCarritos(conexion,correo,NullLogger<RecuperacionCarritos>.Instance);
        Task<int> Tomar() => servicio.ProcesarAsync(activo,default);
        Assert.Equal(1,(await Task.WhenAll(Tomar(),Tomar())).Sum());
        Assert.Equal(cantidad,correo.Mensajes.Count);
        if (cantidad==1) Assert.Contains("https://example.org/Cuenta/RetomarCarrito",Assert.Single(correo.Mensajes));
        Assert.Equal(1,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.NotificacionesCliente WHERE Tipo='CarritoAbandonado'"));
    }
}
