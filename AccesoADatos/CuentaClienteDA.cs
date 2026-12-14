using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class CuentaClienteDA(string conexion) : ICuentaClienteDA
{
    public async Task<CuentaCliente?> BuscarPorCorreoAsync(string correo)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CuentaCliente>("""
            SELECT UsuarioId, Nombre, Correo, COALESCE(Telefono, N'') AS Telefono, PasswordHash,
                   DireccionProvincia, DireccionCanton, DireccionDistrito, DireccionOtrasSenas, DireccionZonaId, Suspendida
            FROM dbo.Usuarios
            WHERE Correo = @correo AND Rol = 'Cliente' AND Suspendida = 0;
            """, new { correo });
    }

    public async Task<CuentaCliente?> ObtenerAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CuentaCliente>("""
            SELECT UsuarioId, Nombre, Correo, COALESCE(Telefono, N'') AS Telefono, PasswordHash,
                   DireccionProvincia, DireccionCanton, DireccionDistrito, DireccionOtrasSenas, DireccionZonaId, Suspendida
            FROM dbo.Usuarios
            WHERE UsuarioId = @usuarioId AND Rol = 'Cliente';
            """, new { usuarioId });
    }

    public async Task<ResultadoRegistroCliente> RegistrarAsync(string nombre, string correo, string telefono, string passwordHash)
    {
        const string sql = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            IF EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK) WHERE Correo = @correo)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 1;
            END
            ELSE
            BEGIN
                INSERT INTO dbo.Usuarios (Nombre, Correo, Telefono, PasswordHash, Rol)
                VALUES (@nombre, @correo, @telefono, @passwordHash, 'Cliente');
                COMMIT TRANSACTION;
                SELECT 0;
            END;
            """;

        try
        {
            using var db = new SqlConnection(conexion);
            var resultado = await db.QuerySingleAsync<int>(sql, new { nombre, correo, telefono, passwordHash });
            return (ResultadoRegistroCliente)resultado;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return ResultadoRegistroCliente.CorreoEnUso;
        }
    }

    public async Task<ResultadoActualizarCuentaCliente> ActualizarDatosAsync(
        int usuarioId, string nombre, string correo, string telefono)
    {
        const string sql = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId = @usuarioId AND Rol = 'Cliente')
            BEGIN
                COMMIT TRANSACTION;
                SELECT 2;
            END
            ELSE IF EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK) WHERE Correo = @correo AND UsuarioId <> @usuarioId)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 1;
            END
            ELSE
            BEGIN
                UPDATE dbo.Usuarios
                SET Nombre = @nombre, Correo = @correo, Telefono = @telefono
                WHERE UsuarioId = @usuarioId AND Rol = 'Cliente';
                COMMIT TRANSACTION;
                SELECT 0;
            END;
            """;

        try
        {
            using var db = new SqlConnection(conexion);
            var resultado = await db.QuerySingleAsync<int>(sql, new { usuarioId, nombre, correo, telefono });
            return (ResultadoActualizarCuentaCliente)resultado;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return ResultadoActualizarCuentaCliente.CorreoEnUso;
        }
    }

    public async Task<IReadOnlyList<DireccionCliente>> ListarDireccionesAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        var direcciones = await db.QueryAsync<DireccionCliente>("""
            SELECT d.DireccionId, d.UsuarioId, d.Etiqueta, d.Provincia, d.Canton, d.Distrito,
                   d.OtrasSenas, d.ZonaId, z.Nombre AS Zona, d.EsPredeterminada
            FROM dbo.DireccionesCliente d
            JOIN dbo.ZonasEnvio z ON z.ZonaId = d.ZonaId
            WHERE d.UsuarioId = @usuarioId
            ORDER BY d.EsPredeterminada DESC, d.DireccionId;
            """, new { usuarioId });
        return direcciones.ToList();
    }

    public async Task<DireccionCliente?> ObtenerDireccionAsync(int usuarioId, int direccionId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<DireccionCliente>("""
            SELECT d.DireccionId, d.UsuarioId, d.Etiqueta, d.Provincia, d.Canton, d.Distrito,
                   d.OtrasSenas, d.ZonaId, z.Nombre AS Zona, d.EsPredeterminada
            FROM dbo.DireccionesCliente d
            JOIN dbo.ZonasEnvio z ON z.ZonaId = d.ZonaId
            WHERE d.UsuarioId = @usuarioId AND d.DireccionId = @direccionId;
            """, new { usuarioId, direccionId });
    }

    public async Task<ResultadoGuardarDireccion> GuardarDireccionAsync(DireccionCliente direccion, bool establecerComoPredeterminada)
    {
        const string sql = """
            SET XACT_ABORT ON;
            SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
            BEGIN TRANSACTION;
            IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId = @UsuarioId AND Rol = 'Cliente')
            BEGIN
                COMMIT TRANSACTION;
                SELECT 2;
                RETURN;
            END;

            DECLARE @Cantidad INT, @IdPredeterminada INT;
            SELECT @Cantidad = COUNT(*),
                   @IdPredeterminada = MAX(CASE WHEN EsPredeterminada = 1 THEN DireccionId END)
            FROM dbo.DireccionesCliente WITH (UPDLOCK, HOLDLOCK)
            WHERE UsuarioId = @UsuarioId;

            IF @DireccionId = 0 AND @Cantidad >= 5
            BEGIN
                COMMIT TRANSACTION;
                SELECT 1;
                RETURN;
            END;
            IF @DireccionId > 0 AND NOT EXISTS (
                SELECT 1 FROM dbo.DireccionesCliente WITH (UPDLOCK, HOLDLOCK)
                WHERE UsuarioId = @UsuarioId AND DireccionId = @DireccionId)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 2;
                RETURN;
            END;

            DECLARE @EsPredeterminada BIT = CASE
                WHEN @EstablecerComoPredeterminada = 1 OR @Cantidad = 0 THEN 1
                WHEN @DireccionId > 0 AND @DireccionId = @IdPredeterminada THEN 1
                ELSE 0 END;
            IF @EsPredeterminada = 1
                UPDATE dbo.DireccionesCliente SET EsPredeterminada = 0 WHERE UsuarioId = @UsuarioId;

            IF @DireccionId = 0
                INSERT INTO dbo.DireccionesCliente (UsuarioId, Etiqueta, Provincia, Canton, Distrito, OtrasSenas, ZonaId, EsPredeterminada)
                VALUES (@UsuarioId, @Etiqueta, @Provincia, @Canton, @Distrito, @OtrasSenas, @ZonaId, @EsPredeterminada);
            ELSE
                UPDATE dbo.DireccionesCliente
                SET Etiqueta = @Etiqueta, Provincia = @Provincia, Canton = @Canton,
                    Distrito = @Distrito, OtrasSenas = @OtrasSenas, ZonaId = @ZonaId,
                    EsPredeterminada = @EsPredeterminada
                WHERE UsuarioId = @UsuarioId AND DireccionId = @DireccionId;

            UPDATE u SET DireccionProvincia = d.Provincia, DireccionCanton = d.Canton,
                         DireccionDistrito = d.Distrito, DireccionOtrasSenas = d.OtrasSenas,
                         DireccionZonaId = d.ZonaId
            FROM dbo.Usuarios u
            LEFT JOIN dbo.DireccionesCliente d ON d.UsuarioId = u.UsuarioId AND d.EsPredeterminada = 1
            WHERE u.UsuarioId = @UsuarioId;

            COMMIT TRANSACTION;
            SELECT 0;
            """;
        using var db = new SqlConnection(conexion);
        var resultado = await db.QuerySingleAsync<int>(sql, new
        {
            direccion.UsuarioId,
            direccion.DireccionId,
            direccion.Etiqueta,
            direccion.Provincia,
            direccion.Canton,
            direccion.Distrito,
            direccion.OtrasSenas,
            direccion.ZonaId,
            establecerComoPredeterminada
        });
        return (ResultadoGuardarDireccion)resultado;
    }

    public async Task<bool> EstablecerDireccionPredeterminadaAsync(int usuarioId, int direccionId)
    {
        const string sql = """
            SET XACT_ABORT ON;
            SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
            BEGIN TRANSACTION;
            IF NOT EXISTS (SELECT 1 FROM dbo.DireccionesCliente WITH (UPDLOCK, HOLDLOCK)
                           WHERE UsuarioId = @usuarioId AND DireccionId = @direccionId)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0;
                RETURN;
            END;
            UPDATE dbo.DireccionesCliente SET EsPredeterminada = 0 WHERE UsuarioId = @usuarioId;
            UPDATE dbo.DireccionesCliente SET EsPredeterminada = 1 WHERE UsuarioId = @usuarioId AND DireccionId = @direccionId;
            UPDATE u SET DireccionProvincia = d.Provincia, DireccionCanton = d.Canton,
                         DireccionDistrito = d.Distrito, DireccionOtrasSenas = d.OtrasSenas,
                         DireccionZonaId = d.ZonaId
            FROM dbo.Usuarios u JOIN dbo.DireccionesCliente d ON d.UsuarioId = u.UsuarioId
            WHERE u.UsuarioId = @usuarioId AND d.DireccionId = @direccionId;
            COMMIT TRANSACTION;
            SELECT 1;
            """;
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<bool>(sql, new { usuarioId, direccionId });
    }

    public async Task<ResultadoEliminarDireccion> EliminarDireccionAsync(int usuarioId, int direccionId)
    {
        const string sql = """
            SET XACT_ABORT ON;
            SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
            BEGIN TRANSACTION;
            DECLARE @EraPredeterminada BIT = 0, @Cantidad INT;
            SELECT @EraPredeterminada = EsPredeterminada
            FROM dbo.DireccionesCliente WITH (UPDLOCK, HOLDLOCK)
            WHERE UsuarioId = @usuarioId AND DireccionId = @direccionId;
            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 1;
                RETURN;
            END;
            SELECT @Cantidad = COUNT(*) FROM dbo.DireccionesCliente WITH (UPDLOCK, HOLDLOCK) WHERE UsuarioId = @usuarioId;
            IF @Cantidad = 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT 2;
                RETURN;
            END;
            DELETE FROM dbo.DireccionesCliente WHERE UsuarioId = @usuarioId AND DireccionId = @direccionId;
            IF @EraPredeterminada = 1
            BEGIN
                DECLARE @Siguiente INT = (SELECT TOP (1) DireccionId FROM dbo.DireccionesCliente
                                          WHERE UsuarioId = @usuarioId ORDER BY DireccionId);
                IF @Siguiente IS NOT NULL
                    UPDATE dbo.DireccionesCliente SET EsPredeterminada = 1
                    WHERE UsuarioId = @usuarioId AND DireccionId = @Siguiente;
            END;
            UPDATE u SET DireccionProvincia = d.Provincia, DireccionCanton = d.Canton,
                         DireccionDistrito = d.Distrito, DireccionOtrasSenas = d.OtrasSenas,
                         DireccionZonaId = d.ZonaId
            FROM dbo.Usuarios u
            LEFT JOIN dbo.DireccionesCliente d ON d.UsuarioId = u.UsuarioId AND d.EsPredeterminada = 1
            WHERE u.UsuarioId = @usuarioId;
            COMMIT TRANSACTION;
            SELECT 0;
            """;
        using var db = new SqlConnection(conexion);
        var resultado = await db.QuerySingleAsync<int>(sql, new { usuarioId, direccionId });
        return (ResultadoEliminarDireccion)resultado;
    }

    public async Task<IReadOnlyDictionary<int, int>> ObtenerCarritoPersistenteAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        var filas = await db.QueryAsync<ItemCarritoCliente>("""
            SELECT c.VarianteId, c.Cantidad
            FROM dbo.CarritoCliente c
            JOIN dbo.Usuarios u ON u.UsuarioId = c.UsuarioId AND u.Rol = 'Cliente'
            JOIN dbo.Variantes v ON v.VarianteId = c.VarianteId
            JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1 AND p.Publicado = 1
            WHERE c.UsuarioId = @usuarioId;
            """, new { usuarioId });
        return filas.ToDictionary(fila => fila.VarianteId, fila => fila.Cantidad);
    }

    public async Task GuardarCarritoPersistenteAsync(int usuarioId, IReadOnlyDictionary<int, int> carrito)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = (SqlTransaction)await db.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var esCliente = await db.ExecuteScalarAsync<bool>("""
            SELECT CAST(CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK) WHERE UsuarioId = @usuarioId AND Rol = 'Cliente'
            ) THEN 1 ELSE 0 END AS bit);
            """, new { usuarioId }, transaction);
        if (!esCliente)
            throw new InvalidOperationException("No se puede guardar el carrito para una cuenta de cliente inexistente.");
        await db.ExecuteAsync("DELETE FROM dbo.CarritoCliente WHERE UsuarioId = @usuarioId;", new { usuarioId }, transaction);
        var filas = carrito
            .Where(item => item.Key > 0 && item.Value is >= 1 and <= 20)
            .Select(item => new { usuarioId, varianteId = item.Key, cantidad = item.Value })
            .ToArray();
        if (filas.Length > 0)
        {
            await db.ExecuteAsync("""
                INSERT INTO dbo.CarritoCliente (UsuarioId, VarianteId, Cantidad)
                SELECT @usuarioId, v.VarianteId, @cantidad
                FROM dbo.Variantes v
                JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1 AND p.Publicado = 1
                WHERE v.VarianteId = @varianteId;
                """, filas, transaction);
        }
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<int>> ListarIdsFavoritosAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        var ids = await db.QueryAsync<int>("""
            SELECT f.ProductoId
            FROM dbo.FavoritosCliente f
            JOIN dbo.Productos p ON p.ProductoId = f.ProductoId AND p.Activo = 1 AND p.Publicado = 1
            WHERE f.UsuarioId = @usuarioId;
            """, new { usuarioId });
        return ids.ToList();
    }

    public async Task<IReadOnlyList<ProductoCatalogo>> ListarFavoritosAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        var productos = await db.QueryAsync<ProductoCatalogo>("""
            SELECT p.ProductoId, p.MarcaId, p.CategoriaId, m.Nombre AS Marca, p.Nombre, p.Precio, p.Destacado,
                   ISNULL((SELECT SUM(v.Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT TOP 1 i.Url FROM dbo.ProductoImagenes i
                    WHERE i.ProductoId = p.ProductoId ORDER BY i.Orden, i.ImagenId) AS Imagen
            FROM dbo.FavoritosCliente f
            JOIN dbo.Productos p ON p.ProductoId = f.ProductoId AND p.Activo = 1 AND p.Publicado = 1
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE f.UsuarioId = @usuarioId
            ORDER BY f.CreadoEnUtc DESC, f.ProductoId DESC;
            """, new { usuarioId });
        return productos.ToList();
    }

    public async Task<bool?> CambiarFavoritoAsync(int usuarioId, int productoId)
    {
        const string sql = """
            SET XACT_ABORT ON;
            SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
            BEGIN TRANSACTION;
            IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId = @usuarioId AND Rol = 'Cliente')
               OR NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE ProductoId = @productoId AND Activo = 1 AND Publicado = 1)
            BEGIN
                COMMIT TRANSACTION;
                SELECT CAST(NULL AS bit);
                RETURN;
            END;

            IF EXISTS (SELECT 1 FROM dbo.FavoritosCliente WITH (UPDLOCK, HOLDLOCK)
                       WHERE UsuarioId = @usuarioId AND ProductoId = @productoId)
            BEGIN
                DELETE FROM dbo.FavoritosCliente WHERE UsuarioId = @usuarioId AND ProductoId = @productoId;
                COMMIT TRANSACTION;
                SELECT CAST(0 AS bit);
                RETURN;
            END;

            INSERT INTO dbo.FavoritosCliente (UsuarioId, ProductoId) VALUES (@usuarioId, @productoId);
            COMMIT TRANSACTION;
            SELECT CAST(1 AS bit);
            """;
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<bool?>(sql, new { usuarioId, productoId });
    }

    public async Task<bool> CrearTokenRestablecimientoAsync(string correo, string tokenHash, DateTime venceEnUtc)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.Usuarios
            SET TokenRestablecimientoHash = @tokenHash,
                TokenRestablecimientoVenceEn = @venceEnUtc
            WHERE Correo = @correo AND Rol = 'Cliente';
            """, new { correo, tokenHash, venceEnUtc }) == 1;
    }

    public async Task<bool> RestablecerPasswordAsync(string tokenHash, string passwordHash)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.Usuarios
            SET PasswordHash = @passwordHash,
                TokenRestablecimientoHash = NULL,
                TokenRestablecimientoVenceEn = NULL
            WHERE TokenRestablecimientoHash = @tokenHash
              AND TokenRestablecimientoVenceEn > SYSUTCDATETIME()
              AND Rol = 'Cliente';
            """, new { tokenHash, passwordHash }) == 1;
    }

    public async Task<CalificacionProducto> ObtenerCalificacionProductoAsync(int productoId, int? usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<CalificacionProducto>("""
            SELECT COALESCE(AVG(CAST(Calificacion AS DECIMAL(4,2))), 0) AS Promedio,
                   COUNT(*) AS Cantidad,
                   (SELECT TOP 1 Calificacion FROM dbo.CalificacionesProducto
                    WHERE ProductoId = @productoId AND UsuarioId = @usuarioId) AS CalificacionCliente,
                   (SELECT TOP 1 Resena FROM dbo.CalificacionesProducto
                    WHERE ProductoId = @productoId AND UsuarioId = @usuarioId) AS ResenaCliente,
                   (SELECT TOP 1 ImagenBlobName FROM dbo.CalificacionesProducto
                    WHERE ProductoId = @productoId AND UsuarioId = @usuarioId) AS ImagenBlobNameCliente,
                   CAST(CASE WHEN @usuarioId IS NOT NULL AND EXISTS (
                       SELECT 1
                       FROM dbo.Pedidos p
                       JOIN dbo.PedidoDetalle d ON d.PedidoId = p.PedidoId
                       JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
                       WHERE p.UsuarioId = @usuarioId
                         AND p.Estado IN ('Pagado', 'Entregado')
                         AND v.ProductoId = @productoId
                   ) THEN 1 ELSE 0 END AS bit) AS PuedeCalificar
            FROM dbo.CalificacionesProducto
            WHERE ProductoId = @productoId AND EstadoModeracion = 'Aprobada';
            """, new { productoId, usuarioId });
    }

    public async Task<IReadOnlyList<ResenaProducto>> ListarResenasProductoAsync(int productoId)
    {
        using var db = new SqlConnection(conexion);
        var resenas = await db.QueryAsync<ResenaProducto>("""
            SELECT TOP (50) N'Cliente verificado' AS NombreCliente, c.Calificacion, c.Resena,
                   c.ImagenBlobName, c.ActualizadoEnUtc
            FROM dbo.CalificacionesProducto c
            JOIN dbo.Usuarios u ON u.UsuarioId = c.UsuarioId AND u.Rol = 'Cliente'
            WHERE c.ProductoId = @productoId AND c.EstadoModeracion = 'Aprobada'
            ORDER BY c.ActualizadoEnUtc DESC, c.UsuarioId;
            """, new { productoId });
        return resenas.ToList();
    }

    public async Task<IReadOnlyList<ResenaAdministrativa>> ListarResenasAdministrativasAsync()
    {
        using var db = new SqlConnection(conexion);
        var resenas = await db.QueryAsync<ResenaAdministrativa>("""
            SELECT c.UsuarioId, c.ProductoId, p.Nombre AS Producto, u.Nombre AS NombreCliente,
                   c.Calificacion, c.Resena, c.ImagenBlobName, c.ActualizadoEnUtc, c.EstadoModeracion
            FROM dbo.CalificacionesProducto c
            JOIN dbo.Productos p ON p.ProductoId = c.ProductoId
            JOIN dbo.Usuarios u ON u.UsuarioId = c.UsuarioId
            ORDER BY c.ActualizadoEnUtc DESC, c.ProductoId, c.UsuarioId;
            """);
        return resenas.ToList();
    }

    public async Task<bool> CambiarModeracionResenaAsync(int usuarioId, int productoId, string estado)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.CalificacionesProducto SET EstadoModeracion = @estado
            WHERE UsuarioId = @usuarioId AND ProductoId = @productoId;
            """, new { usuarioId, productoId, estado }) == 1;
    }

    public async Task<(bool Eliminada, string? ImagenBlobName)> EliminarResenaAdministrativaAsync(int usuarioId, int productoId)
    {
        using var db = new SqlConnection(conexion);
        var imagenes = (await db.QueryAsync<string?>("""
            DELETE FROM dbo.CalificacionesProducto
            OUTPUT DELETED.ImagenBlobName
            WHERE UsuarioId = @usuarioId AND ProductoId = @productoId;
            """, new { usuarioId, productoId })).ToList();
        return (imagenes.Count > 0, imagenes.SingleOrDefault());
    }

    public async Task<GuardarCalificacionResultado> GuardarCalificacionAsync(
        int usuarioId, int productoId, int calificacion, string? resena, string? imagenBlobName, bool quitarImagen)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<GuardarCalificacionResultado>(
            "dbo.sp_GuardarCalificacionProducto",
            new { usuarioId, productoId, calificacion, resena, imagenBlobName, quitarImagen },
            commandType: System.Data.CommandType.StoredProcedure);
    }

    public async Task<ResultadoCancelarPedidoCliente> CancelarPedidoClienteAsync(int usuarioId, int pedidoId)
    {
        using var db = new SqlConnection(conexion);
        var resultado = await db.QuerySingleAsync<int>(
            "dbo.sp_CancelarPedidoCliente",
            new { usuarioId, pedidoId },
            commandType: System.Data.CommandType.StoredProcedure);
        return (ResultadoCancelarPedidoCliente)resultado;
    }

    public async Task<IReadOnlyList<ItemCarritoCliente>> ListarItemsPedidoAsync(int usuarioId, int pedidoId)
    {
        using var db = new SqlConnection(conexion);
        var items = await db.QueryAsync<ItemCarritoCliente>("""
            SELECT d.VarianteId, d.Cantidad
            FROM dbo.Pedidos p
            JOIN dbo.PedidoDetalle d ON d.PedidoId = p.PedidoId
            WHERE p.PedidoId = @pedidoId AND p.UsuarioId = @usuarioId
            ORDER BY d.VarianteId;
            """, new { usuarioId, pedidoId });
        return items.ToList();
    }

    public async Task<IEnumerable<PedidoCuentaCliente>> ListarPedidosAsync(int usuarioId)
    {
        const string sql = """
            SELECT p.PedidoId, p.Codigo, p.CreadoEn, p.Estado, p.MetodoEntrega,
                   p.NumeroGuia, p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento AS Total
            FROM dbo.Pedidos p
            LEFT JOIN (
                SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                FROM dbo.PedidoDetalle
                GROUP BY PedidoId
            ) detalle ON detalle.PedidoId = p.PedidoId
            WHERE p.UsuarioId = @usuarioId
            ORDER BY p.CreadoEn DESC, p.PedidoId DESC;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: System.Data.CommandType.StoredProcedure);
        return await db.QueryAsync<PedidoCuentaCliente>(sql, new { usuarioId });
    }

    public async Task<IReadOnlyList<NotificacionCliente>> ListarNotificacionesAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        var notificaciones = await db.QueryAsync<NotificacionCliente>("""
            SELECT NotificacionId, PedidoId, Tipo, Titulo, Mensaje, Leida, CreadaEnUtc
            FROM dbo.NotificacionesCliente
            WHERE UsuarioId = @usuarioId
            ORDER BY CreadaEnUtc DESC, NotificacionId DESC;
            """, new { usuarioId });
        return notificaciones.ToList();
    }

    public async Task<int> ContarNotificacionesNoLeidasAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteScalarAsync<int>("""
            SELECT COUNT(*)
            FROM dbo.NotificacionesCliente
            WHERE UsuarioId = @usuarioId AND Leida = 0;
            """, new { usuarioId });
    }

    public async Task MarcarNotificacionesLeidasAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("""
            UPDATE dbo.NotificacionesCliente
            SET Leida = 1
            WHERE UsuarioId = @usuarioId AND Leida = 0;
            """, new { usuarioId });
    }

    public async Task<ResultadoEliminarCuenta> EliminarCuentaAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var multiple = await db.QueryMultipleAsync(
            "dbo.sp_EliminarCuentaCliente",
            new { usuarioId },
            commandType: System.Data.CommandType.StoredProcedure);

        var existe = await multiple.ReadSingleAsync<bool>();
        if (!existe)
            return new ResultadoEliminarCuenta();

        var imagenes = (await multiple.ReadAsync<string>()).ToList();
        return new ResultadoEliminarCuenta
        {
            Eliminada = true,
            ImagenesResena = imagenes
        };
    }

    public async Task<bool> SolicitarAvisoReposicionAsync(int usuarioId, int varianteId)
    {
        using var db = new SqlConnection(conexion);
        var resultado = await db.QuerySingleAsync<int>(
            "dbo.sp_SolicitarAvisoReposicion",
            new { usuarioId, varianteId },
            commandType: System.Data.CommandType.StoredProcedure);
        return resultado == 0;
    }

    public async Task RegistrarRecordatorioCarritoAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("""
            IF EXISTS (SELECT 1 FROM dbo.CarritoCliente WHERE UsuarioId = @usuarioId)
               AND NOT EXISTS (
                   SELECT 1 FROM dbo.NotificacionesCliente
                   WHERE UsuarioId = @usuarioId AND Tipo = 'CarritoAbandonado'
                     AND CreadaEnUtc >= DATEADD(hour, -24, SYSUTCDATETIME())
               )
            INSERT INTO dbo.NotificacionesCliente
                (UsuarioId, Tipo, Titulo, Mensaje)
            VALUES (@usuarioId, 'CarritoAbandonado', N'Todavía tenés prendas en el carrito',
                    N'Tus prendas guardadas siguen esperando. Revisá tu carrito y completá la compra.');
            """, new { usuarioId });
    }

    public async Task<(IEnumerable<ClienteAdministrativo> Clientes, int Total)> ListarClientesAdministrativosAsync(string? busqueda, int pagina, int cantidadPorPagina, string? segmento)
    {
        pagina = Math.Max(1, pagina);
        cantidadPorPagina = Math.Clamp(cantidadPorPagina, 1, 100);
        var desplazamiento = (pagina - 1) * cantidadPorPagina;
        const string sqlConteo = """
            WITH Conteos AS (
                SELECT p.UsuarioId,
                       SUM(CASE WHEN p.Estado IN ('Pagado', 'Entregado') AND p.CreadoEn >= DATEADD(month, -12, SYSUTCDATETIME()) THEN 1 ELSE 0 END) AS PedidosAprobados12Meses,
                       MAX(CASE WHEN p.Estado IN ('Pagado', 'Entregado') THEN p.CreadoEn END) AS UltimoPedidoEn
                FROM dbo.Pedidos p
                GROUP BY p.UsuarioId
            )
            SELECT COUNT(*)
            FROM dbo.Usuarios u
            LEFT JOIN Conteos c ON c.UsuarioId = u.UsuarioId
            WHERE u.Rol = 'Cliente'
              AND (@busqueda IS NULL OR u.Nombre LIKE '%' + @busqueda + '%'
                                   OR u.Correo LIKE '%' + @busqueda + '%'
                                   OR COALESCE(u.Telefono, N'') LIKE '%' + @busqueda + '%')
              AND (@segmento IS NULL OR @segmento = 'todos'
                   OR (@segmento = 'frecuentes' AND ISNULL(c.PedidosAprobados12Meses, 0) >= 3)
                   OR (@segmento = 'inactivos' AND (c.UltimoPedidoEn IS NULL OR c.UltimoPedidoEn < DATEADD(day, -180, SYSUTCDATETIME())))
                   OR (@segmento = 'nuevos' AND u.CreadoEn >= DATEADD(day, -30, SYSUTCDATETIME())));
            """;
        const string sqlClientes = """
            WITH Conteos AS (
                SELECT u.UsuarioId,
                       COUNT(p.PedidoId) AS PedidosCount,
                       SUM(CASE WHEN p.Estado IN ('Pagado', 'Entregado') AND p.CreadoEn >= DATEADD(month, -12, SYSUTCDATETIME()) THEN 1 ELSE 0 END) AS PedidosAprobados12Meses,
                       COALESCE(SUM(CASE WHEN p.Estado IN ('Pagado', 'Entregado') THEN
                           p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento ELSE 0 END), 0) AS Gastado,
                       MAX(CASE WHEN p.Estado IN ('Pagado', 'Entregado') THEN p.CreadoEn END) AS UltimoPedidoEn
                FROM dbo.Usuarios u
                LEFT JOIN dbo.Pedidos p ON p.UsuarioId = u.UsuarioId
                LEFT JOIN (
                    SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                    FROM dbo.PedidoDetalle
                    GROUP BY PedidoId
                ) detalle ON detalle.PedidoId = p.PedidoId
                WHERE u.Rol = 'Cliente'
                GROUP BY u.UsuarioId
            )
            SELECT u.UsuarioId, u.Nombre, u.Correo, COALESCE(u.Telefono, N'') AS Telefono,
                   u.CreadoEn, ISNULL(conteos.PedidosCount, 0) AS PedidosCount,
                   ISNULL(conteos.PedidosAprobados12Meses, 0) AS PedidosAprobados12Meses,
                   ISNULL(conteos.Gastado, 0) AS Gastado, conteos.UltimoPedidoEn, u.Suspendida
            FROM dbo.Usuarios u
            LEFT JOIN Conteos conteos ON conteos.UsuarioId = u.UsuarioId
            WHERE u.Rol = 'Cliente'
              AND (@busqueda IS NULL OR u.Nombre LIKE '%' + @busqueda + '%'
                                   OR u.Correo LIKE '%' + @busqueda + '%'
                                   OR COALESCE(u.Telefono, N'') LIKE '%' + @busqueda + '%')
              AND (@segmento IS NULL OR @segmento = 'todos'
                   OR (@segmento = 'frecuentes' AND ISNULL(conteos.PedidosAprobados12Meses, 0) >= 3)
                   OR (@segmento = 'inactivos' AND (conteos.UltimoPedidoEn IS NULL OR conteos.UltimoPedidoEn < DATEADD(day, -180, SYSUTCDATETIME())))
                   OR (@segmento = 'nuevos' AND u.CreadoEn >= DATEADD(day, -30, SYSUTCDATETIME())))
            ORDER BY u.CreadoEn DESC, u.UsuarioId DESC
            OFFSET @desplazamiento ROWS FETCH NEXT @cantidadPorPagina ROWS ONLY;
            """;
        using var db = new SqlConnection(conexion);
        var total = await db.ExecuteScalarAsync<int>(sqlConteo, new { busqueda, segmento });
        var clientes = (await db.QueryAsync<ClienteAdministrativo>(sqlClientes, new { busqueda, segmento, desplazamiento, cantidadPorPagina })).ToList();
        return (clientes, total);
    }

    public async Task<bool> CambiarSuspensionClienteAsync(int usuarioId, bool suspendida)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("UPDATE dbo.Usuarios SET Suspendida = @suspendida WHERE UsuarioId = @usuarioId AND Rol = 'Cliente';", new { usuarioId, suspendida }) == 1;
    }

    public async Task<CuentaCliente?> ObtenerClienteAdministrativoAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CuentaCliente>("""
            SELECT UsuarioId, Nombre, Correo, COALESCE(Telefono, N'') AS Telefono, PasswordHash,
                   DireccionProvincia, DireccionCanton, DireccionDistrito, DireccionOtrasSenas, DireccionZonaId,
                   Suspendida, CreadoEn
            FROM dbo.Usuarios
            WHERE UsuarioId = @usuarioId AND Rol = 'Cliente';
            """, new { usuarioId });
    }

    public async Task<IEnumerable<PedidoClienteAdministrativo>> ListarPedidosClienteAdministrativoAsync(int usuarioId)
    {
        const string sql = """
            SELECT p.PedidoId, p.Codigo, p.CreadoEn, p.Estado, p.MetodoEntrega,
                   p.NumeroGuia, p.CostoEnvio + COALESCE(detalle.Subtotal, 0) - p.Descuento AS Total
            FROM dbo.Pedidos p
            LEFT JOIN (
                SELECT PedidoId, SUM(Cantidad * PrecioUnitario) AS Subtotal
                FROM dbo.PedidoDetalle
                GROUP BY PedidoId
            ) detalle ON detalle.PedidoId = p.PedidoId
            WHERE p.UsuarioId = @usuarioId
            ORDER BY p.CreadoEn DESC, p.PedidoId DESC;
            """;
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: System.Data.CommandType.StoredProcedure);
        return await db.QueryAsync<PedidoClienteAdministrativo>(sql, new { usuarioId });
    }

    public async Task<int> ContarClientesAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Usuarios WHERE Rol = 'Cliente';");
    }
}
