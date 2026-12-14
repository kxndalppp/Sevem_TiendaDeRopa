using Abstracciones;
using AccesoADatos;
using Dapper;
using LogicaDeNegocio;
using Microsoft.Data.SqlClient;
using Xunit;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task AjustarUnaPiezaReservadaNoDuplicaStockAlCancelar()
    {
        var inventario = new InventarioDA(conexion);
        await db.ExecuteAsync("UPDATE dbo.Productos SET EsPiezaUnica=1 WHERE ProductoId=1");
        await Comprar(Guid.NewGuid());
        Assert.False(await inventario.AjustarStockAsync(1,1,1,2));
        Assert.False(await inventario.AgregarVarianteAsync(1,"XL","Gris",1));
        Assert.True(await inventario.AjustarStockAsync(1,1,0,2));
        await compra.RechazarPedidoAsync(await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos"));
        Assert.Equal(1,await Stock());
        Assert.True(await inventario.AjustarStockAsync(1,1,1,2));
    }

    [Fact]
    public async Task RecibirUnaReferenciaConcurrenteSumaStockUnaVez()
    {
        var admin = await CrearAdmin();
        var bl = new AbastecimientoBL(new AbastecimientoDA(conexion));
        var proveedor = (await bl.GuardarProveedorAsync(new(0,"Textiles","Contacto",true)))!.Value;
        var compra = new Recepcion(proveedor,"FAC-1",[new(2,3,6000.50m)]);
        var resultados = await Task.WhenAll(bl.RecibirAsync(compra,admin), bl.RecibirAsync(compra,admin));
        Assert.Single(resultados,x => !x.Repetida);
        Assert.Equal(resultados[0].CompraId,resultados[1].CompraId);
        Assert.Equal(8,await db.QuerySingleAsync<int>("SELECT Stock FROM dbo.Variantes WHERE VarianteId=2"));
        Assert.Equal(1,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.MovimientosInventario WHERE Motivo LIKE 'Compra de mercancía%'"));
        Assert.Equal(6000.50m,(await new RentabilidadDA(conexion).HistorialAsync(2))!.CostoAdquisicion);
        Assert.Equal(18001.50m,Assert.Single(await bl.ComprasAsync(proveedor,1)).Total);
        Assert.Equal(compra.Lineas.Single(),Assert.Single(await bl.DetalleAsync(resultados[0].CompraId)));
        var conflicto = await Assert.ThrowsAsync<SqlException>(() => bl.RecibirAsync(compra with { Lineas=[new(2,4,6000.50m)] },admin));
        Assert.Equal(51111,conflicto.Number);
        await bl.GuardarProveedorAsync(new(proveedor,"Textiles",null,false));
        Assert.False(Assert.Single(await bl.ProveedoresAsync()).Activo);
        await Assert.ThrowsAsync<SqlException>(() => bl.RecibirAsync(compra with { Referencia="FAC-2" },admin));
    }

    [Fact]
    public async Task RecepcionInvalidaNoAlteraExistenciasNiCostos()
    {
        var admin = await CrearAdmin();
        var bl = new AbastecimientoBL(new AbastecimientoDA(conexion));
        var proveedor = (await bl.GuardarProveedorAsync(new(0,"Prueba",null,true)))!.Value;
        var compra = new Recepcion(proveedor,"FAC-2",[new(2,2,5000),new(999,1,4000)]);
        await Assert.ThrowsAsync<SqlException>(() => bl.RecibirAsync(compra,admin));
        await db.ExecuteAsync("UPDATE dbo.Productos SET EsPiezaUnica=1 WHERE ProductoId=1");
        await Comprar(Guid.NewGuid());
        var error = await Assert.ThrowsAsync<SqlException>(() =>
            bl.RecibirAsync(compra with { Lineas=[new(1,1,500),new(2,1,500)] },admin));
        Assert.Equal(51115,error.Number);
        Assert.Empty(await bl.ComprasAsync(null,1));
        Assert.Equal(5,await db.QuerySingleAsync<int>("SELECT Stock FROM dbo.Variantes WHERE VarianteId=2"));
        Assert.Null((await new RentabilidadDA(conexion).HistorialAsync(2))!.CostoAdquisicion);
    }
}
