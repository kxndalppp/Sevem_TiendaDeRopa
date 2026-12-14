-- Ejecutar una sola vez en TiendaRopa después de tienda_db_16_fotos_resenas.sql.
USE TiendaRopa;
GO

IF OBJECT_ID(N'dbo.NotificacionesCliente', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.NotificacionesCliente (
		NotificacionId BIGINT IDENTITY PRIMARY KEY,
		UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
		PedidoId INT NULL REFERENCES dbo.Pedidos(PedidoId),
		Tipo VARCHAR(30) NOT NULL,
		Titulo NVARCHAR(120) NOT NULL,
		Mensaje NVARCHAR(500) NOT NULL,
		Leida BIT NOT NULL DEFAULT 0,
		CreadaEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
	);

	CREATE INDEX IX_NotificacionesCliente_Usuario
		ON dbo.NotificacionesCliente (UsuarioId, Leida, CreadaEnUtc DESC);
END;
GO

CREATE OR ALTER TRIGGER dbo.tr_Pedidos_NotificarCambios
ON dbo.Pedidos
AFTER UPDATE
AS
BEGIN
	SET NOCOUNT ON;

	INSERT INTO dbo.NotificacionesCliente
		(UsuarioId, PedidoId, Tipo, Titulo, Mensaje)
	SELECT DISTINCT i.UsuarioId, i.PedidoId,
		   'EstadoPedido',
		   N'Tu pedido #' + CAST(i.PedidoId AS NVARCHAR(10)) + N' cambió',
		   N'El estado actualizado es: ' +
		   CASE i.Estado
			   WHEN 'Pendiente' THEN N'pendiente de pago'
			   WHEN 'EnRevision' THEN N'pago en revisión'
			   WHEN 'Pagado' THEN N'pago aprobado'
			   WHEN 'Entregado' THEN N'entregado'
			   WHEN 'Cancelado' THEN N'cancelado'
			   ELSE i.Estado
		   END
	FROM inserted i
	JOIN deleted d ON d.PedidoId = i.PedidoId
	WHERE i.UsuarioId IS NOT NULL
	  AND i.Estado <> d.Estado
	  AND OBJECT_ID(N'dbo.NotificacionesCliente', N'U') IS NOT NULL;

	INSERT INTO dbo.NotificacionesCliente
		(UsuarioId, PedidoId, Tipo, Titulo, Mensaje)
	SELECT DISTINCT i.UsuarioId, i.PedidoId,
		   'EnvioRegistrado',
		   N'Pedido #' + CAST(i.PedidoId AS NVARCHAR(10)) + N' enviado',
		   N'Se registró la guía: ' + i.NumeroGuia
	FROM inserted i
	JOIN deleted d ON d.PedidoId = i.PedidoId
	WHERE i.UsuarioId IS NOT NULL
	  AND i.NumeroGuia IS NOT NULL
	  AND ISNULL(i.NumeroGuia, '') <> ISNULL(d.NumeroGuia, '');
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_EliminarCuentaCliente
	@UsuarioId INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	BEGIN TRANSACTION;

	SELECT CAST(CASE WHEN EXISTS (
		SELECT 1 FROM dbo.Usuarios WHERE UsuarioId = @UsuarioId AND Rol = 'Cliente'
	) THEN 1 ELSE 0 END AS BIT) AS Eliminada;

	IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId = @UsuarioId AND Rol = 'Cliente')
	BEGIN
		COMMIT TRANSACTION;
		RETURN;
	END;

	SELECT ImagenBlobName
	FROM dbo.CalificacionesProducto
	WHERE UsuarioId = @UsuarioId AND ImagenBlobName IS NOT NULL;

	DELETE FROM dbo.NotificacionesCliente WHERE UsuarioId = @UsuarioId;
	DELETE FROM dbo.CarritoCliente WHERE UsuarioId = @UsuarioId;
	DELETE FROM dbo.FavoritosCliente WHERE UsuarioId = @UsuarioId;
	DELETE FROM dbo.DireccionesCliente WHERE UsuarioId = @UsuarioId;
	DELETE FROM dbo.CalificacionesProducto WHERE UsuarioId = @UsuarioId;

	UPDATE dbo.Pedidos
	SET UsuarioId = NULL
	WHERE UsuarioId = @UsuarioId;

	DELETE FROM dbo.Usuarios
	WHERE UsuarioId = @UsuarioId AND Rol = 'Cliente';

	COMMIT TRANSACTION;
END;
GO
