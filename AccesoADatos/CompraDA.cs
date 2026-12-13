using System.Data;
using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class CompraDA(string conexion) : ICompraDA
{
    public async Task<IEnumerable<VarianteCompra>> ListarVariantesProductoAsync(int productoId)
    {
        const string sql = """
            SELECT v.VarianteId, p.ProductoId, m.Nombre AS Marca, p.Nombre AS Producto,
                   v.Talla, v.Color, v.Stock, p.Precio,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.ProductoId = @productoId AND p.Activo = 1 AND v.Stock > 0
            ORDER BY v.Talla, v.Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteCompra>(sql, new { productoId });
    }

    public async Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds)
    {
        var ids = varianteIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        const string sql = """
            SELECT v.VarianteId, p.ProductoId, m.Nombre AS Marca, p.Nombre AS Producto,
                   v.Talla, v.Color, v.Stock, p.Precio,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE v.VarianteId IN @ids AND p.Activo = 1;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteCompra>(sql, new { ids });
    }

    public async Task<IEnumerable<ZonaEnvio>> ListarZonasEnvioAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ZonaEnvio>("SELECT ZonaId, Nombre, Tarifa FROM dbo.ZonasEnvio WHERE Tarifa IS NOT NULL ORDER BY ZonaId;");
    }

    public async Task<IEnumerable<ZonaEnvio>> ListarTodasLasZonasEnvioAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ZonaEnvio>("SELECT ZonaId, Nombre, Tarifa FROM dbo.ZonasEnvio ORDER BY ZonaId;");
    }

    public async Task<bool> GuardarTarifaEnvioAsync(int zonaId, decimal tarifa)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync(
            "UPDATE dbo.ZonasEnvio SET Tarifa = @tarifa WHERE ZonaId = @zonaId;",
            new { zonaId, tarifa }) > 0;
    }

    public async Task<PedidoCreado> CrearPedidoAsync(string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, IEnumerable<(int VarianteId, int Cantidad)> items)
    {
        var tablaItems = new DataTable();
        tablaItems.Columns.Add("VarianteId", typeof(int));
        tablaItems.Columns.Add("Cantidad", typeof(int));
        foreach (var item in items)
            tablaItems.Rows.Add(item.VarianteId, item.Cantidad);

        var parametros = new DynamicParameters();
        parametros.Add("@NombreCliente", nombre, DbType.String, size: 100);
        parametros.Add("@Telefono", telefono, DbType.AnsiString, size: 20);
        parametros.Add("@Correo", correo, DbType.String, size: 150);
        parametros.Add("@MetodoEntrega", metodoEntrega, DbType.AnsiString, size: 10);
        parametros.Add("@Direccion", direccion, DbType.String, size: 400);
        parametros.Add("@ZonaId", zonaId, DbType.Int32);
        parametros.Add("@Items", tablaItems.AsTableValuedParameter("dbo.ItemsPedido"));

        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<PedidoCreado>(
            "dbo.sp_CrearPedido", parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task RegistrarComprobanteAsync(Guid codigo, string referencia, string archivo)
    {
        var parametros = new DynamicParameters();
        parametros.Add("@Codigo", codigo, DbType.Guid);
        parametros.Add("@Referencia", referencia, DbType.AnsiString, size: 50);
        parametros.Add("@ImagenUrl", archivo, DbType.String, size: 400);
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_RegistrarComprobante", parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<ComprobanteRevision>> ListarComprobantesPendientesAsync()
    {
        const string sql = """
            SELECT c.ComprobanteId, p.PedidoId, p.NombreCliente, c.Referencia, c.ImagenUrl AS Archivo,
                   p.MetodoEntrega, p.CostoEnvio + SUM(d.Cantidad * d.PrecioUnitario) AS Total, c.SubidoEn
            FROM dbo.Comprobantes c
            JOIN dbo.Pedidos p ON p.PedidoId = c.PedidoId
            JOIN dbo.PedidoDetalle d ON d.PedidoId = p.PedidoId
            WHERE p.Estado = 'EnRevision' AND c.AprobadoPor IS NULL
            GROUP BY c.ComprobanteId, p.PedidoId, p.NombreCliente, c.Referencia, c.ImagenUrl,
                     p.MetodoEntrega, p.CostoEnvio, c.SubidoEn
            ORDER BY c.SubidoEn, c.ComprobanteId;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ComprobanteRevision>(sql);
    }

    public async Task<ComprobanteRevision?> ObtenerComprobanteAsync(int comprobanteId)
    {
        const string sql = """
            SELECT c.ComprobanteId, p.PedidoId, p.NombreCliente, c.Referencia, c.ImagenUrl AS Archivo,
                   p.MetodoEntrega, p.CostoEnvio + ISNULL((SELECT SUM(d.Cantidad * d.PrecioUnitario)
                       FROM dbo.PedidoDetalle d WHERE d.PedidoId = p.PedidoId), 0) AS Total, c.SubidoEn
            FROM dbo.Comprobantes c
            JOIN dbo.Pedidos p ON p.PedidoId = c.PedidoId
            WHERE c.ComprobanteId = @comprobanteId;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<ComprobanteRevision>(sql, new { comprobanteId });
    }

    public async Task AprobarComprobanteAsync(int pedidoId, int administradorId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_AprobarPago", new { pedidoId, adminId = administradorId }, commandType: CommandType.StoredProcedure);
    }

    public async Task RechazarComprobanteAsync(int pedidoId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_CancelarPedido", new { pedidoId }, commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<PedidoEnvio>> ListarPedidosEnvioAsync()
    {
        const string sql = """
            SELECT p.PedidoId, p.Codigo, p.NombreCliente, p.Telefono, p.MetodoEntrega,
                   z.Nombre AS Zona, p.Direccion, p.NumeroGuia, p.CreadoEn, p.EnviadoEn
            FROM dbo.Pedidos p
            LEFT JOIN dbo.ZonasEnvio z ON z.ZonaId = p.ZonaId
            WHERE p.Estado = 'Pagado'
            ORDER BY CASE WHEN p.EnviadoEn IS NULL THEN 0 ELSE 1 END, p.CreadoEn;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<PedidoEnvio>(sql);
    }

    public async Task RegistrarEnvioAsync(int pedidoId, string numeroGuia)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_RegistrarEnvio", new { pedidoId, numeroGuia }, commandType: CommandType.StoredProcedure);
    }

    public async Task MarcarEntregadoAsync(int pedidoId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_MarcarEntregado", new { pedidoId }, commandType: CommandType.StoredProcedure);
    }

    public async Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo)
    {
        const string sql = """
            SELECT p.PedidoId, p.Codigo, p.NombreCliente, p.MetodoEntrega,
                   z.Nombre AS Zona, p.Direccion, p.CostoEnvio, p.Estado, p.CreadoEn, p.VenceEn,
                   p.NumeroGuia, p.EnviadoEn, p.EntregadoEn,
                   CONVERT(bit, CASE WHEN EXISTS (SELECT 1 FROM dbo.Comprobantes c WHERE c.PedidoId = p.PedidoId) THEN 1 ELSE 0 END) AS TieneComprobante
            FROM dbo.Pedidos p
            LEFT JOIN dbo.ZonasEnvio z ON z.ZonaId = p.ZonaId
            WHERE p.Codigo = @codigo;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<PedidoPublico>(sql, new { codigo });
    }

    public async Task<IEnumerable<ItemPedidoPublico>> ListarDetallePedidoPublicoAsync(int pedidoId)
    {
        const string sql = """
            SELECT p.Nombre AS Producto, m.Nombre AS Marca, v.Talla, v.Color,
                   d.Cantidad, d.PrecioUnitario
            FROM dbo.PedidoDetalle d
            JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE d.PedidoId = @pedidoId
            ORDER BY p.Nombre, v.Talla, v.Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ItemPedidoPublico>(sql, new { pedidoId });
    }
}
