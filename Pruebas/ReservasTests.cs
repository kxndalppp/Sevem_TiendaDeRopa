using System.Text.RegularExpressions;
using AccesoADatos;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Web.Services;
using Xunit;

public sealed class ReservasTests : IAsyncLifetime
{
    private readonly string nombre = $"SevemPruebas_{Guid.NewGuid():N}";
    private readonly SqlConnection db = new();
    private CompraDA compra = null!;
    private string conexion = null!;

    public async Task InitializeAsync()
    {
        var config = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("SEVEM_TEST_SQL")
            ?? throw new InvalidOperationException("Configurá SEVEM_TEST_SQL con una instancia de pruebas."))
            { InitialCatalog = "master", Pooling = false };
        db.ConnectionString = config.ConnectionString;
        await db.OpenAsync();
        await db.ExecuteAsync($"CREATE DATABASE [{nombre}]");
        await db.ChangeDatabaseAsync(nombre);
        config.InitialCatalog = nombre;
        conexion = config.ConnectionString;
        compra = new CompraDA(conexion);
        foreach (var archivo in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "SQL"), "*.sql").Order(StringComparer.Ordinal))
        {
            var script = await File.ReadAllTextAsync(archivo);
            foreach (var lote in Regex.Split(script, @"(?im)^\s*GO\s*$"))
            {
                if (string.IsNullOrWhiteSpace(lote) || Regex.IsMatch(lote, @"(?im)^\s*(CREATE DATABASE|USE) TiendaRopa;"))
                    continue;
                try { await db.ExecuteAsync(lote); }
                catch (SqlException ex) { throw new Exception($"{Path.GetFileName(archivo)}: {ex.Message}", ex); }
            }
        }
        Migraciones.Migrador.Ejecutar(conexion, true);
    }

    [Fact]
    public async Task ExportacionDeExistenciasIncluyeVariantesYRespetaMarca()
    {
        var inventario = new InventarioDA(conexion);
        var todas = (await inventario.ListarExistenciasAsync(null)).ToList();
        Assert.Equal(2, todas.Count);
        var fila = Assert.Single(await inventario.ListarExistenciasAsync(2));
        Assert.Equal("rag3sh!t", fila.Marca);
        Assert.Equal("L", fila.Talla);
        Assert.Equal(5, fila.Stock);
        Assert.Contains(fila, todas);
    }

    [Fact]
    public async Task MigracionDeReservasSeRegistraUnaSolaVez()
    {
        Assert.Equal(0, Migraciones.Migrador.Ejecutar(conexion, true));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.SevemMigraciones WHERE ScriptName LIKE '%tienda_db_24_reservas_pendientes.sql'"));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Pedidos') AND name='IX_Pedidos_Pendientes_VenceEn' AND has_filter=1"));
    }

    public async Task DisposeAsync()
    {
        if (db.State == System.Data.ConnectionState.Open)
        {
            await db.ChangeDatabaseAsync("master");
            await db.ExecuteAsync($"DROP DATABASE IF EXISTS [{nombre}]");
        }
        await db.DisposeAsync();
    }

    private Task<Abstracciones.PedidoCreado> Comprar(Guid intento, int variante = 1, string? cupon = null, int? usuario = null) =>
        compra.CrearPedidoAsync(intento, usuario, "Prueba", "88888888", null, "UberFlash", "Coordinar", 0, cupon, [(variante, 1)]);

    private Task<int> Stock() => db.ExecuteScalarAsync<int>("SELECT Stock FROM dbo.Variantes WHERE VarianteId = 1");

    [Fact]
    public async Task VentasPorPagoEnMedianocheDeCostaRica()
    {
        await Comprar(Guid.NewGuid());
        var id = await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos");
        await compra.AprobarPagoAsync(id, 1);
        Assert.Single(await compra.ListarVentasDiariasAsync(7));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("SELECT COUNT(PagadoEn) FROM dbo.Pedidos"));
        await db.ExecuteAsync("""
            UPDATE dbo.Pedidos SET PagadoEn='2026-01-02T05:59:59';
            INSERT dbo.VentasPersona(MetodoPago,Fecha) VALUES ('Efectivo','2026-01-02T06:00:00');
            INSERT dbo.VentaPersonaDetalle(VentaId,VarianteId,Cantidad,PrecioUnitario) VALUES (SCOPE_IDENTITY(),1,1,5000);
            """);
        var dia = new DateTime(2026,1,1);
        var web = await compra.ObtenerReporteVentasAsync(dia, dia, null);
        Assert.Equal(dia, Assert.Single(web.VentasDiarias).Fecha);
        var pos = await compra.ObtenerReporteVentasAsync(dia.AddDays(1), dia.AddDays(1), null);
        Assert.Equal(5000m, Assert.Single(pos.VentasDiarias).Total);
        await Assert.ThrowsAsync<SqlException>(() => compra.RechazarPedidoAsync(id));
        Assert.Equal(0, await Stock());
    }

    [Fact]
    public async Task CancelarDosVecesDevuelveUnaUnidad()
    {
        await Comprar(Guid.NewGuid());
        var id = await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos");
        await compra.RechazarPedidoAsync(id);
        await Assert.ThrowsAsync<SqlException>(() => compra.RechazarPedidoAsync(id));
        Assert.Equal(1, await Stock());
    }

    [Fact]
    public async Task CotizarNoReservaYConfirmarRevalida()
    {
        var bl = new LogicaDeNegocio.CompraBL(compra);
        var carrito = new Dictionary<int, int> { [1] = 1 };
        await db.ExecuteAsync("""
            INSERT dbo.Cupones(Codigo,Tipo,Valor,Activo) VALUES ('TEST-1','Porcentaje',12.5,1);
            UPDATE dbo.ZonasEnvio SET Tarifa=2500 WHERE ZonaId=1;
            """);
        var baseSinCupon = await bl.CotizarAsync(carrito, "UberFlash", 0, null);
        var oferta = await bl.CotizarAsync(carrito, "Correos", 1, " test-1 ");
        Assert.Equal(baseSinCupon.Total, oferta.Subtotal);
        Assert.Equal(decimal.Round(oferta.Subtotal / 8, 2, MidpointRounding.AwayFromZero), oferta.Descuento);
        Assert.Equal(oferta.Subtotal - oferta.Descuento + 2500, oferta.Total);
        await db.ExecuteAsync("UPDATE dbo.Cupones SET Tipo='MontoFijo', Valor=99999999 WHERE Codigo='TEST-1'");
        Assert.Equal(0m, (await bl.CotizarAsync(carrito, "UberFlash", 0, "TEST-1")).Total);
        await db.ExecuteAsync("UPDATE dbo.Cupones SET Activo=0 WHERE Codigo='TEST-1'");
        await Assert.ThrowsAsync<ArgumentException>(() => bl.CotizarAsync(carrito, "UberFlash", 0, "TEST-1"));
        await Assert.ThrowsAsync<ArgumentException>(() => bl.CotizarAsync(carrito, "Correos", -1, null));
        Assert.Equal(50010, (await Assert.ThrowsAsync<SqlException>(() => Comprar(Guid.NewGuid(), cupon: "TEST-1"))).Number);
        Assert.Equal(1, await Stock());
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Pedidos"));
    }

    [Fact]
    public async Task ReintentosConcurrentesReservanUnaSolaVez()
    {
        var intento = Guid.NewGuid();
        var pedidos = await Task.WhenAll(Comprar(intento), Comprar(intento));
        Assert.Equal(pedidos[0].Codigo, pedidos[1].Codigo);
        Assert.Single(pedidos, p => p.Repetido);
        Assert.Equal(pedidos[0].Codigo, await compra.BuscarConfirmacionAsync(intento, null));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Pedidos"));
        Assert.Equal(0, await Stock());
    }

    [Fact]
    public async Task DosCompradoresUnaUnidad()
    {
        async Task<bool> Intentar()
        {
            try { await Comprar(Guid.NewGuid()); return true; }
            catch (SqlException ex) when (ex.Number == 50002) { return false; }
        }
        Assert.Single(await Task.WhenAll(Intentar(), Intentar()), ok => ok);
        Assert.Equal(0, await Stock());
    }

    [Fact]
    public async Task CuponInvalidoYProductoOcultoNoReservan()
    {
        var intento = Guid.NewGuid();
        Assert.Equal(50010, (await Assert.ThrowsAsync<SqlException>(() => Comprar(intento, cupon: "INVALIDO"))).Number);
        await db.ExecuteAsync("UPDATE dbo.Productos SET Publicado = 0");
        Assert.Equal(50002, (await Assert.ThrowsAsync<SqlException>(() => Comprar(intento))).Number);
        Assert.Equal(1, await Stock());
        Assert.Null(await compra.BuscarConfirmacionAsync(intento, null));
    }

    [Fact]
    public async Task CarritoPersistenteSeLimpiaSoloAlConfirmar()
    {
        var usuario = await db.ExecuteScalarAsync<int>("""
            INSERT INTO dbo.Usuarios (Nombre, Correo, PasswordHash) VALUES ('Prueba','test@example.com','test');
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """);
        await db.ExecuteAsync("INSERT INTO dbo.CarritoCliente (UsuarioId, VarianteId, Cantidad) VALUES (@usuario,2,1)", new { usuario });
        var intento = Guid.NewGuid();
        await Assert.ThrowsAsync<SqlException>(() => Comprar(intento, 2, "INVALIDO", usuario));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.CarritoCliente"));
        var pedido = await Comprar(intento, 2, usuario: usuario);
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.CarritoCliente"));
        Assert.Equal(pedido.Codigo, await compra.BuscarConfirmacionAsync(intento, usuario));
        Assert.Null(await compra.BuscarConfirmacionAsync(intento, null));
        Assert.Equal(50002, (await Assert.ThrowsAsync<SqlException>(() => Comprar(Guid.NewGuid(), 2, usuario: usuario))).Number);
    }

    [Fact]
    public async Task VencimientoAutomaticoDevuelveUnaSolaUnidad()
    {
        await Comprar(Guid.NewGuid());
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET VenceEn = DATEADD(minute,-1,SYSUTCDATETIME())");
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
            { ["ConnectionStrings:Tienda"] = conexion }).Build();
        using var servicio = new LiberadorReservas(config, NullLogger<LiberadorReservas>.Instance);
        await servicio.StartAsync(default);
        try
        {
            for (int i = 0; i < 100 && await Stock() == 0; i++) await Task.Delay(100);
            Assert.Equal(1, await Stock());
            await db.ExecuteAsync("EXEC dbo.sp_LiberarPedidosVencidos");
            Assert.Equal(1, await Stock());
        }
        finally { await servicio.StopAsync(default); }
    }
}
