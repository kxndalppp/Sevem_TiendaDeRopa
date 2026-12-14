using Abstracciones;
using Dapper;
using LogicaDeNegocio;
using Microsoft.Data.SqlClient;
using Xunit;

public sealed partial class ReservasTests
{
    private async Task<int> CrearPromo()
    {
        Assert.True(await new CompraBL(compra).CrearCuponAsync(new CuponDescuento
            { Codigo="UNICO", Tipo="Porcentaje", Valor=10, Activo=true }));
        return (await compra.ListarCuponesAsync()).Single(c=>c.Codigo=="UNICO").CuponId;
    }

    [Fact]
    public async Task CuponUltimoUsoConcurrenteYReserva()
    {
        var id = await CrearPromo();
        Assert.True(await compra.GuardarReglasAsync(id,new(null,1,null,false,null)));
        async Task<Guid?> Intentar(Guid intento,int variante)
        {
            try { await Comprar(intento,variante,"UNICO"); return intento; }
            catch(SqlException e) when(e.Number==50010) { return null; }
        }
        var resultados = await Task.WhenAll(Intentar(Guid.NewGuid(),1),Intentar(Guid.NewGuid(),2));
        var ganador = Assert.Single(resultados.OfType<Guid>());
        Assert.True((await Comprar(ganador,ganador==resultados[0]?1:2,"UNICO")).Repetido);
        Assert.Null(await compra.BuscarCuponActivoAsync("UNICO",null));
        await compra.RechazarPedidoAsync(await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos"));
        await Comprar(Guid.NewGuid(),2,"UNICO");
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET VenceEn=DATEADD(minute,-1,SYSUTCDATETIME()) WHERE Estado='Pendiente'");
        Assert.NotNull(await compra.BuscarCuponActivoAsync("UNICO",null));
    }

    [Fact]
    public async Task CuponVenceEnCostaRicaYSeRevalida()
    {
        var id = await CrearPromo();
        var bl = new CompraBL(compra);
        await bl.CotizarAsync(new Dictionary<int,int>{{2,1}},"UberFlash",0,"UNICO");
        Assert.False(await bl.GuardarReglasAsync(id,new(null,0,null,false,null)));
        Assert.True(await bl.GuardarReglasAsync(id,new(new DateTime(2020,1,1),null,null,false,null)));
        const string sql = "SELECT COUNT(*) FROM dbo.fn_CuponDisponible(@id,NULL,@hora)";
        Assert.Equal(1,await db.ExecuteScalarAsync<int>(sql,new{id,hora="2020-01-02T05:59:59"}));
        Assert.Equal(0,await db.ExecuteScalarAsync<int>(sql,new{id,hora="2020-01-02T06:00:00"}));
        Assert.Equal(50010,(await Assert.ThrowsAsync<SqlException>(()=>Comprar(Guid.NewGuid(),2,"UNICO"))).Number);
    }

    [Fact]
    public async Task CuponPersonalPrimeraCompraYLimiteIndividual()
    {
        var id = await CrearPromo();
        Task<int> Cliente(string correo) => db.QuerySingleAsync<int>("INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) OUTPUT INSERTED.UsuarioId VALUES('Prueba',@correo,'sin-acceso')",new{correo});
        var a = await Cliente("uno@example.com");
        var b = await Cliente("dos@example.com");
        var bl = new CompraBL(compra);
        Task Cotizar(int? usuario) => bl.CotizarAsync(new Dictionary<int,int>{{2,1}},"UberFlash",0,"UNICO",usuario);
        Assert.True(await bl.GuardarReglasAsync(id,new(null,null,null,false,b)));
        await Cotizar(b);
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(a));
        await db.ExecuteAsync("DELETE dbo.Usuarios WHERE UsuarioId=@b",new{b});
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(null));
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(a));
        Assert.True(await bl.GuardarReglasAsync(id,new(null,null,null,true,null)));
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(null));
        await Cotizar(a);
        await db.ExecuteAsync("INSERT dbo.CarritoCliente(UsuarioId,VarianteId,Cantidad) VALUES(@a,2,1)",new{a});
        await Comprar(Guid.NewGuid(),2,"UNICO",a);
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(a));
        Assert.True(await bl.GuardarReglasAsync(id,new(null,null,1,false,null)));
        await Assert.ThrowsAsync<ArgumentException>(()=>Cotizar(a));
        await Cotizar(await Cliente("tres@example.com"));
    }
}
