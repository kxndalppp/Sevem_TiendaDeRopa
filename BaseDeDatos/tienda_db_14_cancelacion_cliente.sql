-- Ejecutar una sola vez en TiendaRopa después de tienda_db_13_carrito_persistente.sql.
USE TiendaRopa;
GO
CREATE OR ALTER PROCEDURE dbo.sp_CancelarPedidoCliente
	@UsuarioId INT,
	@PedidoId INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	DECLARE @Estado VARCHAR(20), @VenceEn DATETIME2, @Resultado INT, @Motivo NVARCHAR(50);

	BEGIN TRANSACTION;
	SELECT @Estado = Estado, @VenceEn = VenceEn
	FROM dbo.Pedidos WITH (UPDLOCK, HOLDLOCK)
	WHERE PedidoId = @PedidoId AND UsuarioId = @UsuarioId;

	IF @Estado IS NULL
	BEGIN
		COMMIT TRANSACTION;
		SELECT 1;
		RETURN;
	END;

	IF @Estado <> 'Pendiente'
	BEGIN
		COMMIT TRANSACTION;
		SELECT 2;
		RETURN;
	END;

	SET @Resultado = CASE WHEN @VenceEn < SYSUTCDATETIME() THEN 3 ELSE 0 END;
	UPDATE dbo.Pedidos SET Estado = 'Cancelado' WHERE PedidoId = @PedidoId;

	SET @Motivo = CASE WHEN @Resultado = 3 THEN N'Apartado vencido' ELSE N'Cancelado por cliente' END;
	EXEC sys.sp_set_session_context N'Motivo', @Motivo;
	UPDATE v SET Stock = v.Stock + d.Cantidad
	FROM dbo.Variantes v
	JOIN (
		SELECT VarianteId, SUM(Cantidad) AS Cantidad
		FROM dbo.PedidoDetalle
		WHERE PedidoId = @PedidoId
		GROUP BY VarianteId
	) d ON d.VarianteId = v.VarianteId;
	EXEC sys.sp_set_session_context N'Motivo', NULL;

	COMMIT TRANSACTION;
	SELECT @Resultado;
END;
GO
