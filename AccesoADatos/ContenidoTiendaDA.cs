using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class ContenidoTiendaDA(string conexion) : IContenidoTiendaDA
{
    public async Task<IReadOnlyList<BannerInicio>> ListarBannersAsync(bool soloActivos)
    {
        using var db = new SqlConnection(conexion);
        var banners = await db.QueryAsync<BannerInicio>("""
            SELECT BannerId, Titulo, Enlace, ImagenBlobName, Orden, Activo
            FROM dbo.BannersInicio
            WHERE @soloActivos = 0 OR Activo = 1
            ORDER BY Orden, BannerId;
            """, new { soloActivos });
        return banners.ToList();
    }

    public async Task<bool> GuardarBannerAsync(BannerInicio banner)
    {
        using var db = new SqlConnection(conexion);
        if (banner.BannerId == 0)
        {
            await db.ExecuteAsync("""
                INSERT INTO dbo.BannersInicio (Titulo, Enlace, ImagenBlobName, Orden, Activo)
                VALUES (@Titulo, @Enlace, @ImagenBlobName, @Orden, @Activo);
                """, banner);
            return true;
        }
        return await db.ExecuteAsync("""
            UPDATE dbo.BannersInicio
            SET Titulo = @Titulo, Enlace = @Enlace, ImagenBlobName = @ImagenBlobName, Orden = @Orden
            WHERE BannerId = @BannerId;
            """, banner) == 1;
    }

    public async Task<bool> CambiarEstadoBannerAsync(int bannerId, bool activo)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("UPDATE dbo.BannersInicio SET Activo = @activo WHERE BannerId = @bannerId;", new { bannerId, activo }) == 1;
    }

    public async Task<IReadOnlyList<ColeccionTienda>> ListarColeccionesAsync(bool soloActivas)
    {
        using var db = new SqlConnection(conexion);
        var colecciones = await db.QueryAsync<ColeccionTienda>("""
            SELECT c.ColeccionId, c.Nombre, c.Descripcion, c.ImagenBlobName, c.Activa, c.Destacada, c.Orden,
                   c.EsLanzamiento, c.LanzamientoEnUtc, c.AvisosEnviadosEnUtc,
                   (SELECT COUNT(*) FROM dbo.SuscripcionesLanzamiento sl WHERE sl.ColeccionId = c.ColeccionId AND sl.NotificadoEnUtc IS NULL) AS SuscriptoresPendientes,
                   COALESCE(STRING_AGG(CONVERT(varchar(12), pc.ProductoId), ',') WITHIN GROUP (ORDER BY pc.Orden, pc.ProductoId), '') AS ProductosIds
            FROM dbo.Colecciones c
            LEFT JOIN dbo.ProductosColeccion pc ON pc.ColeccionId = c.ColeccionId
            WHERE @soloActivas = 0 OR c.Activa = 1
            GROUP BY c.ColeccionId, c.Nombre, c.Descripcion, c.ImagenBlobName, c.Activa, c.Destacada, c.Orden,
                     c.EsLanzamiento, c.LanzamientoEnUtc, c.AvisosEnviadosEnUtc
            ORDER BY c.Orden, c.ColeccionId;
            """, new { soloActivas });
        return colecciones.ToList();
    }

    public async Task<bool> GuardarColeccionAsync(ColeccionTienda coleccion, IReadOnlyList<int> productosIds)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var nombreDuplicado = await db.ExecuteScalarAsync<bool>("""
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Colecciones WITH (UPDLOCK, HOLDLOCK)
                WHERE Nombre = @Nombre AND ColeccionId <> @ColeccionId
            ) THEN 1 ELSE 0 END);
            """, coleccion, transaction);
        if (nombreDuplicado)
        {
            transaction.Rollback();
            return false;
        }

        int coleccionId;
        if (coleccion.ColeccionId == 0)
        {
            coleccionId = await db.ExecuteScalarAsync<int>("""
                INSERT INTO dbo.Colecciones (Nombre, Descripcion, Activa, Destacada, Orden, EsLanzamiento, LanzamientoEnUtc)
                OUTPUT INSERTED.ColeccionId
                VALUES (@Nombre, @Descripcion, @Activa, @Destacada, @Orden, @EsLanzamiento, @LanzamientoEnUtc);
                """, coleccion, transaction);
        }
        else
        {
            var actualizada = await db.ExecuteAsync("""
                UPDATE dbo.Colecciones SET Nombre = @Nombre, Descripcion = @Descripcion,
                    Activa = @Activa, Destacada = @Destacada, Orden = @Orden,
                    EsLanzamiento = @EsLanzamiento, LanzamientoEnUtc = @LanzamientoEnUtc
                WHERE ColeccionId = @ColeccionId;
                """, coleccion, transaction);
            if (actualizada != 1)
            {
                transaction.Rollback();
                return false;
            }
            coleccionId = coleccion.ColeccionId;
        }

        var ids = productosIds.Distinct().ToArray();
        if (ids.Length > 0)
        {
            var existentes = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Productos WHERE ProductoId IN @ids AND Activo = 1 AND Publicado = 1;", new { ids }, transaction);
            if (existentes != ids.Length)
            {
                transaction.Rollback();
                return false;
            }
        }
        await db.ExecuteAsync("DELETE FROM dbo.ProductosColeccion WHERE ColeccionId = @coleccionId;", new { coleccionId }, transaction);
        await db.ExecuteAsync("INSERT INTO dbo.ProductosColeccion (ColeccionId, ProductoId, Orden) VALUES (@coleccionId, @ProductoId, @Orden);",
            ids.Select((id, orden) => new { coleccionId, ProductoId = id, Orden = orden }), transaction);
        transaction.Commit();
        return true;
    }

    public async Task<IReadOnlyList<SeleccionInicio>> ListarSeleccionesInicioAsync()
    {
        using var db = new SqlConnection(conexion);
        var seleccion = await db.QueryAsync<SeleccionInicio>("""
            SELECT s.Tipo, s.ReferenciaId, s.Orden,
                   CASE s.Tipo WHEN 'Producto' THEN p.Nombre WHEN 'Categoria' THEN c.Nombre WHEN 'Coleccion' THEN col.Nombre END AS Nombre
            FROM dbo.SeleccionInicio s
            LEFT JOIN dbo.Productos p ON s.Tipo = 'Producto' AND p.ProductoId = s.ReferenciaId
            LEFT JOIN dbo.Categorias c ON s.Tipo = 'Categoria' AND c.CategoriaId = s.ReferenciaId
            LEFT JOIN dbo.Colecciones col ON s.Tipo = 'Coleccion' AND col.ColeccionId = s.ReferenciaId
            WHERE s.Activa = 1
            ORDER BY s.Orden, s.SeleccionId;
            """);
        return seleccion.ToList();
    }

    public async Task<bool> GuardarSeleccionesInicioAsync(IReadOnlyList<SeleccionInicio> selecciones)
    {
        if (selecciones.Count > 24 || selecciones.Any(item => item.ReferenciaId < 1 || item.Tipo is not ("Producto" or "Categoria" or "Coleccion")))
            return false;

        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(System.Data.IsolationLevel.Serializable);
        foreach (var item in selecciones)
        {
            var query = item.Tipo switch
            {
                "Producto" => "SELECT COUNT(*) FROM dbo.Productos WHERE ProductoId = @id AND Activo = 1 AND Publicado = 1;",
                "Categoria" => "SELECT COUNT(*) FROM dbo.Categorias WHERE CategoriaId = @id;",
                _ => "SELECT COUNT(*) FROM dbo.Colecciones WHERE ColeccionId = @id AND Activa = 1;"
            };
            if (await db.ExecuteScalarAsync<int>(query, new { id = item.ReferenciaId }, transaction) != 1)
            {
                transaction.Rollback();
                return false;
            }
        }

        await db.ExecuteAsync("DELETE FROM dbo.SeleccionInicio;", transaction: transaction);
        await db.ExecuteAsync("""
            INSERT INTO dbo.SeleccionInicio (Tipo, ReferenciaId, Orden, Activa)
            VALUES (@Tipo, @ReferenciaId, @Orden, 1);
            """, selecciones.Select((item, index) => new { item.Tipo, item.ReferenciaId, Orden = index }), transaction);
        transaction.Commit();
        return true;
    }

    public async Task<IEnumerable<OpcionInventario>> ListarMarcasAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<OpcionInventario>("SELECT MarcaId AS Id, Nombre FROM dbo.Marcas ORDER BY Nombre;");
    }

    public async Task<bool> GuardarMarcaAsync(int marcaId, string nombre)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var duplicada = await db.ExecuteScalarAsync<bool>("""
            SELECT CONVERT(bit, CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Marcas WITH (UPDLOCK, HOLDLOCK)
                WHERE Nombre = @nombre AND MarcaId <> @marcaId
            ) THEN 1 ELSE 0 END);
            """, new { nombre, marcaId }, transaction);
        if (duplicada)
        {
            transaction.Rollback();
            return false;
        }

        var filas = marcaId == 0
            ? await db.ExecuteAsync("INSERT INTO dbo.Marcas (Nombre) VALUES (@nombre);", new { nombre }, transaction)
            : await db.ExecuteAsync("UPDATE dbo.Marcas SET Nombre = @nombre WHERE MarcaId = @marcaId;", new { nombre, marcaId }, transaction);
        transaction.Commit();
        return filas > 0;
    }

    public async Task<ContenidoMarca?> ObtenerContenidoMarcaAsync(int marcaId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<ContenidoMarca>("""
            SELECT MarcaId, Eslogan, Historia, ImagenPortadaUrl
            FROM dbo.ContenidoMarca
            WHERE MarcaId = @marcaId;
            """, new { marcaId });
    }

    public async Task<bool> GuardarContenidoMarcaAsync(ContenidoMarca marca)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            MERGE dbo.ContenidoMarca AS destino
            USING (SELECT @MarcaId AS MarcaId) AS origen ON destino.MarcaId = origen.MarcaId
            WHEN MATCHED THEN UPDATE SET Eslogan = @Eslogan, Historia = @Historia,
                ImagenPortadaUrl = @ImagenPortadaUrl, ActualizadaEnUtc = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (MarcaId, Eslogan, Historia, ImagenPortadaUrl)
                VALUES (@MarcaId, @Eslogan, @Historia, @ImagenPortadaUrl);
            """, marca) > 0;
    }

    public async Task<IReadOnlyList<PreguntaFrecuente>> ListarPreguntasFrecuentesAsync(bool soloActivas)
    {
        using var db = new SqlConnection(conexion);
        var preguntas = await db.QueryAsync<PreguntaFrecuente>("""
            SELECT PreguntaId, Pregunta, Respuesta, Orden, Activa
            FROM dbo.PreguntasFrecuentes
            WHERE @soloActivas = 0 OR Activa = 1
            ORDER BY Orden, PreguntaId;
            """, new { soloActivas });
        return preguntas.ToList();
    }

    public async Task<bool> GuardarPreguntaFrecuenteAsync(PreguntaFrecuente pregunta)
    {
        using var db = new SqlConnection(conexion);
        if (pregunta.PreguntaId == 0)
        {
            await db.ExecuteAsync("""
                INSERT INTO dbo.PreguntasFrecuentes (Pregunta, Respuesta, Orden, Activa)
                VALUES (@Pregunta, @Respuesta, @Orden, @Activa);
                """, pregunta);
            return true;
        }
        return await db.ExecuteAsync("""
            UPDATE dbo.PreguntasFrecuentes
            SET Pregunta = @Pregunta, Respuesta = @Respuesta, Orden = @Orden, Activa = @Activa
            WHERE PreguntaId = @PreguntaId;
            """, pregunta) == 1;
    }

    public async Task<bool> CambiarEstadoPreguntaFrecuenteAsync(int preguntaId, bool activa)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("UPDATE dbo.PreguntasFrecuentes SET Activa = @activa WHERE PreguntaId = @preguntaId;", new { preguntaId, activa }) == 1;
    }

    public async Task<bool> EliminarPreguntaFrecuenteAsync(int preguntaId)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("DELETE FROM dbo.PreguntasFrecuentes WHERE PreguntaId = @preguntaId;", new { preguntaId }) == 1;
    }

    public async Task<IReadOnlyList<PaginaInformativa>> ListarPaginasInformativasAsync()
    {
        using var db = new SqlConnection(conexion);
        var paginas = await db.QueryAsync<PaginaInformativa>("""
            SELECT Clave, Titulo, Contenido, Activa, ActualizadaEnUtc
            FROM dbo.PaginasInformativas
            ORDER BY CASE Clave WHEN 'cambios' THEN 1 WHEN 'terminos' THEN 2 WHEN 'privacidad' THEN 3 WHEN 'guia-tallas' THEN 4 ELSE 5 END;
            """);
        return paginas.ToList();
    }

    public async Task<PaginaInformativa?> ObtenerPaginaInformativaAsync(string clave, bool soloActiva)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<PaginaInformativa>("""
            SELECT Clave, Titulo, Contenido, Activa, ActualizadaEnUtc
            FROM dbo.PaginasInformativas
            WHERE Clave = @clave AND (@soloActiva = 0 OR Activa = 1);
            """, new { clave, soloActiva });
    }

    public async Task<bool> GuardarPaginaInformativaAsync(PaginaInformativa pagina)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.PaginasInformativas
            SET Titulo = @Titulo, Contenido = @Contenido, Activa = @Activa, ActualizadaEnUtc = SYSUTCDATETIME()
            WHERE Clave = @Clave;
            """, pagina) == 1;
    }

    public async Task<bool> GuardarSuscripcionLanzamientoAsync(int coleccionId, string correo)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteScalarAsync<int>("""
            IF EXISTS (SELECT 1 FROM dbo.Colecciones WHERE ColeccionId = @coleccionId AND Activa = 1 AND EsLanzamiento = 1 AND LanzamientoEnUtc > SYSUTCDATETIME())
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.SuscripcionesLanzamiento WHERE ColeccionId = @coleccionId AND Correo = @correo)
                    INSERT INTO dbo.SuscripcionesLanzamiento (ColeccionId, Correo) VALUES (@coleccionId, @correo);
                SELECT 1;
            END
            ELSE SELECT 0;
            """, new { coleccionId, correo }) == 1;
    }

    public async Task<IReadOnlyList<string>> ListarSuscripcionesPendientesAsync(int coleccionId)
    {
        using var db = new SqlConnection(conexion);
        var correos = await db.QueryAsync<string>("""
            SELECT Correo FROM dbo.SuscripcionesLanzamiento
            WHERE ColeccionId = @coleccionId AND NotificadoEnUtc IS NULL
            ORDER BY SuscripcionId;
            """, new { coleccionId });
        return correos.ToList();
    }

    public async Task<bool> MarcarAvisoLanzamientoEnviadoAsync(int coleccionId, string correo)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.SuscripcionesLanzamiento SET NotificadoEnUtc = SYSUTCDATETIME()
            WHERE ColeccionId = @coleccionId AND Correo = @correo AND NotificadoEnUtc IS NULL;
            """, new { coleccionId, correo }) == 1;
    }

    public async Task<bool> MarcarLanzamientoNotificadoAsync(int coleccionId)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE dbo.Colecciones SET AvisosEnviadosEnUtc = SYSUTCDATETIME()
            WHERE ColeccionId = @coleccionId AND EsLanzamiento = 1;
            """, new { coleccionId }) == 1;
    }
}
