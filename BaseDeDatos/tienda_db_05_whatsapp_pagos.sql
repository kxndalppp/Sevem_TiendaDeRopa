-- Ejecutar una sola vez, después de tienda_db_04_seguimiento.sql
USE TiendaRopa;
GO
DROP PROCEDURE IF EXISTS dbo.sp_RegistrarComprobante;
GO
ALTER PROCEDURE dbo.sp_CrearPedido
	@UsuarioId INT = NULL, @NombreCliente NVARCHAR(100), @Telefono VARCHAR(20),
	@Correo NVARCHAR(150) = NULL, @MetodoEntrega VARCHAR(10),
	@Direccion NVARCHAR(400), @ZonaId INT, @Items dbo.ItemsPedido READONLY
AS
BEGIN
	SET NOCOUNT ON; SET XACT_ABORT ON;
	EXEC dbo.sp_LiberarPedidosVencidos;
	IF NOT EXISTS (SELECT 1 FROM @Items) THROW 50001, 'El pedido no tiene prendas.', 1;

	DECLARE @Envio DECIMAL(10,2), @ZonaGuardada INT = NULLIF(@ZonaId, 0);
	IF @MetodoEntrega = 'Correos'
	BEGIN
		SELECT @Envio = Tarifa FROM dbo.ZonasEnvio WHERE ZonaId = @ZonaGuardada;
		IF @Envio IS NULL THROW 50004, 'La zona no tiene tarifa definida.', 1;
	END
	ELSE IF @MetodoEntrega = 'UberFlash'
	BEGIN
		SET @Envio = 0;
		SET @ZonaGuardada = NULL;
	END
	ELSE
		THROW 50009, 'El método de entrega no es válido.', 1;

	BEGIN TRAN;
	EXEC sys.sp_set_session_context N'Motivo', N'Pedido web';
	UPDATE v SET Stock = v.Stock - i.Cantidad
	FROM dbo.Variantes v
	JOIN @Items i ON i.VarianteId = v.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1
	WHERE v.Stock >= i.Cantidad;
	IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
		THROW 50002, 'Alguna prenda ya no está disponible.', 1;

	INSERT INTO dbo.Pedidos (UsuarioId, NombreCliente, Telefono, Correo, MetodoEntrega, Direccion, CostoEnvio, ZonaId)
	VALUES (@UsuarioId, @NombreCliente, @Telefono, @Correo, @MetodoEntrega, @Direccion, @Envio, @ZonaGuardada);
	DECLARE @Id INT = SCOPE_IDENTITY();
	INSERT INTO dbo.PedidoDetalle (PedidoId, VarianteId, Cantidad, PrecioUnitario)
	SELECT @Id, i.VarianteId, i.Cantidad, p.Precio
	FROM @Items i
	JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
	EXEC sys.sp_set_session_context N'Motivo', NULL;
	COMMIT;
	SELECT PedidoId, Codigo, VenceEn FROM dbo.Pedidos WHERE PedidoId = @Id;
END
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
ALTER PROCEDURE dbo.sp_AprobarPago @PedidoId INT, @AdminId INT AS
BEGIN
	SET NOCOUNT ON; SET XACT_ABORT ON;
	BEGIN TRAN;
	UPDATE dbo.Pedidos SET Estado = 'Pagado'
	WHERE PedidoId = @PedidoId
	  AND (Estado = 'EnRevision' OR (Estado = 'Pendiente' AND VenceEn >= SYSUTCDATETIME()));
	IF @@ROWCOUNT = 0 THROW 50005, 'El pedido venció o ya no está pendiente de pago.', 1;
	UPDATE dbo.Comprobantes SET AprobadoPor = @AdminId WHERE PedidoId = @PedidoId;
	COMMIT;
END
GO
