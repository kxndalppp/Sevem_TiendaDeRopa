using Abstracciones;
using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class InventarioDA(string conexion) : IInventarioDA
{
    public async Task<IEnumerable<ExistenciaInventario>> ListarExistenciasAsync(int? marcaId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ExistenciaInventario>("""
            SELECT p.Nombre AS Producto, m.Nombre AS Marca, v.Talla, v.Color, v.Stock, v.StockMinimo
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Variantes v ON v.ProductoId = p.ProductoId
            WHERE @marcaId IS NULL OR p.MarcaId = @marcaId
            ORDER BY p.Activo DESC, p.Publicado DESC, p.Destacado DESC, p.ProductoId DESC, v.Talla, v.Color;
            """, new { marcaId });
    }

    public async Task<IEnumerable<ProductoInventario>> ListarProductosAsync(int? marcaId, string? estado, string? busqueda)
    {
        const string sql = """
            SELECT p.ProductoId, p.MarcaId, m.Nombre AS Marca, p.CategoriaId, c.Nombre AS Categoria,
                   p.Nombre, p.Descripcion, p.Precio, p.PrecioAnterior, p.Exclusivo, p.TipoProducto, p.EstadoPrenda,
                   p.MarcaOriginal, p.EpocaEstilo, p.MedidasReales, p.DetallesEstado, p.ReferenciaCalce, p.EsPiezaUnica,
                   p.Activo, p.Publicado, p.Destacado,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT COUNT(*) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId) AS CantidadVariantes
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE (@marcaId IS NULL OR p.MarcaId = @marcaId)
              AND (@estado IS NULL
                   OR (@estado = 'publicado' AND p.Activo = 1 AND p.Publicado = 1)
                   OR (@estado = 'borrador' AND p.Activo = 1 AND p.Publicado = 0)
                   OR (@estado = 'desactivado' AND p.Activo = 0))
              AND (@busqueda IS NULL OR p.Nombre LIKE '%' + @busqueda + '%' OR c.Nombre LIKE '%' + @busqueda + '%')
            ORDER BY p.Activo DESC, p.Publicado DESC, p.Destacado DESC, p.ProductoId DESC;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<ProductoInventario>(sql, new { marcaId, estado, busqueda });
    }

    public async Task<ProductoInventario?> ObtenerProductoAsync(int productoId)
    {
        const string sql = """
            SELECT p.ProductoId, p.MarcaId, m.Nombre AS Marca, p.CategoriaId, c.Nombre AS Categoria,
                   p.Nombre, p.Descripcion, p.Precio, p.PrecioAnterior, p.Exclusivo, p.TipoProducto, p.EstadoPrenda,
                   p.MarcaOriginal, p.EpocaEstilo, p.MedidasReales, p.DetallesEstado, p.ReferenciaCalce, p.EsPiezaUnica,
                   p.Activo, p.Publicado, p.Destacado,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT COUNT(*) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId) AS CantidadVariantes
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE p.ProductoId = @productoId;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<ProductoInventario>(sql, new { productoId });
    }

    public async Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<string>("SELECT Url FROM dbo.ProductoImagenes WHERE ProductoId = @productoId ORDER BY Orden, ImagenId;", new { productoId });
    }

    public async Task<IEnumerable<MovimientoInventario>> ListarMovimientosAsync(int pagina, int cantidadPorPagina)
    {
        const string sql = """
            SELECT mi.MovimientoId, mi.Fecha, p.ProductoId, m.Nombre AS Marca,
                   p.Nombre AS Producto, v.Talla, v.Color, mi.Cambio, mi.StockResultante, mi.Motivo
            FROM dbo.MovimientosInventario mi
            JOIN dbo.Variantes v ON v.VarianteId = mi.VarianteId
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            ORDER BY mi.Fecha DESC, mi.MovimientoId DESC
            OFFSET @desplazamiento ROWS FETCH NEXT @cantidadPorPagina ROWS ONLY;
            """;
        using var db = new SqlConnection(conexion);
        var desplazamiento = (pagina - 1) * cantidadPorPagina;
        return await db.QueryAsync<MovimientoInventario>(sql, new { desplazamiento, cantidadPorPagina });
    }

    public async Task<IEnumerable<VarianteInventario>> ListarVariantesAsync(int productoId)
    {
        const string sql = """
            SELECT VarianteId, ProductoId, Talla, Color, Stock, StockMinimo
            FROM dbo.Variantes
            WHERE ProductoId = @productoId
            ORDER BY Talla, Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteInventario>(sql, new { productoId });
    }

    public async Task<VarianteParaVenta?> BuscarVarianteAsync(int varianteId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<VarianteParaVenta>("""
            SELECT v.VarianteId, m.Nombre AS Marca, p.Nombre AS Producto, v.Talla, v.Color, p.Precio, v.Stock
            FROM dbo.Variantes v JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId=p.MarcaId
            WHERE v.VarianteId=@varianteId AND p.Activo=1;
            """, new { varianteId });
    }

    public async Task<IEnumerable<VarianteParaVenta>> ListarVariantesParaVentaAsync()
    {
        const string sql = """
            SELECT v.VarianteId, m.Nombre AS Marca, p.Nombre AS Producto,
                   v.Talla, v.Color, p.Precio, v.Stock
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND v.Stock > 0
            ORDER BY m.Nombre, p.Nombre, v.Talla, v.Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteParaVenta>(sql);
    }

    public async Task<bool> RegistrarVentaPresencialAsync(Guid intentoId, int vendedorId, string metodoPago, IEnumerable<ItemVentaInventario> items)
    {
        var tablaItems = new DataTable();
        tablaItems.Columns.Add("VarianteId", typeof(int));
        tablaItems.Columns.Add("Cantidad", typeof(int));
        foreach (var item in items)
            tablaItems.Rows.Add(item.VarianteId, item.Cantidad);

        var parametros = new DynamicParameters();
        parametros.Add("@IntentoId", intentoId);
        parametros.Add("@VendedorId", vendedorId);
        parametros.Add("@MetodoPago", metodoPago, DbType.AnsiString, size: 10);
        parametros.Add("@Items", tablaItems.AsTableValuedParameter("dbo.ItemsPedido"));

        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<bool>("dbo.sp_ConfirmarVentaPersona", parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<CierreCaja?> ObtenerCierreCajaAsync(DateTime fechaCaja)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CierreCaja>("""
            SELECT FechaCaja, FondoInicial, IngresosExtra, Egresos, VentasEfectivo, VentasSinpe, EfectivoEsperado, SinpeEsperado,
                   EfectivoContado, SinpeContado, CerradoEnUtc
            FROM dbo.CierresCaja
            WHERE FechaCaja = @FechaCaja;
            """, new { FechaCaja = fechaCaja.Date });
    }

    public async Task<TotalesCaja> ObtenerTotalesCajaAsync(DateTime desdeUtc, DateTime hastaUtc)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<TotalesCaja>("""
            SELECT COALESCE(SUM(CASE WHEN vp.MetodoPago = 'Efectivo' THEN 1 ELSE 0 END), 0) AS VentasEfectivo,
                   COALESCE(SUM(CASE WHEN vp.MetodoPago = 'SINPE' THEN 1 ELSE 0 END), 0) AS VentasSinpe,
                   COALESCE(SUM(CASE WHEN vp.MetodoPago = 'Efectivo' THEN detalle.Total ELSE 0 END), 0) AS EfectivoEsperado,
                   COALESCE(SUM(CASE WHEN vp.MetodoPago = 'SINPE' THEN detalle.Total ELSE 0 END), 0) AS SinpeEsperado
            FROM dbo.VentasPersona vp
            CROSS APPLY (
                SELECT COALESCE(SUM(Cantidad * PrecioUnitario), 0) AS Total
                FROM dbo.VentaPersonaDetalle WHERE VentaId = vp.VentaId
            ) detalle
            WHERE vp.Fecha >= @desdeUtc AND vp.Fecha < @hastaUtc;
            """, new { desdeUtc, hastaUtc });
    }

    public async Task<CierreCaja> CerrarCajaAsync(DateTime fechaCaja, DateTime desdeUtc, DateTime hastaUtc, decimal fondoInicial, decimal efectivoContado, decimal sinpeContado)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<CierreCaja>("dbo.sp_CerrarCajaDia", new
        {
            fechaCaja = fechaCaja.Date,
            desdeUtc,
            hastaUtc,
            fondoInicial,
            efectivoContado,
            sinpeContado
        }, commandType: CommandType.StoredProcedure);
    }

    public async Task<bool> RegistrarMovimientoCajaAsync(DateTime fechaCaja, string tipo, string descripcion, decimal monto)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_RegistrarMovimientoCaja", new
        {
            FechaCaja = fechaCaja.Date,
            Tipo = tipo,
            Descripcion = descripcion,
            Monto = monto
        }, commandType: CommandType.StoredProcedure);
        return true;
    }

    public async Task<IEnumerable<MovimientoCaja>> ListarMovimientosCajaAsync(DateTime fechaCaja)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<MovimientoCaja>("""
            SELECT MovimientoCajaId, FechaCaja, Tipo, Descripcion, Monto, CreadoEnUtc
            FROM dbo.MovimientosCaja
            WHERE FechaCaja = @FechaCaja
            ORDER BY CreadoEnUtc, MovimientoCajaId;
            """, new { FechaCaja = fechaCaja.Date });
    }

    public async Task<int> ContarMovimientosAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.MovimientosInventario;");
    }

    public async Task<IEnumerable<OpcionInventario>> ListarMarcasAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<OpcionInventario>("SELECT MarcaId AS Id, Nombre FROM dbo.Marcas ORDER BY Nombre;");
    }

    public async Task<IEnumerable<OpcionInventario>> ListarCategoriasAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<OpcionInventario>("SELECT CategoriaId AS Id, Nombre FROM dbo.Categorias ORDER BY Nombre;");
    }

    public async Task<bool> AgregarCategoriaAsync(string nombre)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(System.Data.IsolationLevel.Serializable);

        var existe = await db.ExecuteScalarAsync<bool>(
            "SELECT CONVERT(bit, CASE WHEN EXISTS (SELECT 1 FROM dbo.Categorias WITH (UPDLOCK, HOLDLOCK) WHERE Nombre = @nombre) THEN 1 ELSE 0 END);",
            new { nombre }, transaction);
        if (existe)
        {
            transaction.Rollback();
            return false;
        }

        await db.ExecuteAsync("INSERT INTO dbo.Categorias (Nombre) VALUES (@nombre);", new { nombre }, transaction);
        transaction.Commit();
        return true;
    }

    public async Task<int> GuardarProductoAsync(ProductoInventario producto)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction();
        if (producto.EsPiezaUnica && producto.ProductoId > 0 &&
            !await StockPermitidoAsync(db, transaction, producto.ProductoId, null, 0, true))
            return 0;

        int productoId;
        if (producto.ProductoId == 0)
        {
            productoId = await db.ExecuteScalarAsync<int>("""
                INSERT INTO dbo.Productos (MarcaId, CategoriaId, Nombre, Descripcion, Precio, PrecioAnterior, Exclusivo, TipoProducto, EstadoPrenda, MarcaOriginal, EpocaEstilo, MedidasReales, DetallesEstado, ReferenciaCalce, EsPiezaUnica, Publicado, Destacado, PublicadoEnUtc)
                OUTPUT INSERTED.ProductoId
                VALUES (@MarcaId, @CategoriaId, @Nombre, @Descripcion, @Precio, @PrecioAnterior, @Exclusivo, @TipoProducto, @EstadoPrenda, @MarcaOriginal, @EpocaEstilo, @MedidasReales, @DetallesEstado, @ReferenciaCalce, @EsPiezaUnica, @Publicado, @Destacado,
                        CASE WHEN @Publicado = 1 THEN SYSUTCDATETIME() ELSE NULL END);
                """, producto, transaction);
        }
        else
        {
            var actualizados = await db.ExecuteAsync("""
                UPDATE dbo.Productos
                SET MarcaId = @MarcaId, CategoriaId = @CategoriaId, Nombre = @Nombre,
                    Descripcion = @Descripcion, Precio = @Precio, PrecioAnterior = @PrecioAnterior,
                    Exclusivo = @Exclusivo, TipoProducto = @TipoProducto, EstadoPrenda = @EstadoPrenda,
                    MarcaOriginal = @MarcaOriginal, EpocaEstilo = @EpocaEstilo, MedidasReales = @MedidasReales,
                    DetallesEstado = @DetallesEstado, ReferenciaCalce = @ReferenciaCalce, EsPiezaUnica = @EsPiezaUnica,
                    Publicado = @Publicado, Destacado = @Destacado,
                    PublicadoEnUtc = CASE WHEN @Publicado = 1 AND (Publicado = 0 OR PublicadoEnUtc IS NULL)
                                          THEN SYSUTCDATETIME() ELSE PublicadoEnUtc END
                WHERE ProductoId = @ProductoId;
                """, producto, transaction);
            if (actualizados == 0)
                return 0;
            productoId = producto.ProductoId;
        }

        await db.ExecuteAsync("DELETE FROM dbo.ProductoImagenes WHERE ProductoId = @productoId;", new { productoId }, transaction);
        var imagenes = (producto.Imagenes ?? "")
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(imagen => !string.IsNullOrWhiteSpace(imagen))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select((url, orden) => new { productoId, Url = url, Orden = orden })
            .ToArray();
        if (imagenes.Length > 0)
        {
            await db.ExecuteAsync("""
                INSERT INTO dbo.ProductoImagenes (ProductoId, Url, Orden)
                VALUES (@productoId, @Url, @Orden);
                """, imagenes, transaction);
        }

        transaction.Commit();
        return productoId;
    }

    // El stock de una reserva se devuelve al cancelar. También cuenta para el límite de pieza única.
    private static Task<bool> StockPermitidoAsync(SqlConnection db, IDbTransaction transaccion,
        int productoId, int? reemplazar, int stock, bool marcarUnica = false) =>
        db.ExecuteScalarAsync<bool>("""
            DECLARE @unica bit;
            SELECT @unica=EsPiezaUnica FROM dbo.Productos WITH(UPDLOCK,HOLDLOCK) WHERE ProductoId=@productoId;
            IF @unica=0 AND @marcarUnica=0 SELECT CAST(1 AS bit);
            ELSE
            BEGIN
                DECLARE @total bigint;
                SELECT @total=COALESCE(SUM(CASE WHEN VarianteId=@reemplazar THEN 0 ELSE CAST(Stock AS bigint) END),0)
                FROM dbo.Variantes WITH(UPDLOCK,HOLDLOCK) WHERE ProductoId=@productoId;
                SELECT @total=@total+COALESCE(SUM(CAST(d.Cantidad AS bigint)),0)
                FROM dbo.Variantes v JOIN dbo.PedidoDetalle d ON d.VarianteId=v.VarianteId
                JOIN dbo.Pedidos p ON p.PedidoId=d.PedidoId
                WHERE v.ProductoId=@productoId AND p.Estado IN ('Pendiente','EnRevision');
                SELECT CAST(CASE WHEN @unica IS NOT NULL AND @total+@stock<=1 THEN 1 ELSE 0 END AS bit);
            END
            """, new { productoId, reemplazar, stock, marcarUnica }, transaccion);

    public async Task<bool> AgregarVarianteAsync(int productoId, string talla, string color, int stock)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction();
        if (!await StockPermitidoAsync(db, transaction, productoId, null, stock)) return false;
        await db.ExecuteAsync("EXEC sys.sp_set_session_context @key = N'Motivo', @value = @motivo;", new { motivo = "Alta de variante" }, transaction);
        int agregadas;
        try
        {
            agregadas = await db.ExecuteAsync("""
                INSERT INTO dbo.Variantes (ProductoId, Talla, Color, Stock)
                SELECT @productoId, @talla, @color, @stock
                WHERE EXISTS (SELECT 1 FROM dbo.Productos WHERE ProductoId = @productoId AND Activo = 1)
                  AND NOT EXISTS (SELECT 1 FROM dbo.Variantes WHERE ProductoId = @productoId AND Talla = @talla AND Color = @color);
                """, new { productoId, talla, color, stock }, transaction);
        }
        finally
        {
            await db.ExecuteAsync("EXEC sys.sp_set_session_context @key = N'Motivo', @value = NULL;", transaction: transaction);
        }

        transaction.Commit();
        return agregadas > 0;
    }

    public async Task<bool> AjustarStockAsync(int productoId, int varianteId, int stock, int stockMinimo)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction();
        if (!await StockPermitidoAsync(db, transaction, productoId, varianteId, stock)) return false;
        await db.ExecuteAsync("EXEC sys.sp_set_session_context @key = N'Motivo', @value = @motivo;", new { motivo = "Ajuste de inventario" }, transaction);
        int actualizadas;
        try
        {
            actualizadas = await db.ExecuteAsync("""
                UPDATE dbo.Variantes
                SET Stock = @stock, StockMinimo = @stockMinimo
                WHERE VarianteId = @varianteId AND ProductoId = @productoId;
                """, new { productoId, varianteId, stock, stockMinimo }, transaction);
        }
        finally
        {
            await db.ExecuteAsync("EXEC sys.sp_set_session_context @key = N'Motivo', @value = NULL;", transaction: transaction);
        }

        transaction.Commit();
        return actualizadas > 0;
    }

    public async Task<bool> DesactivarProductoAsync(int productoId)
    {
        const string sql = "UPDATE dbo.Productos SET Activo = 0 WHERE ProductoId = @productoId AND Activo = 1;";
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync(sql, new { productoId }) > 0;
    }

    public async Task<bool> ReactivarProductoAsync(int productoId)
    {
        const string sql = "UPDATE dbo.Productos SET Activo = 1 WHERE ProductoId = @productoId AND Activo = 0;";
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync(sql, new { productoId }) > 0;
    }

    public async Task<int> DuplicarProductoAsync(int productoId)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction();

        var nuevoId = await db.ExecuteScalarAsync<int?>("""
            INSERT INTO dbo.Productos (MarcaId, CategoriaId, Nombre, Descripcion, Precio, Publicado, Destacado)
            OUTPUT INSERTED.ProductoId
            SELECT MarcaId, CategoriaId, LEFT(Nombre, 112) + N' (copia)', Descripcion, Precio, 0, 0
            FROM dbo.Productos
            WHERE ProductoId = @productoId;
            """, new { productoId }, transaction);
        if (!nuevoId.HasValue)
        {
            transaction.Rollback();
            return 0;
        }

        await db.ExecuteAsync("""
            INSERT INTO dbo.Variantes (ProductoId, Talla, Color, Stock)
            SELECT @nuevoId, Talla, Color, 0
            FROM dbo.Variantes
            WHERE ProductoId = @productoId;
            """, new { nuevoId, productoId }, transaction);
        await db.ExecuteAsync("""
            INSERT INTO dbo.ProductoImagenes (ProductoId, Url, Orden)
            SELECT @nuevoId, Url, Orden
            FROM dbo.ProductoImagenes
            WHERE ProductoId = @productoId;
            """, new { nuevoId, productoId }, transaction);

        transaction.Commit();
        return nuevoId.Value;
    }
}
