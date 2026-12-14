using Abstracciones;
using AccesoADatos;
using Dapper;
using Microsoft.Data.SqlClient;
using Xunit;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task VentaPresencialConcurrenteSeCobraUnaVezYRespetaElCierre()
    {
        var inventario = new InventarioDA(conexion);
        var vendedor = await CrearAdmin();
        var intento = Guid.NewGuid();
        Task<bool> Vender(Guid id, int variante = 1) => inventario.RegistrarVentaPresencialAsync(id, vendedor,
            "Efectivo", [new ItemVentaInventario { VarianteId = variante, Cantidad = 1 }]);
        var resultados = await Task.WhenAll(Vender(intento),Vender(intento));
        Assert.Single(resultados, repetida => repetida);
        Assert.Equal(0, await Stock());
        Assert.Equal(1,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.VentasPersona"));
        Assert.Equal(51122,(await Assert.ThrowsAsync<SqlException>(() => Vender(intento,2))).Number);
        var fecha = DateTime.UtcNow.AddHours(-6).Date;
        await inventario.CerrarCajaAsync(fecha,fecha.AddHours(6),fecha.AddHours(30),0,12000,0);
        Assert.True(await Vender(intento));
        Assert.Equal(50013,(await Assert.ThrowsAsync<SqlException>(() => Vender(Guid.NewGuid(),2))).Number);
        Assert.Equal(5,await db.QuerySingleAsync<int>("SELECT Stock FROM dbo.Variantes WHERE VarianteId=2"));
    }

    [Fact]
    public async Task PuntoDeVentaNoDescuentaUnProductoInactivo()
    {
        await db.ExecuteAsync("UPDATE dbo.Productos SET Activo=0 WHERE ProductoId=1");
        var vendedor = await CrearAdmin();
        var error = await Assert.ThrowsAsync<SqlException>(() =>
            new InventarioDA(conexion).RegistrarVentaPresencialAsync(Guid.NewGuid(),vendedor,"SINPE",
                [new() { VarianteId=1, Cantidad=1 }, new() { VarianteId=2, Cantidad=1 }]));
        Assert.Equal(50002,error.Number);
        Assert.Equal(6,await db.ExecuteScalarAsync<int>("SELECT SUM(Stock) FROM dbo.Variantes"));
        Assert.Equal(0,await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.VentasPersona"));
    }
}
