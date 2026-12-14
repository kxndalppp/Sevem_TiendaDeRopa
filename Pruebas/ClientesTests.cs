using AccesoADatos;
using Dapper;
using Xunit;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task SegmentosUsanPagoRealYElUltimoCambioDeCadaCarrito()
    {
        await db.ExecuteAsync("""
            INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) VALUES ('Cliente uno','uno@example.org','sin-acceso');
            DECLARE @uno int=SCOPE_IDENTITY();
            INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) VALUES ('Cliente dos','dos@example.org','sin-acceso');
            DECLARE @dos int=SCOPE_IDENTITY();
            INSERT dbo.CarritoCliente(UsuarioId,VarianteId,Cantidad,ActualizadoEnUtc)
            VALUES (@uno,1,1,DATEADD(day,-2,SYSUTCDATETIME())),(@uno,2,1,SYSUTCDATETIME()),
                   (@dos,1,1,DATEADD(day,-2,SYSUTCDATETIME()));
            INSERT dbo.Pedidos(UsuarioId,NombreCliente,Telefono,MetodoEntrega,Direccion,Estado,CreadoEn,PagadoEn)
            SELECT @uno,'Prueba','88888888','UberFlash','Coordinar','Pagado',DATEADD(year,-2,SYSUTCDATETIME()),SYSUTCDATETIME()
            FROM (VALUES(1),(2),(3)) AS pedidos(n);
            """);
        var cuentas = new CuentaClienteDA(conexion);
        var pagina = await cuentas.ListarClientesAdministrativosAsync("uno",1,25,"frecuentes");
        Assert.Equal(1, pagina.Total);
        Assert.Equal(3,Assert.Single(pagina.Clientes).PedidosAprobados12Meses);
        Assert.Equal(1,pagina.Segmentos.Inactivos);
        Assert.Equal(1,pagina.Segmentos.Recurrentes);
        Assert.Equal(2,pagina.Segmentos.ConCarrito);
        Assert.Equal(1,pagina.Segmentos.CarritosSinCambios24h);
        var vacia = await cuentas.ListarClientesAdministrativosAsync("uno",1,25,"inactivos");
        Assert.Empty(vacia.Clientes);
        Assert.Equal(pagina.Segmentos, vacia.Segmentos);
    }
}
