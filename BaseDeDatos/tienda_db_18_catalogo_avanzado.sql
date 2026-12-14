-- Ejecutar una sola vez después de tienda_db_17_notificaciones_eliminacion.sql.
USE TiendaRopa;
GO

IF COL_LENGTH(N'dbo.Productos', N'PrecioAnterior') IS NULL
	ALTER TABLE dbo.Productos ADD PrecioAnterior DECIMAL(10,2) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'Exclusivo') IS NULL
	ALTER TABLE dbo.Productos ADD Exclusivo BIT NOT NULL CONSTRAINT DF_Productos_Exclusivo DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.Productos', N'PublicadoEnUtc') IS NULL
	ALTER TABLE dbo.Productos ADD PublicadoEnUtc DATETIME2 NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'CreadoEnUtc') IS NULL
	ALTER TABLE dbo.Productos ADD CreadoEnUtc DATETIME2 NOT NULL CONSTRAINT DF_Productos_CreadoEnUtc DEFAULT(SYSUTCDATETIME());
GO

UPDATE dbo.Productos
SET PublicadoEnUtc = COALESCE(PublicadoEnUtc, CreadoEnUtc)
WHERE Publicado = 1 AND PublicadoEnUtc IS NULL;
GO

IF OBJECT_ID(N'dbo.AvisosReposicion', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.AvisosReposicion (
		AvisoId BIGINT IDENTITY PRIMARY KEY,
		UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
		VarianteId INT NOT NULL REFERENCES dbo.Variantes(VarianteId),
		CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
		NotificadoEnUtc DATETIME2 NULL,
		CONSTRAINT UX_AvisosReposicion UNIQUE (UsuarioId, VarianteId)
	);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_SolicitarAvisoReposicion
	@UsuarioId INT,
	@VarianteId INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	IF NOT EXISTS (
		SELECT 1
		FROM dbo.Usuarios u
		JOIN dbo.Variantes v ON v.VarianteId = @VarianteId
		WHERE u.UsuarioId = @UsuarioId AND u.Rol = 'Cliente'
	)
		THROW 50030, 'La cuenta o talla no existe.', 1;

	IF EXISTS (SELECT 1 FROM dbo.Variantes WHERE VarianteId = @VarianteId AND Stock > 0)
	BEGIN
		SELECT CAST(1 AS INT) AS Resultado;
		RETURN;
	END;

	IF NOT EXISTS (
		SELECT 1 FROM dbo.AvisosReposicion
		WHERE UsuarioId = @UsuarioId AND VarianteId = @VarianteId
	)
		INSERT INTO dbo.AvisosReposicion (UsuarioId, VarianteId)
		VALUES (@UsuarioId, @VarianteId);

	SELECT CAST(0 AS INT) AS Resultado;
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_Variantes_AvisarReposicion
ON dbo.Variantes
AFTER UPDATE
AS
BEGIN
	SET NOCOUNT ON;

	INSERT INTO dbo.NotificacionesCliente
		(UsuarioId, PedidoId, Tipo, Titulo, Mensaje)
	SELECT a.UsuarioId, NULL, 'Reposicion',
		   N'Talla disponible nuevamente',
		   N'La talla ' + i.Talla + N' / ' + i.Color + N' de una prenda que guardaste ya está disponible.'
	FROM inserted i
	JOIN deleted d ON d.VarianteId = i.VarianteId
	JOIN dbo.AvisosReposicion a ON a.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = i.ProductoId
	WHERE i.Stock > 0 AND d.Stock = 0 AND a.NotificadoEnUtc IS NULL;

	UPDATE a
	SET NotificadoEnUtc = SYSUTCDATETIME()
	FROM dbo.AvisosReposicion a
	JOIN inserted i ON i.VarianteId = a.VarianteId
	JOIN deleted d ON d.VarianteId = i.VarianteId
	WHERE i.Stock > 0 AND d.Stock = 0;
END;
GO
