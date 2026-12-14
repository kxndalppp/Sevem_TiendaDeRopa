CREATE TABLE dbo.Proveedores (
    ProveedorId int IDENTITY PRIMARY KEY,
    Nombre nvarchar(120) NOT NULL UNIQUE,
    Contacto nvarchar(200) NULL,
    Activo bit NOT NULL DEFAULT 1,
    CreadoEnUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE TABLE dbo.ComprasMercancia (
    CompraId int IDENTITY PRIMARY KEY,
    ProveedorId int NOT NULL REFERENCES dbo.Proveedores,
    Referencia nvarchar(80) NOT NULL,
    AdministradorId int NOT NULL REFERENCES dbo.Usuarios,
    RecibidaEnUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UNIQUE(ProveedorId,Referencia)
);
CREATE TABLE dbo.CompraMercanciaDetalle (
    CompraId int NOT NULL REFERENCES dbo.ComprasMercancia,
    VarianteId int NOT NULL REFERENCES dbo.Variantes,
    Cantidad int NOT NULL CHECK (Cantidad BETWEEN 1 AND 100000),
    CostoUnitario decimal(12,2) NOT NULL CHECK (CostoUnitario>=0),
    PRIMARY KEY(CompraId,VarianteId)
);
GO
CREATE TYPE dbo.LineasRecepcion AS TABLE (
    VarianteId int PRIMARY KEY, Cantidad int NOT NULL, CostoUnitario decimal(12,2) NOT NULL
);
GO
CREATE PROCEDURE dbo.sp_RecibirMercancia
    @ProveedorId int, @Referencia nvarchar(80), @AdministradorId int, @Lineas dbo.LineasRecepcion READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Id int, @Motivo nvarchar(50);
    IF NOT EXISTS (SELECT 1 FROM @Lineas) OR NULLIF(TRIM(@Referencia),'') IS NULL
        THROW 51110, 'Falta la referencia o el detalle de la compra.', 1;
    BEGIN TRY
        BEGIN TRAN;
        IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@AdministradorId AND Rol='Admin')
            THROW 51100, 'Administrador inválido.', 1;
        SELECT @Id=CompraId FROM dbo.ComprasMercancia WITH(UPDLOCK,HOLDLOCK)
            WHERE ProveedorId=@ProveedorId AND Referencia=@Referencia;
        IF @Id IS NOT NULL
        BEGIN
            IF EXISTS (SELECT VarianteId,Cantidad,CostoUnitario FROM @Lineas EXCEPT
                SELECT VarianteId,Cantidad,CostoUnitario FROM dbo.CompraMercanciaDetalle WHERE CompraId=@Id)
                OR EXISTS (SELECT VarianteId,Cantidad,CostoUnitario FROM dbo.CompraMercanciaDetalle WHERE CompraId=@Id
                EXCEPT SELECT VarianteId,Cantidad,CostoUnitario FROM @Lineas)
                THROW 51111, 'La referencia ya tiene otro detalle.', 1;
            COMMIT;
            SELECT @Id CompraId,CAST(1 AS bit) Repetida;
            RETURN;
        END
        IF NOT EXISTS (SELECT 1 FROM dbo.Proveedores WITH(HOLDLOCK) WHERE ProveedorId=@ProveedorId AND Activo=1)
            THROW 51112, 'Proveedor no disponible.', 1;
        DECLARE @Articulos TABLE(VarianteId int PRIMARY KEY,ProductoId int,Cantidad int,Costo decimal(12,2),Unica bit);
        INSERT @Articulos
        SELECT v.VarianteId,p.ProductoId,l.Cantidad,l.CostoUnitario,p.EsPiezaUnica
        FROM @Lineas l JOIN dbo.Variantes v WITH(UPDLOCK,HOLDLOCK) ON v.VarianteId=l.VarianteId
        JOIN dbo.Productos p WITH(UPDLOCK,HOLDLOCK) ON p.ProductoId=v.ProductoId AND p.Activo=1
        WHERE l.Cantidad BETWEEN 1 AND 100000 AND l.CostoUnitario>=0 AND v.Stock<=2147483647-l.Cantidad;
        IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Lineas)
            THROW 51113, 'Revisá las variantes y cantidades.', 1;
        IF EXISTS (SELECT ProductoId FROM @Articulos GROUP BY ProductoId HAVING MAX(Costo)<>MIN(Costo))
            THROW 51114, 'El costo de un producto debe coincidir entre variantes.', 1;
        IF EXISTS (
            SELECT 1 FROM @Articulos a WHERE Unica=1 AND
              (a.Cantidad<>1 OR (SELECT COUNT(*) FROM @Articulos b WHERE b.ProductoId=a.ProductoId)>1
               OR EXISTS (SELECT 1 FROM dbo.Variantes v WITH(UPDLOCK,HOLDLOCK) WHERE v.ProductoId=a.ProductoId AND v.Stock>0)
               OR EXISTS (SELECT 1 FROM dbo.PedidoDetalle d JOIN dbo.Pedidos p ON p.PedidoId=d.PedidoId
                   JOIN dbo.Variantes v ON v.VarianteId=d.VarianteId
                   WHERE v.ProductoId=a.ProductoId AND p.Estado IN ('Pendiente','EnRevision'))))
            THROW 51115, 'Pieza única con existencias o reserva pendiente.', 1;

        INSERT dbo.ComprasMercancia(ProveedorId,Referencia,AdministradorId)
        VALUES(@ProveedorId,@Referencia,@AdministradorId);
        SET @Id=SCOPE_IDENTITY();
        INSERT dbo.CompraMercanciaDetalle(CompraId,VarianteId,Cantidad,CostoUnitario)
        SELECT @Id,VarianteId,Cantidad,Costo FROM @Articulos;

        INSERT dbo.HistorialCostos(ProductoId,Anterior,Nuevo,AdministradorId)
        SELECT p.ProductoId,p.CostoAdquisicion,a.Costo,@AdministradorId
        FROM dbo.Productos p JOIN (SELECT DISTINCT ProductoId,Costo FROM @Articulos) a ON a.ProductoId=p.ProductoId
        WHERE p.CostoAdquisicion IS NULL OR p.CostoAdquisicion<>a.Costo;
        UPDATE p SET CostoAdquisicion=a.Costo
        FROM dbo.Productos p JOIN (SELECT DISTINCT ProductoId,Costo FROM @Articulos) a ON a.ProductoId=p.ProductoId;

        SET @Motivo=CONCAT(N'Compra de mercancía #',@Id);
        EXEC sys.sp_set_session_context N'Motivo',@Motivo;
        UPDATE v SET Stock=v.Stock+a.Cantidad FROM dbo.Variantes v JOIN @Articulos a ON a.VarianteId=v.VarianteId;
        EXEC sys.sp_set_session_context N'Motivo',NULL;
        COMMIT;
        SELECT @Id CompraId,CAST(0 AS bit) Repetida;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK;
        EXEC sys.sp_set_session_context N'Motivo',NULL;
        THROW;
    END CATCH
END
