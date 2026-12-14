-- NULL significa costo desconocido. Nunca se reconstruye con el precio de hoy.
ALTER TABLE dbo.Productos ADD CostoAdquisicion decimal(12,2) NULL
    CONSTRAINT CK_Productos_Costo CHECK (CostoAdquisicion >= 0);
ALTER TABLE dbo.PedidoDetalle ADD CostoUnitario decimal(12,2) NULL;
ALTER TABLE dbo.VentaPersonaDetalle ADD CostoUnitario decimal(12,2) NULL;

CREATE TABLE dbo.HistorialCostos (
    CambioId bigint IDENTITY PRIMARY KEY,
    ProductoId int NOT NULL REFERENCES dbo.Productos,
    Anterior decimal(12,2) NULL,
    Nuevo decimal(12,2) NOT NULL CHECK (Nuevo >= 0),
    AdministradorId int NOT NULL REFERENCES dbo.Usuarios,
    FechaUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_HistorialCostos_Producto ON dbo.HistorialCostos(ProductoId,CambioId DESC);
CREATE TABLE dbo.HistorialPrecios (
    CambioId bigint IDENTITY PRIMARY KEY,
    ProductoId int NOT NULL REFERENCES dbo.Productos,
    Anterior decimal(10,2) NOT NULL,
    Nuevo decimal(10,2) NOT NULL,
    FechaUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_HistorialPrecios_Producto ON dbo.HistorialPrecios(ProductoId,CambioId DESC);
GO
CREATE TRIGGER dbo.tr_Productos_Precio ON dbo.Productos AFTER UPDATE AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Precio)
        INSERT dbo.HistorialPrecios(ProductoId,Anterior,Nuevo)
        SELECT i.ProductoId,d.Precio,i.Precio
        FROM inserted i JOIN deleted d ON d.ProductoId=i.ProductoId
        WHERE d.Precio <> i.Precio;
END
GO
CREATE TRIGGER dbo.tr_PedidoDetalle_Costo ON dbo.PedidoDetalle AFTER INSERT AS
BEGIN
    SET NOCOUNT ON;
    UPDATE d SET CostoUnitario=p.CostoAdquisicion
    FROM dbo.PedidoDetalle d JOIN inserted i ON i.PedidoId=d.PedidoId AND i.VarianteId=d.VarianteId
    JOIN dbo.Variantes v ON v.VarianteId=i.VarianteId
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId;
END
GO
CREATE TRIGGER dbo.tr_VentaPersonaDetalle_Costo ON dbo.VentaPersonaDetalle AFTER INSERT AS
BEGIN
    SET NOCOUNT ON;
    UPDATE d SET CostoUnitario=p.CostoAdquisicion
    FROM dbo.VentaPersonaDetalle d JOIN inserted i ON i.VentaId=d.VentaId AND i.VarianteId=d.VarianteId
    JOIN dbo.Variantes v ON v.VarianteId=i.VarianteId
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId;
END
GO
CREATE PROCEDURE dbo.sp_RegistrarCosto
    @ProductoId int, @Costo decimal(12,2), @AdministradorId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@AdministradorId AND Rol='Admin')
        THROW 51100, 'Administrador inválido.', 1;
    DECLARE @Anterior decimal(12,2);
    SELECT @Anterior=CostoAdquisicion FROM dbo.Productos WITH (UPDLOCK,HOLDLOCK) WHERE ProductoId=@ProductoId;
    IF @@ROWCOUNT=0 THROW 51101, 'Producto inexistente.', 1;
    IF @Anterior IS NULL OR @Anterior<>@Costo
    BEGIN
        UPDATE dbo.Productos SET CostoAdquisicion=@Costo WHERE ProductoId=@ProductoId;
        INSERT dbo.HistorialCostos(ProductoId,Anterior,Nuevo,AdministradorId)
        VALUES (@ProductoId,@Anterior,@Costo,@AdministradorId);
    END
    COMMIT;
END
GO
-- Prorratear el descuento antes de filtrar por marca. La diferencia de acumulados
-- redondeados conserva los centavos sin cargar un residuo a la última prenda.
CREATE FUNCTION dbo.fn_VentasPrendas(@DesdeUtc datetime2, @FinUtc datetime2)
RETURNS TABLE AS RETURN (
    WITH WebBase AS (
        SELECT p.PedidoId, COALESCE(p.PagadoEn,p.CreadoEn) Instante, p.Descuento,
               d.VarianteId,d.Cantidad,d.CostoUnitario,
               CONVERT(decimal(18,2),d.Cantidad*d.PrecioUnitario) Bruto
        FROM dbo.Pedidos p JOIN dbo.PedidoDetalle d ON d.PedidoId=p.PedidoId
        WHERE p.Estado IN ('Pagado','Entregado')
          AND COALESCE(p.PagadoEn,p.CreadoEn)>=@DesdeUtc AND COALESCE(p.PagadoEn,p.CreadoEn)<@FinUtc
    ), Acumulados AS (
        SELECT *, CAST(SUM(Bruto) OVER (PARTITION BY PedidoId) AS decimal(18,2)) Subtotal,
               CAST(SUM(Bruto) OVER (PARTITION BY PedidoId ORDER BY VarianteId ROWS UNBOUNDED PRECEDING) AS decimal(18,2)) Acumulado
        FROM WebBase
    ), Ventas AS (
        SELECT 'Web' Tipo, PedidoId DocumentoId, Instante, VarianteId, Cantidad, CostoUnitario,
            CONVERT(decimal(18,2), Bruto - ROUND(Descuento*Acumulado/NULLIF(Subtotal,0),2)
                + ROUND(Descuento*(Acumulado-Bruto)/NULLIF(Subtotal,0),2)) Importe
        FROM Acumulados
        UNION ALL
        SELECT 'Persona',vp.VentaId,vp.Fecha,d.VarianteId,d.Cantidad,d.CostoUnitario,
               CONVERT(decimal(18,2),d.Cantidad*d.PrecioUnitario)
        FROM dbo.VentasPersona vp JOIN dbo.VentaPersonaDetalle d ON d.VentaId=vp.VentaId
        WHERE vp.Fecha>=@DesdeUtc AND vp.Fecha<@FinUtc
    )
    SELECT l.Tipo,l.DocumentoId,DATEADD(hour,-6,l.Instante) Fecha,p.ProductoId,p.Nombre Producto,
           m.MarcaId,m.Nombre Marca,p.CategoriaId,c.Nombre Categoria,v.Talla,
           l.Cantidad,l.Importe,l.CostoUnitario*l.Cantidad Costo
    FROM Ventas l JOIN dbo.Variantes v ON v.VarianteId=l.VarianteId
    JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
    JOIN dbo.Marcas m ON m.MarcaId=p.MarcaId JOIN dbo.Categorias c ON c.CategoriaId=p.CategoriaId
);
