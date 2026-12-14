using AccesoADatos;
using Dapper;
using Microsoft.Data.SqlClient;
using Xunit;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task FidelidadSoloComprasPagadasYUnCanjeConcurrente()
    {
        var id = await db.ExecuteScalarAsync<int>("INSERT dbo.Usuarios(Nombre,Correo,PasswordHash) OUTPUT INSERTED.UsuarioId VALUES('Prueba','rewards@example.org','sin-acceso')");
        await db.ExecuteAsync("""
            UPDATE dbo.Productos SET Precio=112500 WHERE ProductoId=2;
            INSERT dbo.Cupones(Codigo,Tipo,Valor) VALUES('DESCUENTO','Porcentaje',10);
            INSERT dbo.CarritoCliente(UsuarioId,VarianteId,Cantidad) VALUES(@id,2,1);
            """,new { id });
        var pedido = await Comprar(Guid.NewGuid(),2,"DESCUENTO",id);
        var datos = new FidelidadDA(conexion);
        Assert.Equal(0,(await datos.ConsultarAsync(id))!.Saldo.Ganados);
        await compra.AprobarPagoAsync(pedido.PedidoId,1);
        Assert.Equal(101,(await datos.ConsultarAsync(id))!.Saldo.Ganados);
        var hoy = DateTime.UtcNow.AddHours(-6).Date;
        var reporte = await new RentabilidadDA(conexion).ReporteAsync(hoy.AddDays(-1),hoy,null);
        Assert.Equal(100m,reporte.PorcentajePagado);
        Assert.Equal(101250m,Assert.Single(reporte.Dias).Ingresos);
        Assert.Contains(reporte.SinVenta,p=>p.Id==1);
        Assert.DoesNotContain(reporte.SinVenta,p=>p.Id==2);
        async Task<(Guid intento,string? codigo)> Intentar(Guid intento)
        {
            try { return (intento,await datos.CanjearAsync(id,intento,2000)); }
            catch(SqlException e) when(e.Number==50137) { return (intento,null); }
        }
        var resultados = await Task.WhenAll(Intentar(Guid.NewGuid()),Intentar(Guid.NewGuid()));
        var ganador = Assert.Single(resultados,x=>x.codigo!=null);
        Assert.Equal(ganador.codigo,await datos.CanjearAsync(id,ganador.intento,2000));
        var cuenta = (await datos.ConsultarAsync(id))!;
        Assert.Equal(1,cuenta.Saldo.Disponibles);
        Assert.Equal("Plata",cuenta.Saldo.Nivel);
        var codigo = Assert.Single(cuenta.Premios).Codigo;
        Assert.Null(await compra.BuscarCuponActivoAsync(codigo,null));
        Assert.NotNull(await compra.BuscarCuponActivoAsync(codigo,id));
        await db.ExecuteAsync("EXEC dbo.sp_EliminarCuentaCliente @id",new { id });
        Assert.Null(await compra.BuscarCuponActivoAsync(codigo,null));
    }
}
