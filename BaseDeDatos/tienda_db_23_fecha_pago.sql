USE TiendaRopa;
GO
IF COL_LENGTH('dbo.Pedidos','PagadoEn') IS NULL
	ALTER TABLE dbo.Pedidos ADD PagadoEn DATETIME2 NULL;
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
ALTER PROCEDURE dbo.sp_AprobarPago @PedidoId INT, @AdminId INT AS
BEGIN
	SET NOCOUNT ON; SET XACT_ABORT ON;
	BEGIN TRAN;
	UPDATE dbo.Pedidos SET Estado = 'Pagado', PagadoEn = SYSUTCDATETIME()
	WHERE PedidoId = @PedidoId
	  AND (Estado = 'EnRevision' OR (Estado = 'Pendiente' AND VenceEn >= SYSUTCDATETIME()));
	IF @@ROWCOUNT = 0 THROW 50005, 'El pedido venció o ya no está pendiente de pago.', 1;
	UPDATE dbo.Comprobantes SET AprobadoPor = @AdminId WHERE PedidoId = @PedidoId;
	COMMIT;
END
GO

