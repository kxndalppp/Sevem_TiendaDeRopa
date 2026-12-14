using System.Text.RegularExpressions;
using AccesoADatos;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Web.Services;
using Xunit;

public sealed partial class ReservasTests : IAsyncLifetime
{
    private readonly string nombre = $"RageshitPruebas_{Guid.NewGuid():N}";
    private readonly SqlConnection db = new();
    private CompraDA compra = null!;
    private string conexion = null!;

    public async Task InitializeAsync()
    {
        var config = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("RAGESHIT_TEST_SQL")
            ?? throw new InvalidOperationException("Configurá RAGESHIT_TEST_SQL con una instancia de pruebas."))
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
            // Caso histórico aislado para verificar filtros de marca y piezas únicas.
            if (Path.GetFileName(archivo) == "tienda_db_03_prueba.sql")
                await db.ExecuteAsync("""
                    SET IDENTITY_INSERT dbo.Marcas ON;
                    INSERT dbo.Marcas(MarcaId,Nombre) VALUES(1,'Pruebas de inventario');
                    SET IDENTITY_INSERT dbo.Marcas OFF;
                    UPDATE dbo.Productos SET MarcaId=1 WHERE ProductoId=1;
                    """);
        }
        Migraciones.Migrador.Ejecutar(conexion, true);
    }

    private Task<int> CrearAdmin() => db.ExecuteScalarAsync<int>("""
        INSERT dbo.Usuarios(Nombre,Correo,PasswordHash,Rol)
        OUTPUT inserted.UsuarioId VALUES ('Prueba','admin@example.invalid','no-utilizable','Admin');
        """);

    [Fact]
    public async Task GastosSonIdempotentesYAnularNoModificaLaCaja()
    {
        var admin = await CrearAdmin();
        var bl = new LogicaDeNegocio.RentabilidadBL(new RentabilidadDA(conexion));
        var fecha = new DateTime(2025,12,15);
        var movimiento = await db.ExecuteScalarAsync<long>("""
            INSERT dbo.MovimientosCaja(FechaCaja,Tipo,Descripcion,Monto)
            OUTPUT inserted.MovimientoCajaId VALUES (@fecha,'Egreso','Servicios',2500)
            """, new { fecha });
        var gasto = new Abstracciones.GastoNuevo(Guid.NewGuid(), fecha, "Local", "Servicios", 2500, movimiento);
        Assert.Equal(0m, (await bl.ReporteAsync(fecha,fecha,null)).GastosOperativos);
        var ids = await Task.WhenAll(bl.GuardarGastoAsync(gasto,admin), bl.GuardarGastoAsync(gasto,admin));
        Assert.Equal(ids[0], ids[1]);
        await Assert.ThrowsAsync<SqlException>(() => bl.GuardarGastoAsync(gasto with { Monto=3000 },admin));
        await Assert.ThrowsAsync<SqlException>(() => bl.GuardarGastoAsync(gasto with { IntentoId=Guid.NewGuid() },admin));
        Assert.Equal(-2500m, (await bl.ReporteAsync(fecha,fecha,null)).ResultadoOperativo);
        Assert.Null((await bl.ReporteAsync(fecha,fecha,1)).ResultadoOperativo);
        Assert.Equal(2500m, (await bl.ReporteAsync(fecha.AddDays(1),fecha.AddDays(1),null)).GastosAnteriores);
        Assert.True(await bl.AnularGastoAsync(ids[0],"Corrección",admin));
        Assert.False(await bl.AnularGastoAsync(ids[0],"Otra vez",admin));
        Assert.Equal("Corrección", Assert.Single(await bl.GastosAsync(fecha,fecha)).MotivoAnulacion);
        Assert.Equal(0m, (await bl.ReporteAsync(fecha,fecha,null)).GastosOperativos);
        Assert.Equal(2500m, await db.QuerySingleAsync<decimal>("SELECT Monto FROM dbo.MovimientosCaja"));
    }

    [Fact]
    public async Task CostosSeConservanPorVentaYElDescuentoSeDistribuyePorMarca()
    {
        var bl = new LogicaDeNegocio.RentabilidadBL(new RentabilidadDA(conexion));
        var admin = await CrearAdmin();
        await bl.RegistrarCostoAsync(1, 7000, admin);
        await bl.RegistrarCostoAsync(1, 7000, admin);
        await bl.RegistrarCostoAsync(2, 8000, admin);
        await db.ExecuteAsync("INSERT dbo.Cupones(Codigo,Tipo,Valor,Activo) VALUES ('AHORRO','MontoFijo',1000,1)");
        await compra.CrearPedidoAsync(Guid.NewGuid(), null, "Prueba", "88888888", null, "UberFlash",
            "Coordinar", 0, "AHORRO", [(1,1),(2,1)]);
        await bl.RegistrarCostoAsync(1, 10000, admin);
        await compra.AprobarPagoAsync(await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos"), admin);
        await new InventarioDA(conexion).RegistrarVentaPresencialAsync(Guid.NewGuid(), admin, "Efectivo",
            [new() { VarianteId=2, Cantidad=2 }]);
        await db.ExecuteAsync("UPDATE dbo.Productos SET Precio=17000 WHERE ProductoId=2");
        var hoy = DateTime.UtcNow.AddHours(-6).Date;
        var reporte = await bl.ReporteAsync(hoy.AddDays(-1), hoy.AddDays(1), null);
        Assert.Equal(56000m, reporte.Total.Ingresos);
        Assert.Equal(31000m, reporte.Total.CostoRegistrado);
        Assert.Equal(25000m, reporte.Total.GananciaBruta);
        Assert.Equal(44.64m, reporte.Total.MargenPorcentaje);
        Assert.Equal(28000m, reporte.Total.TicketPromedio);
        Assert.Equal(16000m, reporte.InventarioActual.ValorAlCosto);
        Assert.Equal(34000m, reporte.InventarioActual.ValorDeVenta);
        Assert.Equal(56000m, reporte.Desglose.Where(f => f.Grupo == "Canal").Sum(f => f.Ingresos));
        Assert.Equal(11555.56m, reporte.Desglose.Single(f => f.Grupo == "Marca" && f.Id == 1).Ingresos);
        var marca = await bl.ReporteAsync(hoy.AddDays(-1), hoy.AddDays(1), 2);
        Assert.Equal(44444.44m, marca.Total.Ingresos);
        Assert.Equal(marca.Total.Ingresos, (await compra.ObtenerReporteVentasAsync(hoy.AddDays(-1), hoy.AddDays(1), 2)).TotalPrendas);
        Assert.Equal(2, (await bl.HistorialAsync(1))!.Costos.Count);
        Assert.Equal(15000m, Assert.Single((await bl.HistorialAsync(2))!.Precios).Anterior);
    }

    [Fact]
    public async Task CostosDesconocidosNoSeContabilizanComoCero()
    {
        var bl = new LogicaDeNegocio.RentabilidadBL(new RentabilidadDA(conexion));
        var admin = await CrearAdmin();
        await Assert.ThrowsAsync<ArgumentException>(() => bl.RegistrarCostoAsync(1, -1, admin));
        await Assert.ThrowsAsync<ArgumentException>(() => bl.RegistrarCostoAsync(1, 1.234m, admin));
        await Assert.ThrowsAsync<SqlException>(() => bl.RegistrarCostoAsync(1, 1, admin+1));
        await Comprar(Guid.NewGuid());
        await compra.AprobarPagoAsync(await db.QuerySingleAsync<int>("SELECT PedidoId FROM dbo.Pedidos"), admin);
        await bl.RegistrarCostoAsync(1, 4000, admin);
        await db.ExecuteAsync("UPDATE dbo.Pedidos SET PagadoEn='2026-05-03T06:00:00'");
        var dia = new DateTime(2026,5,3);
        var actual = await bl.ReporteAsync(dia, dia, null);
        Assert.Equal(1, actual.Total.UnidadesSinCosto);
        Assert.Null(actual.Total.GananciaBruta);
        Assert.Null(actual.Total.MargenPorcentaje);
        Assert.Null(actual.InventarioActual.ValorAlCosto);
        var siguiente = await bl.ReporteAsync(dia.AddDays(1), dia.AddDays(1), null);
        Assert.Equal(12000m, siguiente.PeriodoAnterior.Ingresos);
        Assert.Null(siguiente.Total.TicketPromedio);
    }

    [Fact]
    public async Task ExportacionDeExistenciasIncluyeVariantesYRespetaMarca()
    {
        var inventario = new InventarioDA(conexion);
        var todas = (await inventario.ListarExistenciasAsync(null)).ToList();
        Assert.Equal(2, todas.Count);
        var fila = Assert.Single(await inventario.ListarExistenciasAsync(2));
        Assert.Equal("RAGESHIT", fila.Marca);
        Assert.Equal("L", fila.Talla);
        Assert.Equal(5, fila.Stock);
        Assert.Contains(fila, todas);
    }

    [Fact]
    public async Task MigracionDeReservasSeRegistraUnaSolaVez()
    {
        Assert.Equal(0, Migraciones.Migrador.Ejecutar(conexion, true));
        Assert.Equal(1, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.RageshitMigraciones WHERE ScriptName LIKE '%tienda_db_24_reservas_pendientes.sql'"));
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
