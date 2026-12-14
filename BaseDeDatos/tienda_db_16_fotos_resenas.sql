-- Ejecutar una sola vez en TiendaRopa después de tienda_db_15_calificaciones_productos.sql.
USE TiendaRopa;
GO
ALTER TABLE dbo.CalificacionesProducto ADD
	Resena NVARCHAR(1000) NULL,
	ImagenBlobName NVARCHAR(50) NULL;
GO
CREATE OR ALTER PROCEDURE dbo.sp_GuardarCalificacionProducto
	@UsuarioId INT,
	@ProductoId INT,
	@Calificacion TINYINT,
	@Resena NVARCHAR(1000) = NULL,
	@ImagenBlobName NVARCHAR(50) = NULL,
	@QuitarImagen BIT = 0
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	IF @Calificacion NOT BETWEEN 1 AND 5
		THROW 50020, 'La calificación debe estar entre 1 y 5.', 1;

	IF @Resena IS NOT NULL AND LEN(@Resena) > 1000
		THROW 50021, 'La reseña supera el máximo permitido.', 1;

	BEGIN TRANSACTION;
	IF NOT EXISTS (
		SELECT 1
		FROM dbo.Pedidos p WITH (HOLDLOCK)
		JOIN dbo.PedidoDetalle d ON d.PedidoId = p.PedidoId
		JOIN dbo.Variantes v ON v.VarianteId = d.VarianteId
		WHERE p.UsuarioId = @UsuarioId
		  AND p.Estado IN ('Pagado', 'Entregado')
		  AND v.ProductoId = @ProductoId
	)
	BEGIN
		COMMIT TRANSACTION;
		SELECT CAST(1 AS INT) AS Resultado, CAST(NULL AS NVARCHAR(50)) AS ImagenAnterior;
		RETURN;
	END;

	DECLARE @ImagenAnterior NVARCHAR(50);
	SELECT @ImagenAnterior = ImagenBlobName
	FROM dbo.CalificacionesProducto WITH (UPDLOCK, HOLDLOCK)
	WHERE UsuarioId = @UsuarioId AND ProductoId = @ProductoId;

	IF EXISTS (
		SELECT 1 FROM dbo.CalificacionesProducto
		WHERE UsuarioId = @UsuarioId AND ProductoId = @ProductoId
	)
	BEGIN
		UPDATE dbo.CalificacionesProducto
		SET Calificacion = @Calificacion,
			Resena = NULLIF(LTRIM(RTRIM(@Resena)), N''),
			ImagenBlobName = CASE
				WHEN @QuitarImagen = 1 THEN NULL
				WHEN @ImagenBlobName IS NOT NULL THEN @ImagenBlobName
				ELSE ImagenBlobName
			END,
			ActualizadoEnUtc = SYSUTCDATETIME()
		WHERE UsuarioId = @UsuarioId AND ProductoId = @ProductoId;
		IF @QuitarImagen = 1 OR @ImagenBlobName IS NOT NULL
			SET @ImagenAnterior = CASE WHEN @ImagenAnterior = @ImagenBlobName THEN NULL ELSE @ImagenAnterior END;
	END
	ELSE
	BEGIN
		INSERT INTO dbo.CalificacionesProducto (UsuarioId, ProductoId, Calificacion, Resena, ImagenBlobName)
		VALUES (@UsuarioId, @ProductoId, @Calificacion, NULLIF(LTRIM(RTRIM(@Resena)), N''), @ImagenBlobName);
		SET @ImagenAnterior = NULL;
	END;

	COMMIT TRANSACTION;
	SELECT CAST(0 AS INT) AS Resultado, @ImagenAnterior AS ImagenAnterior;
END;
GO
