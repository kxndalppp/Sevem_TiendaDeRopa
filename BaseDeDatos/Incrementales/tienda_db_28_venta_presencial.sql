ALTER TABLE dbo.VentasPersona ADD IntentoId uniqueidentifier NULL, VendedorId int NULL REFERENCES dbo.Usuarios;
GO
CREATE UNIQUE INDEX UX_VentasPersona_Intento ON dbo.VentasPersona(IntentoId) WHERE IntentoId IS NOT NULL;
GO
CREATE PROCEDURE dbo.sp_ConfirmarVentaPersona
    @IntentoId uniqueidentifier, @VendedorId int, @MetodoPago varchar(10), @Items dbo.ItemsPedido READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @IntentoId IS NULL OR @IntentoId='00000000-0000-0000-0000-000000000000'
       OR @MetodoPago IS NULL OR @MetodoPago NOT IN ('Efectivo','SINPE')
       OR (SELECT COUNT(*) FROM @Items) NOT BETWEEN 1 AND 30
       OR EXISTS (SELECT 1 FROM @Items WHERE Cantidad>100)
        THROW 51120, 'Datos de venta inválidos.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@VendedorId AND Rol='Admin')
        THROW 51100, 'Administrador inválido.', 1;
    EXEC dbo.sp_LiberarPedidosVencidos;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @Recurso nvarchar(80)=CONCAT('pos:',CONVERT(varchar(36),@IntentoId)), @Bloqueo int, @Id int;
        EXEC @Bloqueo=sys.sp_getapplock @Resource=@Recurso,@LockMode='Exclusive',@LockTimeout=10000;
        IF @Bloqueo<0 THROW 51121, 'No se pudo confirmar la venta.', 1;
        SELECT @Id=VentaId FROM dbo.VentasPersona WHERE IntentoId=@IntentoId;
        IF @Id IS NOT NULL
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.VentasPersona WHERE VentaId=@Id AND MetodoPago=@MetodoPago AND VendedorId=@VendedorId)
               OR EXISTS (SELECT VarianteId,Cantidad FROM @Items EXCEPT
                          SELECT VarianteId,Cantidad FROM dbo.VentaPersonaDetalle WHERE VentaId=@Id)
               OR EXISTS (SELECT VarianteId,Cantidad FROM dbo.VentaPersonaDetalle WHERE VentaId=@Id EXCEPT
                          SELECT VarianteId,Cantidad FROM @Items)
                THROW 51122, 'El intento corresponde a otra venta.', 1;
            COMMIT;
            SELECT CAST(1 AS bit);
            RETURN;
        END
        EXEC sys.sp_set_session_context N'Motivo',N'Venta en persona';
        UPDATE v SET Stock=v.Stock-i.Cantidad
        FROM dbo.Variantes v JOIN @Items i ON i.VarianteId=v.VarianteId
        JOIN dbo.Productos p WITH(HOLDLOCK) ON p.ProductoId=v.ProductoId AND p.Activo=1
        WHERE v.Stock>=i.Cantidad;
        IF @@ROWCOUNT<>(SELECT COUNT(*) FROM @Items) THROW 50002, 'Stock insuficiente o producto inactivo.', 1;
        INSERT dbo.VentasPersona(MetodoPago,IntentoId,VendedorId) VALUES(@MetodoPago,@IntentoId,@VendedorId);
        SET @Id=SCOPE_IDENTITY();
        INSERT dbo.VentaPersonaDetalle(VentaId,VarianteId,Cantidad,PrecioUnitario)
        SELECT @Id,i.VarianteId,i.Cantidad,p.Precio
        FROM @Items i JOIN dbo.Variantes v ON v.VarianteId=i.VarianteId
        JOIN dbo.Productos p ON p.ProductoId=v.ProductoId;
        EXEC sys.sp_set_session_context N'Motivo',NULL;
        COMMIT;
        SELECT CAST(0 AS bit);
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        EXEC sys.sp_set_session_context N'Motivo',NULL;
        THROW;
    END CATCH
END
