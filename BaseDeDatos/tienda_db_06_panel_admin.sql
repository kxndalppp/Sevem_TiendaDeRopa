-- Ejecutar una sola vez en TiendaRopa después de tienda_db_05_whatsapp_pagos.sql.
USE TiendaRopa;
GO
IF COL_LENGTH(N'dbo.Productos', N'Publicado') IS NULL
	ALTER TABLE dbo.Productos ADD Publicado BIT NOT NULL CONSTRAINT DF_Productos_Publicado DEFAULT (1);
GO
IF COL_LENGTH(N'dbo.Productos', N'Destacado') IS NULL
	ALTER TABLE dbo.Productos ADD Destacado BIT NOT NULL CONSTRAINT DF_Productos_Destacado DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Pedidos') AND name = N'IX_Pedidos_Administracion')
	CREATE INDEX IX_Pedidos_Administracion ON dbo.Pedidos (Estado, MetodoEntrega, CreadoEn DESC);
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
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1 AND p.Publicado = 1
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
