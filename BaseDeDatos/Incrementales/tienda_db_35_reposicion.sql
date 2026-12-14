-- La clave original tiene un nombre generado por cada instalación.
DECLARE @fk sysname = (
    SELECT fk.name FROM sys.foreign_keys fk
    JOIN sys.foreign_key_columns c ON c.constraint_object_id=fk.object_id
    WHERE fk.parent_object_id=OBJECT_ID('dbo.AvisosReposicion')
      AND fk.referenced_object_id=OBJECT_ID('dbo.Usuarios')
      AND COL_NAME(c.parent_object_id,c.parent_column_id)='UsuarioId'
);
IF @fk IS NULL THROW 50135,'Falta la relación de avisos con usuarios.',1;
DECLARE @sql nvarchar(max)=N'ALTER TABLE dbo.AvisosReposicion DROP CONSTRAINT '+QUOTENAME(@fk);
EXEC sys.sp_executesql @sql;
ALTER TABLE dbo.AvisosReposicion ADD CONSTRAINT FK_AvisosReposicion_Usuario
    FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE;
CREATE INDEX IX_Reposicion_Pendiente ON dbo.AvisosReposicion(VarianteId,UsuarioId)
    INCLUDE(NotificadoEnUtc) WHERE NotificadoEnUtc IS NULL;
GO
ALTER PROCEDURE dbo.sp_SolicitarAvisoReposicion @UsuarioId int, @VarianteId int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @stock int;
    SELECT @stock=v.Stock
    FROM dbo.Variantes v WITH (UPDLOCK,HOLDLOCK)
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
    WHERE v.VarianteId=@VarianteId AND p.Activo=1 AND p.Publicado=1 AND p.EsPiezaUnica=0;
    IF @stock IS NULL OR NOT EXISTS (
        SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@UsuarioId AND Rol='Cliente' AND Suspendida=0)
        THROW 50030,'La cuenta o la variante no admite avisos.',1;
    IF @stock=0
    BEGIN
        UPDATE dbo.AvisosReposicion SET CreadoEnUtc=SYSUTCDATETIME(),NotificadoEnUtc=NULL
        WHERE UsuarioId=@UsuarioId AND VarianteId=@VarianteId AND NotificadoEnUtc IS NOT NULL;
        IF NOT EXISTS (SELECT 1 FROM dbo.AvisosReposicion WHERE UsuarioId=@UsuarioId AND VarianteId=@VarianteId)
            INSERT dbo.AvisosReposicion(UsuarioId,VarianteId) VALUES(@UsuarioId,@VarianteId);
    END
    COMMIT;
    SELECT CASE WHEN @stock=0 THEN 0 ELSE 1 END Resultado;
END
GO
CREATE TYPE dbo.VariantesRepuestas AS TABLE (VarianteId int PRIMARY KEY);
GO
CREATE PROCEDURE dbo.sp_NotificarReposicion @variantes dbo.VariantesRepuestas READONLY AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @avisos TABLE (UsuarioId int, Mensaje nvarchar(500));
    UPDATE a SET NotificadoEnUtc=SYSUTCDATETIME()
    OUTPUT inserted.UsuarioId, CONCAT(p.Nombre,N' volvió a estar disponible en talla ',v.Talla,
        N' y color ',v.Color,N'. La disponibilidad puede cambiar.') INTO @avisos
    FROM dbo.AvisosReposicion a
    JOIN @variantes r ON r.VarianteId=a.VarianteId
    JOIN dbo.Variantes v ON v.VarianteId=r.VarianteId
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
    JOIN dbo.Usuarios u ON u.UsuarioId=a.UsuarioId
    WHERE a.NotificadoEnUtc IS NULL AND v.Stock>0 AND p.Activo=1 AND p.Publicado=1
      AND p.EsPiezaUnica=0 AND u.Rol='Cliente' AND u.Suspendida=0;
    INSERT dbo.NotificacionesCliente(UsuarioId,Tipo,Titulo,Mensaje)
        SELECT UsuarioId,'Reposicion',N'Talla disponible nuevamente',Mensaje FROM @avisos;
    COMMIT;
END
GO
ALTER TRIGGER dbo.tr_Variantes_AvisarReposicion ON dbo.Variantes AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(Stock) RETURN;
    DECLARE @ids dbo.VariantesRepuestas;
    INSERT @ids SELECT i.VarianteId FROM inserted i JOIN deleted d ON i.VarianteId=d.VarianteId
        WHERE i.Stock>0 AND d.Stock=0;
    IF EXISTS (SELECT 1 FROM @ids) EXEC dbo.sp_NotificarReposicion @ids;
END
GO
CREATE TRIGGER dbo.tr_Productos_AvisarReposicion ON dbo.Productos AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT (UPDATE(Activo) OR UPDATE(Publicado) OR UPDATE(EsPiezaUnica)) RETURN;
    DECLARE @ids dbo.VariantesRepuestas;
    INSERT @ids SELECT v.VarianteId FROM inserted i JOIN deleted d ON i.ProductoId=d.ProductoId
        JOIN dbo.Variantes v ON v.ProductoId=i.ProductoId
        WHERE i.Activo=1 AND i.Publicado=1 AND i.EsPiezaUnica=0 AND v.Stock>0
          AND (d.Activo=0 OR d.Publicado=0 OR d.EsPiezaUnica=1);
    IF EXISTS (SELECT 1 FROM @ids) EXEC dbo.sp_NotificarReposicion @ids;
END
GO
