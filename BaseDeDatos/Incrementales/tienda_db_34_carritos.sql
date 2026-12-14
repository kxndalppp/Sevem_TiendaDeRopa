ALTER TABLE dbo.Usuarios ADD RecordatorioCarritoDesde datetime2 NULL;
GO
CREATE INDEX IX_Notificaciones_Carrito ON dbo.NotificacionesCliente(UsuarioId,CreadaEnUtc)
    WHERE Tipo='CarritoAbandonado';
GO
CREATE VIEW dbo.CarritosRecuperables AS
    SELECT c.UsuarioId, MAX(c.ActualizadoEnUtc) UltimoCambio
    FROM dbo.CarritoCliente c
    JOIN dbo.Usuarios u ON u.UsuarioId=c.UsuarioId AND u.Rol='Cliente' AND u.Suspendida=0
    JOIN dbo.Variantes v ON v.VarianteId=c.VarianteId
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
    GROUP BY c.UsuarioId
    HAVING MAX(c.ActualizadoEnUtc) BETWEEN DATEADD(day,-7,SYSUTCDATETIME()) AND DATEADD(hour,-24,SYSUTCDATETIME())
       AND MAX(CASE WHEN p.Activo=1 AND p.Publicado=1 AND v.Stock>=c.Cantidad THEN 1 ELSE 0 END)=1;
GO
CREATE PROCEDURE dbo.sp_RecordarCarritos AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @resultado int;
    EXEC @resultado=sys.sp_getapplock @Resource='RecordarCarritos', @LockMode='Exclusive',
        @LockOwner='Transaction', @LockTimeout=5000;
    IF @resultado<0 THROW 50134,'No se pudo procesar el lote de carritos.',1;

    DECLARE @ahora datetime2=SYSUTCDATETIME();
    DECLARE @avisos TABLE(NotificacionId bigint);
    INSERT dbo.NotificacionesCliente(UsuarioId,Tipo,Titulo,Mensaje,CreadaEnUtc)
    OUTPUT inserted.NotificacionId INTO @avisos
    SELECT TOP (100) u.UsuarioId,'CarritoAbandonado',N'Todavía tenés prendas en el carrito',
        N'Revisá tu carrito para retomar la compra. Los precios y las existencias pueden cambiar.',@ahora
    FROM dbo.Usuarios u
    JOIN dbo.CarritosRecuperables c ON c.UsuarioId=u.UsuarioId
    WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificacionesCliente n
        WHERE n.UsuarioId=u.UsuarioId AND n.Tipo='CarritoAbandonado' AND n.CreadaEnUtc>=c.UltimoCambio)
    ORDER BY c.UltimoCambio,u.UsuarioId;
    COMMIT;
    SELECT NotificacionId FROM @avisos;
END
GO
