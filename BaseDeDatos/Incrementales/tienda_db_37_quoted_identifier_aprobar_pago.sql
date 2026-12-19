-- Corrige las opciones SET capturadas por sp_AprobarPago al crearlo o alterarlo.
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.sp_AprobarPago @PedidoId INT, @AdminId INT AS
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
