-- Ejecutar una sola vez en TiendaRopa después de tienda_db_14_cancelacion_cliente.sql.
USE TiendaRopa;
GO
CREATE TABLE dbo.CalificacionesProducto (
	UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
	ProductoId INT NOT NULL REFERENCES dbo.Productos(ProductoId),
	Calificacion TINYINT NOT NULL CHECK (Calificacion BETWEEN 1 AND 5),
	CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	ActualizadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	CONSTRAINT PK_CalificacionesProducto PRIMARY KEY (UsuarioId, ProductoId)
);
GO
CREATE INDEX IX_CalificacionesProducto_ProductoId
	ON dbo.CalificacionesProducto (ProductoId) INCLUDE (Calificacion);
GO
CREATE OR ALTER PROCEDURE dbo.sp_GuardarCalificacionProducto
	@UsuarioId INT,
	@ProductoId INT,
	@Calificacion TINYINT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	IF @Calificacion NOT BETWEEN 1 AND 5
		THROW 50020, 'La calificación debe estar entre 1 y 5.', 1;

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
		SELECT 1;
		RETURN;
	END;

	IF EXISTS (
		SELECT 1 FROM dbo.CalificacionesProducto WITH (UPDLOCK, HOLDLOCK)
		WHERE UsuarioId = @UsuarioId AND ProductoId = @ProductoId
	)
	BEGIN
		UPDATE dbo.CalificacionesProducto
		SET Calificacion = @Calificacion, ActualizadoEnUtc = SYSUTCDATETIME()
		WHERE UsuarioId = @UsuarioId AND ProductoId = @ProductoId;
	END
	ELSE
	BEGIN
		INSERT INTO dbo.CalificacionesProducto (UsuarioId, ProductoId, Calificacion)
		VALUES (@UsuarioId, @ProductoId, @Calificacion);
	END;

	COMMIT TRANSACTION;
	SELECT 0;
END;
GO
