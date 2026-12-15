using System.Data;
using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public class CatalogoDA(string conexion) : ICatalogoDA
{
    public async Task<MapaCatalogo> ObtenerMapaAsync()
    {
        using var db = new SqlConnection(conexion);
        using var lector = await db.QueryMultipleAsync("""
            SELECT p.ProductoId,p.Nombre,p.CategoriaId INTO #publicados FROM dbo.Productos p
            WHERE p.Activo=1 AND p.Publicado=1 AND EXISTS(SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId=p.ProductoId);
            SELECT ProductoId,Nombre FROM #publicados ORDER BY ProductoId;
            SELECT MarcaId FROM dbo.Marcas ORDER BY MarcaId;
            SELECT ColeccionId FROM dbo.Colecciones WHERE Activa=1
              AND (EsLanzamiento=0 OR LanzamientoEnUtc IS NULL OR LanzamientoEnUtc<=SYSUTCDATETIME()) ORDER BY ColeccionId;
            SELECT Clave FROM dbo.PaginasInformativas WHERE Activa=1;
            SELECT Nombre FROM dbo.Categorias WHERE CategoriaId IN (SELECT CategoriaId FROM #publicados) ORDER BY Nombre;
            """);
        return new(await lector.ReadAsync<ProductoMapa>(), await lector.ReadAsync<int>(),
            await lector.ReadAsync<int>(), await lector.ReadAsync<string>(), await lector.ReadAsync<string>());
    }

    public async Task<(IReadOnlyList<ProductoCatalogo> Productos, int Total)> ListarPaginaAsync(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo, string? categoria, bool soloAgotados, string? tipoProducto, string? estadoPrenda, string? marcaOriginal, string? epocaEstilo, int pagina, int tamanoPagina)
    {
        pagina = Math.Clamp(pagina, 1, 1_000_000);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, 48);
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        const string filtros = """
            p.Activo = 1 AND p.Publicado = 1
              AND (@marcaId IS NULL OR p.MarcaId = @marcaId)
              AND (@busqueda IS NULL OR p.Nombre LIKE '%' + @busqueda + '%' OR m.Nombre LIKE '%' + @busqueda + '%' OR c.Nombre LIKE '%' + @busqueda + '%')
              AND (@categoria IS NULL OR c.Nombre = @categoria)
              AND (@tipoProducto IS NULL OR p.TipoProducto = @tipoProducto)
              AND (@estadoPrenda IS NULL OR p.EstadoPrenda = @estadoPrenda)
              AND (@marcaOriginal IS NULL OR p.MarcaOriginal LIKE '%' + @marcaOriginal + '%')
              AND (@epocaEstilo IS NULL OR p.EpocaEstilo LIKE '%' + @epocaEstilo + '%')
              AND (@talla IS NULL OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Talla = @talla))
              AND (@color IS NULL OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Color = @color))
              AND (@soloDisponible = 0 OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Stock > 0))
              AND (@soloExclusivo = 0 OR p.Exclusivo = 1)
              AND (@precioMinimo IS NULL OR p.Precio >= @precioMinimo)
              AND (@precioMaximo IS NULL OR p.Precio <= @precioMaximo)
              AND (@soloAgotados = 0 OR NOT EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Stock > 0))
            """;
        var parametros = new
        {
            marcaId, busqueda, orden, talla, color, soloDisponible, precioMinimo, precioMaximo,
            soloExclusivo, categoria, soloAgotados, tipoProducto, estadoPrenda, marcaOriginal, epocaEstilo,
            offset = (pagina - 1) * tamanoPagina, tamanoPagina
        };
        var total = await db.ExecuteScalarAsync<int>($"""
            SELECT COUNT(*) FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE {filtros};
            """, parametros);
        var productos = (await db.QueryAsync<ProductoCatalogo>($"""
            SELECT p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre, p.Precio,
                   p.PrecioAnterior, p.Destacado, p.Exclusivo, p.TipoProducto, p.EstadoPrenda, p.MarcaOriginal, p.EpocaEstilo, p.EsPiezaUnica,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE {filtros}
            ORDER BY CASE WHEN @orden = 'precio-menor' THEN p.Precio END ASC,
                     CASE WHEN @orden = 'precio-mayor' THEN p.Precio END DESC,
                     CASE WHEN @orden = 'novedades' THEN COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) END DESC,
                     p.Destacado DESC, p.ProductoId DESC
            OFFSET @offset ROWS FETCH NEXT @tamanoPagina ROWS ONLY;
            """, parametros)).ToList();
        return (productos, total);
    }

    public async Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId, string? busqueda, string orden, string? talla, string? color, bool soloDisponible, decimal? precioMinimo, decimal? precioMaximo, bool soloExclusivo)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre, p.Precio,
                   p.PrecioAnterior, p.Destacado, p.Exclusivo,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE p.Activo = 1 AND p.Publicado = 1
              AND (@marcaId IS NULL OR p.MarcaId = @marcaId)
              AND (@busqueda IS NULL OR p.Nombre LIKE '%' + @busqueda + '%' OR m.Nombre LIKE '%' + @busqueda + '%' OR c.Nombre LIKE '%' + @busqueda + '%')
              AND (@talla IS NULL OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Talla = @talla))
              AND (@color IS NULL OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Color = @color))
              AND (@soloDisponible = 0 OR EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Stock > 0))
              AND (@precioMinimo IS NULL OR p.Precio >= @precioMinimo)
              AND (@precioMaximo IS NULL OR p.Precio <= @precioMaximo)
              AND (@soloExclusivo = 0 OR p.Exclusivo = 1)
            ORDER BY
              CASE WHEN @orden = 'precio-menor' THEN p.Precio END ASC,
              CASE WHEN @orden = 'precio-mayor' THEN p.Precio END DESC,
              CASE WHEN @orden = 'novedades' THEN COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) END DESC,
              p.Destacado DESC, p.ProductoId DESC
            """, new { marcaId, busqueda, orden, talla, color, soloDisponible, precioMinimo, precioMaximo, soloExclusivo });
    }

    public async Task<IEnumerable<ProductoCatalogo>> ListarRelacionados(int productoId, int limite)
    {
        limite = Math.Clamp(limite, 1, 12);
        const string sql = """
            WITH Actual AS (
                SELECT MarcaId, CategoriaId, Precio
                FROM dbo.Productos
                WHERE ProductoId = @productoId AND Activo = 1
            )
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId,
                   m.Nombre AS Marca, p.Nombre, p.Precio, p.Destacado,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            CROSS JOIN Actual actual
            WHERE p.Activo = 1 AND p.Publicado = 1
              AND p.ProductoId <> @productoId
              AND EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId=p.ProductoId AND v.Stock>0)
              AND (p.CategoriaId = actual.CategoriaId OR p.MarcaId = actual.MarcaId)
            ORDER BY CASE WHEN p.CategoriaId = actual.CategoriaId THEN 0 ELSE 1 END,
                     CASE WHEN p.MarcaId = actual.MarcaId THEN 0 ELSE 1 END,
                     ABS(p.Precio-actual.Precio), p.Destacado DESC, p.ProductoId DESC;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoCatalogo>(sql, new { productoId, limite });
    }

    public async Task<IEnumerable<ProductoCatalogo>> ListarNovedades(int limite)
    {
        limite = Math.Clamp(limite, 1, 12);
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre,
                   p.Precio, p.PrecioAnterior, p.Destacado, p.Exclusivo,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND p.Publicado = 1
            ORDER BY COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) DESC, p.ProductoId DESC;
            """, new { limite });
    }

    public async Task<IEnumerable<ProductoCatalogo>> ListarUltimasUnidades(int limite)
    {
        limite = Math.Clamp(limite, 1, 12);
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre,
                   p.Precio, p.PrecioAnterior, p.Destacado, p.Exclusivo,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND p.Publicado = 1
              AND EXISTS (SELECT 1 FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId AND v.Stock > 0)
            ORDER BY ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) ASC,
                     p.ProductoId DESC;
            """, new { limite });
    }

    public async Task<IEnumerable<ProductoCatalogo>> ListarRecientes(IEnumerable<int> ids, int limite)
    {
        var idsArray = ids.Distinct().Take(20).ToArray();
        limite = Math.Clamp(limite, 1, 12);
        if (idsArray.Length == 0) return [];
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre,
                   p.Precio, p.PrecioAnterior, p.Destacado, p.Exclusivo,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN (SELECT value AS ProductoId, ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS Posicion
                  FROM STRING_SPLIT(@ids, ',')) vistos ON vistos.ProductoId = p.ProductoId
            WHERE p.Activo = 1 AND p.Publicado = 1
            ORDER BY vistos.Posicion;
            """, new { limite, ids = string.Join(',', idsArray) });
    }

    public async Task<IEnumerable<ProductoCatalogo>> BuscarSugerencias(string busqueda, int limite)
    {
        limite = Math.Clamp(limite, 1, 10);
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre,
                   p.Precio, p.PrecioAnterior, p.Destacado, p.Exclusivo,
                   COALESCE(p.PublicadoEnUtc, p.CreadoEnUtc) AS PublicadoEnUtc,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT TOP 1 i.Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE p.Activo = 1 AND p.Publicado = 1
              AND (p.Nombre LIKE '%' + @busqueda + '%' OR m.Nombre LIKE '%' + @busqueda + '%' OR c.Nombre LIKE '%' + @busqueda + '%')
            ORDER BY CASE WHEN p.Nombre LIKE @busqueda + '%' THEN 0 ELSE 1 END,
                     p.Destacado DESC, p.ProductoId DESC;
            """, new { busqueda = busqueda.Trim(), limite });
    }

    public async Task<IEnumerable<ProductoCatalogo>> ListarMasVendidos(int limite)
    {
        limite = Math.Clamp(limite, 1, 12);
        const string sql = """
            WITH Ventas AS (
                SELECT d.VarianteId, d.Cantidad
                FROM dbo.PedidoDetalle d
                JOIN dbo.Pedidos pe ON pe.PedidoId = d.PedidoId
                WHERE pe.Estado IN ('Pagado', 'Entregado')
                UNION ALL
                SELECT d.VarianteId, d.Cantidad
                FROM dbo.VentaPersonaDetalle d
            ), UnidadesPorProducto AS (
                SELECT v.ProductoId, SUM(Ventas.Cantidad) AS Unidades
                FROM Ventas
                JOIN dbo.Variantes v ON v.VarianteId = Ventas.VarianteId
                GROUP BY v.ProductoId
            )
            SELECT TOP (@limite) p.ProductoId, p.MarcaId, p.CategoriaId,
                   m.Nombre AS Marca, p.Nombre, p.Precio, p.Destacado,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT i.Url AS [Url] FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId
                    ORDER BY i.Orden, i.ImagenId FOR JSON PATH) AS GaleriaJson
            FROM UnidadesPorProducto unidades
            JOIN dbo.Productos p ON p.ProductoId = unidades.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND p.Publicado = 1
            ORDER BY unidades.Unidades DESC, p.Destacado DESC, p.ProductoId DESC;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        return await db.QueryAsync<ProductoCatalogo>(sql, new { limite });
    }
}
