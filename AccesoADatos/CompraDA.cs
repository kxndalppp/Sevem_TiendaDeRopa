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
                   p.Descripcion, c.Nombre AS Categoria, v.Talla, v.Color, v.Stock, p.Precio,
                   p.PrecioAnterior, p.Exclusivo, p.TipoProducto, p.EstadoPrenda, p.MarcaOriginal, p.EpocaEstilo,
                   p.MedidasReales, p.DetallesEstado, p.ReferenciaCalce, p.EsPiezaUnica,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE p.ProductoId = @productoId AND p.Activo = 1 AND p.Publicado = 1
            ORDER BY v.Talla, v.Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteCompra>(sql, new { productoId });
    }

    public async Task<IEnumerable<string>> ListarImagenesProductoAsync(int productoId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<string>("SELECT Url FROM dbo.ProductoImagenes WHERE ProductoId = @productoId ORDER BY Orden, ImagenId;", new { productoId });
    }

    public async Task<IEnumerable<VarianteCompra>> ObtenerItemsCarritoAsync(IEnumerable<int> varianteIds)
    {
        var ids = varianteIds.Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        const string sql = """
            SELECT v.VarianteId, p.ProductoId, m.Nombre AS Marca, p.Nombre AS Producto,
                   c.Nombre AS Categoria, v.Talla, v.Color, v.Stock, p.Precio,
                   p.PrecioAnterior, p.Exclusivo, p.TipoProducto, p.EstadoPrenda, p.MarcaOriginal, p.EpocaEstilo,
                   p.MedidasReales, p.DetallesEstado, p.ReferenciaCalce, p.EsPiezaUnica,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            JOIN dbo.Categorias c ON c.CategoriaId = p.CategoriaId
            WHERE v.VarianteId IN @ids AND p.Activo = 1 AND p.Publicado = 1;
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

    public async Task<CuponDescuento?> BuscarCuponActivoAsync(string codigo)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CuponDescuento>(
            "SELECT Tipo, Valor FROM dbo.Cupones WHERE Codigo = @codigo AND Activo = 1",
            new { codigo = new DbString { Value = codigo, IsAnsi = true, Length = 30 } });
    }

    public async Task<IEnumerable<CuponDescuento>> ListarCuponesAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<CuponDescuento>("""
            SELECT CuponId, Codigo, Tipo, Valor, Activo, CreadoEnUtc
            FROM dbo.Cupones ORDER BY CreadoEnUtc DESC, CuponId DESC;
            """);
    }

    public async Task<bool> CrearCuponAsync(CuponDescuento cupon)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(IsolationLevel.Serializable);
        var insertado = await db.ExecuteAsync("""
            INSERT INTO dbo.Cupones (Codigo, Tipo, Valor, Activo)
            SELECT @Codigo, @Tipo, @Valor, 1
            WHERE NOT EXISTS (SELECT 1 FROM dbo.Cupones WITH (UPDLOCK, HOLDLOCK) WHERE Codigo = @Codigo);
            """, cupon, transaction);
        transaction.Commit();
        return insertado > 0;
    }

    public async Task<bool> ActualizarCuponAsync(CuponDescuento cupon)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(IsolationLevel.Serializable);
        var codigoEnUso = await db.ExecuteScalarAsync<bool>("""
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Cupones WITH (UPDLOCK, HOLDLOCK)
                WHERE Codigo = @Codigo AND CuponId <> @CuponId
            ) THEN 1 ELSE 0 END);
            """, cupon, transaction);
        if (codigoEnUso)
        {
            transaction.Rollback();
            return false;
        }

        var actualizados = await db.ExecuteAsync("""
            UPDATE dbo.Cupones SET Codigo = @Codigo, Tipo = @Tipo, Valor = @Valor
            WHERE CuponId = @CuponId;
            """, cupon, transaction);
        transaction.Commit();
        return actualizados > 0;
    }

    public async Task<bool> CambiarEstadoCuponAsync(int cuponId, bool activo)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync(
            "UPDATE dbo.Cupones SET Activo = @activo WHERE CuponId = @cuponId;",
            new { cuponId, activo }) > 0;
    }

    public async Task<Guid?> BuscarConfirmacionAsync(Guid intentoId, int? usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<Guid?>("""
            SELECT Codigo FROM dbo.Pedidos WHERE IntentoId = @intentoId
              AND (UsuarioId = @usuarioId OR (UsuarioId IS NULL AND @usuarioId IS NULL))
            """, new { intentoId, usuarioId });
    }

    public async Task<PedidoCreado> CrearPedidoAsync(Guid intentoId, int? usuarioId, string nombre, string telefono, string? correo, string metodoEntrega, string direccion, int zonaId, string? codigoCupon, IEnumerable<(int VarianteId, int Cantidad)> items)
    {
        var tablaItems = new DataTable();
        tablaItems.Columns.Add("VarianteId", typeof(int));
        tablaItems.Columns.Add("Cantidad", typeof(int));
        foreach (var item in items)
            tablaItems.Rows.Add(item.VarianteId, item.Cantidad);

        var parametros = new DynamicParameters();
        parametros.Add("@IntentoId", intentoId);
        parametros.Add("@UsuarioId", usuarioId, DbType.Int32);
        parametros.Add("@NombreCliente", nombre, DbType.String, size: 100);
        parametros.Add("@Telefono", telefono, DbType.AnsiString, size: 20);
        parametros.Add("@Correo", correo, DbType.String, size: 150);
        parametros.Add("@MetodoEntrega", metodoEntrega, DbType.AnsiString, size: 10);
        parametros.Add("@Direccion", direccion, DbType.String, size: 400);
        parametros.Add("@ZonaId", zonaId, DbType.Int32);
        parametros.Add("@Items", tablaItems.AsTableValuedParameter("dbo.ItemsPedido"));
        parametros.Add("@CodigoCupon", string.IsNullOrWhiteSpace(codigoCupon) ? null : codigoCupon.Trim().ToUpperInvariant(), DbType.AnsiString, size: 30);

        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<PedidoCreado>(
            "dbo.sp_CrearPedido", parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<PedidoPagoPendiente>> ListarPagosPendientesAsync()
    {
        const string liberarVencidos = "dbo.sp_LiberarPedidosVencidos";
        const string sql = """
            SELECT p.PedidoId, p.NombreCliente, p.Telefono, p.MetodoEntrega,
                   COALESCE(z.Nombre, N'Por coordinar por WhatsApp') AS Zona,
                   p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento AS Total,
                   p.Estado, p.CreadoEn, p.VenceEn
            FROM dbo.Pedidos p
            LEFT JOIN dbo.ZonasEnvio z ON z.ZonaId = p.ZonaId
            LEFT JOIN (
                SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                FROM dbo.PedidoDetalle
                GROUP BY PedidoId
            ) detalle ON detalle.PedidoId = p.PedidoId
            WHERE p.Estado IN ('Pendiente', 'EnRevision')
            ORDER BY p.CreadoEn;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync(liberarVencidos, commandType: CommandType.StoredProcedure);
        return await db.QueryAsync<PedidoPagoPendiente>(sql);
    }

    public async Task AprobarPagoAsync(int pedidoId, int administradorId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_AprobarPago", new { pedidoId, adminId = administradorId }, commandType: CommandType.StoredProcedure);
    }

    public async Task RechazarPedidoAsync(int pedidoId)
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

    public async Task<IEnumerable<VentaDiaria>> ListarVentasDiariasAsync(int dias)
    {
        const string sql = """
            DECLARE @Hoy date = CONVERT(date, DATEADD(hour,-6,SYSUTCDATETIME()));
            DECLARE @Inicio datetime2 = DATEADD(hour,6,CONVERT(datetime2,DATEADD(day,1-@Dias,@Hoy)));
            DECLARE @Fin datetime2 = DATEADD(day,@Dias,@Inicio);
            WITH Ventas AS (
                SELECT COALESCE(p.PagadoEn,p.CreadoEn) AS Instante,
                       p.CostoEnvio + SUM(d.Cantidad*d.PrecioUnitario) - p.Descuento AS Importe
                FROM dbo.Pedidos p JOIN dbo.PedidoDetalle d ON d.PedidoId=p.PedidoId
                WHERE p.Estado IN ('Pagado','Entregado')
                  AND COALESCE(p.PagadoEn,p.CreadoEn) >= @Inicio AND COALESCE(p.PagadoEn,p.CreadoEn) < @Fin
                GROUP BY p.PedidoId,p.PagadoEn,p.CreadoEn,p.CostoEnvio,p.Descuento
                UNION ALL
                SELECT v.Fecha,SUM(d.Cantidad*d.PrecioUnitario)
                FROM dbo.VentasPersona v JOIN dbo.VentaPersonaDetalle d ON d.VentaId=v.VentaId
                WHERE v.Fecha >= @Inicio AND v.Fecha < @Fin
                GROUP BY v.VentaId,v.Fecha
            )
            SELECT CONVERT(date,DATEADD(hour,-6,Instante)) AS Fecha, COUNT(*) AS Pedidos, SUM(Importe) AS Total
            FROM Ventas GROUP BY CONVERT(date,DATEADD(hour,-6,Instante))
            ORDER BY Fecha;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VentaDiaria>(sql, new { dias });
    }

    public async Task<IEnumerable<VarianteStockBajo>> ListarVariantesStockBajoAsync(int limite)
    {
        const string sql = """
            SELECT TOP (@limite) v.VarianteId, p.ProductoId, p.Nombre AS Producto,
                   m.Nombre AS Marca, v.Talla, v.Color, v.Stock, v.StockMinimo
            FROM dbo.Variantes v
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND v.Stock <= v.StockMinimo
            ORDER BY v.Stock, p.Nombre, v.Talla, v.Color;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<VarianteStockBajo>(sql, new { limite });
    }

    public async Task<ResumenAdministrativo> ObtenerResumenAdministrativoAsync()
    {
        const string sql = """
            SELECT
                (SELECT COUNT(*) FROM dbo.Pedidos WHERE Estado IN ('Pendiente', 'EnRevision')) AS PagosPorVerificar,
                (SELECT COUNT(*) FROM dbo.Pedidos WHERE Estado = 'Pendiente') AS PedidosPendientes,
                (SELECT COUNT(*) FROM dbo.Pedidos WHERE Estado = 'Pagado') AS PedidosPagados,
                (SELECT COUNT(*) FROM dbo.Pedidos WHERE Estado = 'Pagado' AND EnviadoEn IS NULL) AS PedidosPorEnviar,
                (SELECT COUNT(*) FROM dbo.Variantes v JOIN dbo.Productos p ON p.ProductoId = v.ProductoId
                 WHERE p.Activo = 1 AND v.Stock <= v.StockMinimo) AS VariantesStockBajo,
                COALESCE((SELECT SUM(p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento)
                    FROM dbo.Pedidos p
                    LEFT JOIN (
                        SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                        FROM dbo.PedidoDetalle
                        GROUP BY PedidoId
                    ) detalle ON detalle.PedidoId = p.PedidoId
                    WHERE p.Estado IN ('Pagado','Entregado')), 0) AS VentasAprobadas;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        return await db.QuerySingleAsync<ResumenAdministrativo>(sql);
    }

    public async Task<(IEnumerable<PedidoAdministrativo> Pedidos, int Total)> ListarPedidosAdministrativosAsync(
        string? estado, string? metodoEntrega, DateTime? desde, DateTime? hasta, string? busqueda, int pagina, int cantidadPorPagina)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM dbo.Pedidos p
            WHERE (@estado IS NULL OR p.Estado = @estado)
              AND (@metodoEntrega IS NULL OR p.MetodoEntrega = @metodoEntrega)
              AND (@desde IS NULL OR p.CreadoEn >= @desde)
              AND (@hasta IS NULL OR p.CreadoEn < DATEADD(day, 1, @hasta))
              AND (@busqueda IS NULL OR p.NombreCliente LIKE '%' + @busqueda + '%'
                   OR p.Telefono LIKE '%' + @busqueda + '%'
                   OR p.NumeroGuia LIKE '%' + @busqueda + '%'
                   OR CONVERT(varchar(20), p.PedidoId) LIKE '%' + @busqueda + '%');

            SELECT p.PedidoId, p.Codigo, p.NombreCliente, p.Telefono, p.MetodoEntrega,
                   COALESCE(z.Nombre, N'Por coordinar por WhatsApp') AS Zona,
                   p.Direccion, p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento AS Total,
                   p.Estado, p.CreadoEn, p.VenceEn, p.NumeroGuia, p.EnviadoEn,
                   COALESCE(articulos.Articulos, N'') AS Articulos
            FROM dbo.Pedidos p
            LEFT JOIN dbo.ZonasEnvio z ON z.ZonaId = p.ZonaId
            LEFT JOIN (
                SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                FROM dbo.PedidoDetalle GROUP BY PedidoId
            ) detalle ON detalle.PedidoId = p.PedidoId
            OUTER APPLY (
                SELECT STRING_AGG(CONVERT(nvarchar(max), CONCAT(prod.Nombre, N' · ', v.Talla, N' · ', v.Color, N' × ', d.Cantidad)), N'; ') AS Articulos
                FROM dbo.PedidoDetalle d
                JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
                JOIN dbo.Productos prod ON prod.ProductoId = v.ProductoId
                WHERE d.PedidoId = p.PedidoId
            ) articulos
            WHERE (@estado IS NULL OR p.Estado = @estado)
              AND (@metodoEntrega IS NULL OR p.MetodoEntrega = @metodoEntrega)
              AND (@desde IS NULL OR p.CreadoEn >= @desde)
              AND (@hasta IS NULL OR p.CreadoEn < DATEADD(day, 1, @hasta))
              AND (@busqueda IS NULL OR p.NombreCliente LIKE '%' + @busqueda + '%'
                   OR p.Telefono LIKE '%' + @busqueda + '%'
                   OR p.NumeroGuia LIKE '%' + @busqueda + '%'
                   OR CONVERT(varchar(20), p.PedidoId) LIKE '%' + @busqueda + '%')
            ORDER BY p.CreadoEn DESC, p.PedidoId DESC
            OFFSET @desplazamiento ROWS FETCH NEXT @cantidadPorPagina ROWS ONLY;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        using var resultados = await db.QueryMultipleAsync(sql, new
        {
            estado,
            metodoEntrega,
            desde,
            hasta,
            busqueda,
            desplazamiento = (pagina - 1) * cantidadPorPagina,
            cantidadPorPagina
        });
        var total = await resultados.ReadSingleAsync<int>();
        var pedidos = await resultados.ReadAsync<PedidoAdministrativo>();
        return (pedidos, total);
    }

    public async Task<ReporteVentasResultado> ObtenerReporteVentasAsync(DateTime desde, DateTime hasta, int? marcaId)
    {
        const string sql = """
            WITH WebLineasBase AS (
                SELECT p.PedidoId, DATEADD(hour,-6,COALESCE(p.PagadoEn,p.CreadoEn)) AS Fecha, p.Descuento,
                       prod.ProductoId, prod.Nombre AS Producto, m.MarcaId, m.Nombre AS Marca,
                       d.Cantidad, d.VarianteId,
                       CONVERT(decimal(18,2), d.Cantidad * d.PrecioUnitario) AS ImporteBruto,
                       SUM(d.Cantidad * d.PrecioUnitario) OVER (PARTITION BY p.PedidoId) AS Subtotal,
                       ROW_NUMBER() OVER (PARTITION BY p.PedidoId ORDER BY d.VarianteId) AS NumeroLinea,
                       COUNT(*) OVER (PARTITION BY p.PedidoId) AS CantidadLineas
                FROM dbo.Pedidos p
                JOIN dbo.PedidoDetalle d ON d.PedidoId = p.PedidoId
                JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
                JOIN dbo.Productos prod ON prod.ProductoId = v.ProductoId
                JOIN dbo.Marcas m ON m.MarcaId = prod.MarcaId
                WHERE p.Estado IN ('Pagado', 'Entregado')
                  AND COALESCE(p.PagadoEn,p.CreadoEn) >= @desde AND COALESCE(p.PagadoEn,p.CreadoEn) < @fin
            ), WebLineasProvisionales AS (
                SELECT *, ROUND(ImporteBruto * (Subtotal - Descuento) / NULLIF(Subtotal, 0), 2) AS ImporteProvisional
                FROM WebLineasBase
            ), WebLineas AS (
                SELECT CAST('Web' AS varchar(10)) AS Tipo, PedidoId AS DocumentoId, Fecha,
                       ProductoId, Producto, MarcaId, Marca, Cantidad,
                       CASE WHEN NumeroLinea = CantidadLineas THEN
                           Subtotal - Descuento - COALESCE(SUM(CASE WHEN NumeroLinea < CantidadLineas THEN ImporteProvisional END)
                               OVER (PARTITION BY PedidoId), 0)
                           ELSE ImporteProvisional END AS Importe
                FROM WebLineasProvisionales
            ), Lineas AS (
                SELECT Tipo, DocumentoId, Fecha, ProductoId, Producto, MarcaId, Marca, Cantidad, Importe
                FROM WebLineas
                UNION ALL
                SELECT CAST('Persona' AS varchar(10)), vp.VentaId, DATEADD(hour,-6,vp.Fecha),
                       prod.ProductoId, prod.Nombre, m.MarcaId, m.Nombre,
                       d.Cantidad, CONVERT(decimal(18,2), d.Cantidad * d.PrecioUnitario)
                FROM dbo.VentasPersona vp
                JOIN dbo.VentaPersonaDetalle d ON d.VentaId = vp.VentaId
                JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
                JOIN dbo.Productos prod ON prod.ProductoId = v.ProductoId
                JOIN dbo.Marcas m ON m.MarcaId = prod.MarcaId
                WHERE vp.Fecha >= @desde AND vp.Fecha < @fin
            )
            SELECT * INTO #LineasReporte
            FROM Lineas
            WHERE @marcaId IS NULL OR MarcaId = @marcaId;

            SELECT COALESCE(SUM(Importe), 0) AS TotalPrendas,
                   COUNT(DISTINCT CONCAT(Tipo, N':', DocumentoId)) AS Transacciones,
                   COALESCE(SUM(Cantidad), 0) AS UnidadesVendidas
            FROM #LineasReporte;

            SELECT CONVERT(date, Fecha) AS Fecha,
                   COUNT(DISTINCT CONCAT(Tipo, N':', DocumentoId)) AS Pedidos,
                   SUM(Importe) AS Total
            FROM #LineasReporte
            GROUP BY CONVERT(date, Fecha)
            ORDER BY Fecha;

            SELECT TOP (10) Producto, Marca, SUM(Cantidad) AS Unidades,
                   SUM(Importe) AS Total
            FROM #LineasReporte
            GROUP BY ProductoId, Producto, Marca
            ORDER BY Unidades DESC, Total DESC, Producto;

            SELECT TOP (10) prod.Nombre AS Producto, marca.Nombre AS Marca,
                   COALESCE(SUM(linea.Cantidad), 0) AS Unidades, COALESCE(SUM(linea.Importe), 0) AS Total
            FROM dbo.Productos prod
            JOIN dbo.Marcas marca ON marca.MarcaId = prod.MarcaId
            LEFT JOIN #LineasReporte linea ON linea.ProductoId = prod.ProductoId
            WHERE prod.Activo = 1 AND (@marcaId IS NULL OR marca.MarcaId = @marcaId)
            GROUP BY prod.ProductoId, prod.Nombre, marca.Nombre
            ORDER BY Unidades ASC, Total ASC, Producto;
            """;
        using var db = new SqlConnection(conexion);
        using var resultados = await db.QueryMultipleAsync(sql, new { desde = desde.Date.AddHours(6), fin = hasta.Date.AddDays(1).AddHours(6), marcaId });
        var reporte = await resultados.ReadSingleAsync<ReporteVentasResultado>();
        reporte.VentasDiarias = (await resultados.ReadAsync<VentaDiaria>()).ToList();
        reporte.ProductosMasVendidos = (await resultados.ReadAsync<ProductoMasVendido>()).ToList();
        reporte.ProductosMenosVendidos = (await resultados.ReadAsync<ProductoMasVendido>()).ToList();
        return reporte;
    }

    public async Task<IEnumerable<AlertaOperativa>> ListarAlertasOperativasAsync()
    {
        const string sql = """
            DECLARE @Ahora datetime2 = SYSUTCDATETIME();
            WITH Alertas AS (
                SELECT PedidoId, N'Reserva vence pronto' AS Tipo, NombreCliente, Estado, CreadoEn, VenceEn
                FROM dbo.Pedidos
                WHERE Estado = 'Pendiente' AND VenceEn > @Ahora AND VenceEn <= DATEADD(minute, 10, @Ahora)
                UNION ALL
                SELECT PedidoId, N'Pago sin procesar por más de 24 horas', NombreCliente, Estado, CreadoEn, VenceEn
                FROM dbo.Pedidos
                WHERE Estado IN ('Pendiente', 'EnRevision') AND CreadoEn <= DATEADD(hour, -24, @Ahora)
                UNION ALL
                SELECT PedidoId, N'Pedido pagado sin despachar por más de 24 horas', NombreCliente, Estado, CreadoEn, VenceEn
                FROM dbo.Pedidos
                WHERE Estado = 'Pagado' AND EnviadoEn IS NULL AND COALESCE(PagadoEn,CreadoEn) <= DATEADD(hour, -24, @Ahora)
            )
            SELECT TOP (50) PedidoId, Tipo, NombreCliente, Estado, CreadoEn, VenceEn
            FROM Alertas
            ORDER BY CASE WHEN Tipo = N'Reserva vence pronto' THEN 0 ELSE 1 END, CreadoEn;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<AlertaOperativa>(sql);
    }

    public async Task<PedidoPublico?> ObtenerPedidoPublicoAsync(Guid codigo)
    {
        const string sql = """
            SELECT p.PedidoId, p.Codigo, p.NombreCliente, p.MetodoEntrega,
                   COALESCE(z.Nombre, N'Por coordinar por WhatsApp') AS Zona,
                   p.Direccion, p.CostoEnvio, p.Descuento, p.Estado, p.CreadoEn, p.VenceEn,
                   p.NumeroGuia, p.EnviadoEn, p.EntregadoEn
            FROM dbo.Pedidos p
            LEFT JOIN dbo.ZonasEnvio z ON z.ZonaId = p.ZonaId
            WHERE p.Codigo = @codigo;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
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
