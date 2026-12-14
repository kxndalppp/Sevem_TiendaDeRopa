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
