-- Ejecutar una vez en bases de datos existentes para habilitar el registro manual de envíos.
USE TiendaRopa;
GO
ALTER PROCEDURE dbo.sp_RegistrarEnvio @PedidoId INT, @NumeroGuia VARCHAR(50) AS
BEGIN
	UPDATE dbo.Pedidos SET NumeroGuia = @NumeroGuia, EnviadoEn = SYSUTCDATETIME()
	WHERE PedidoId = @PedidoId AND Estado = 'Pagado' AND EnviadoEn IS NULL
	  AND NULLIF(LTRIM(RTRIM(@NumeroGuia)), '') IS NOT NULL;
	IF @@ROWCOUNT = 0 THROW 50007, 'La guía no es válida o el pedido no está pendiente de envío.', 1;
END
GO
ALTER PROCEDURE dbo.sp_MarcarEntregado @PedidoId INT AS
BEGIN
	UPDATE dbo.Pedidos SET Estado = 'Entregado', EntregadoEn = SYSUTCDATETIME()
	WHERE PedidoId = @PedidoId AND Estado = 'Pagado' AND EnviadoEn IS NOT NULL;
	IF @@ROWCOUNT = 0 THROW 50008, 'Solo se marcan entregados pedidos ya enviados.', 1;
END
GO
