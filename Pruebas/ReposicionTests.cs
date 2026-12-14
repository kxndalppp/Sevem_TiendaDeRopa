using AccesoADatos;
using Dapper;
using Microsoft.Data.SqlClient;
using Xunit;

public sealed partial class ReservasTests
{
    private Task<int> ClienteReposicion(string correo) => db.QuerySingleAsync<int>("""
        INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) OUTPUT inserted.UsuarioId
        VALUES ('Prueba',@correo,'sin-acceso')
        """,new { correo });

    [Fact]
    public async Task ReposicionConcurrenteYSegundoCiclo()
    {
        var usuario = await ClienteReposicion("ropa@example.org");
        var cuentas = new CuentaClienteDA(conexion);
        Task<bool> Pedir() => cuentas.SolicitarAvisoReposicionAsync(usuario,2);
        Assert.False(await Pedir());
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=0 WHERE VarianteId=2");
        Assert.All(await Task.WhenAll(Pedir(),Pedir()),b=>Assert.True(b));
        Assert.Equal(1,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.AvisosReposicion"));
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=1 WHERE VarianteId=2; UPDATE dbo.Variantes SET Stock=2 WHERE VarianteId=2");
        const string consulta = "SELECT Mensaje FROM dbo.NotificacionesCliente WHERE Tipo='Reposicion'";
        var mensaje = await db.QuerySingleAsync<string>(consulta);
        Assert.Contains("Camiseta de prueba",mensaje);
        Assert.Contains("talla L",mensaje);
        Assert.Contains("Blanco",mensaje);
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=0 WHERE VarianteId=2");
        Assert.True(await Pedir());
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=1 WHERE VarianteId=2");
        Assert.Equal(2,(await db.QueryAsync<string>(consulta)).Count());
        await db.ExecuteAsync("EXEC dbo.sp_EliminarCuentaCliente @usuario",new { usuario });
        Assert.Equal(0,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.AvisosReposicion"));
    }

    [Fact]
    public async Task ReposicionPorReservaLiberadaConservaInventario()
    {
        var usuario = await ClienteReposicion("reserva@example.org");
        var cuentas = new CuentaClienteDA(conexion);
        var pedido = await Comprar(Guid.NewGuid());
        Assert.True(await cuentas.SolicitarAvisoReposicionAsync(usuario,1));
        await compra.RechazarPedidoAsync(pedido.PedidoId);
        Assert.Equal(1,await db.ExecuteScalarAsync<int>("SELECT Stock FROM dbo.Variantes WHERE VarianteId=1"));
        Assert.True(await new InventarioDA(conexion).DuplicarProductoAsync(1)>0);
        Assert.Equal(usuario,await db.QuerySingleAsync<int>("SELECT UsuarioId FROM dbo.NotificacionesCliente WHERE Tipo='Reposicion'"));
    }

    [Fact]
    public async Task ReposicionOcultaCanceladaYSuspendida()
    {
        var a = await ClienteReposicion("a@example.org");
        var b = await ClienteReposicion("b@example.org");
        var cuentas = new CuentaClienteDA(conexion);
        await db.ExecuteAsync("UPDATE dbo.Variantes SET Stock=0");
        Assert.True(await cuentas.SolicitarAvisoReposicionAsync(a,1));
        Assert.False(await cuentas.CancelarAvisoReposicionAsync(b,1));
        Assert.True(await cuentas.SolicitarAvisoReposicionAsync(a,2));
        Assert.True(await cuentas.CancelarAvisoReposicionAsync(a,2));
        Assert.True(await cuentas.SolicitarAvisoReposicionAsync(b,2));
        await db.ExecuteAsync("""
            UPDATE dbo.Usuarios SET Suspendida=1 WHERE UsuarioId=@b;
            UPDATE dbo.Productos SET Publicado=0 WHERE ProductoId=1;
            UPDATE dbo.Variantes SET Stock=3;
            """,new { b });
        const string sql = "SELECT UsuarioId FROM dbo.NotificacionesCliente WHERE Tipo='Reposicion'";
        Assert.Empty(await db.QueryAsync<int>(sql));
        Assert.Equal(50030,(await Assert.ThrowsAsync<SqlException>(()=>cuentas.SolicitarAvisoReposicionAsync(a,1))).Number);
        await db.ExecuteAsync("UPDATE dbo.Productos SET Publicado=1 WHERE ProductoId=1");
        Assert.Equal(a,await db.QuerySingleAsync<int>(sql));
        Assert.True(await cuentas.CancelarAvisoReposicionAsync(b,2));
    }
}
