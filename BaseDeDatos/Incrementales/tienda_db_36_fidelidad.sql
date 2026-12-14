-- El crédito se obtiene del historial de compras, sin duplicar el pago al marcar la entrega.
ALTER TABLE dbo.Cupones ADD EsCanje bit NOT NULL DEFAULT 0;
GO
CREATE TABLE dbo.CanjesCliente (
    CanjeId bigint IDENTITY PRIMARY KEY,
    UsuarioId int NOT NULL REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE,
    IntentoId uniqueidentifier NOT NULL,
    CuponId int NOT NULL UNIQUE REFERENCES dbo.Cupones(CuponId),
    Puntos int NOT NULL CHECK(Puntos>0),
    FechaUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UNIQUE(UsuarioId,IntentoId)
);
GO
CREATE FUNCTION dbo.fn_SaldoCliente(@UsuarioId int)
RETURNS TABLE AS RETURN (
    WITH compras AS (
        SELECT p.PedidoId,SUM(d.Cantidad*d.PrecioUnitario)-p.Descuento AS Neto
        FROM dbo.Pedidos p JOIN dbo.PedidoDetalle d ON p.PedidoId=d.PedidoId
        WHERE p.UsuarioId=@UsuarioId AND p.Estado IN ('Pagado','Entregado')
        GROUP BY p.PedidoId,p.Descuento
    ), saldo AS (
        SELECT CONVERT(bigint,FLOOR(COALESCE(SUM(Neto),0)/1000)) AS Ganados,
            COALESCE((SELECT SUM(CONVERT(bigint,Puntos)) FROM dbo.CanjesCliente WHERE UsuarioId=@UsuarioId),0) AS Canjeados
        FROM compras
    )
    SELECT Ganados,Canjeados,Ganados-Canjeados Disponibles FROM saldo
);
GO
CREATE PROCEDURE dbo.sp_CanjearPuntos @UsuarioId int,@IntentoId uniqueidentifier,@Premio int AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @Premio IS NULL OR @Premio NOT BETWEEN 1 AND 99999999 OR @IntentoId IS NULL
        THROW 50136,'Canje inválido.',1;
    BEGIN TRAN;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WITH(UPDLOCK,HOLDLOCK)
        WHERE UsuarioId=@UsuarioId AND Rol='Cliente' AND Suspendida=0)
        THROW 50136,'La cuenta no admite canjes.',1;
    DECLARE @cupon int;
    SELECT @cupon=CuponId FROM dbo.CanjesCliente WHERE UsuarioId=@UsuarioId AND IntentoId=@IntentoId;
    IF @cupon IS NULL
    BEGIN
        IF (SELECT Disponibles FROM dbo.fn_SaldoCliente(@UsuarioId))<100
            THROW 50137,'Se requieren 100 puntos disponibles.',1;
        DECLARE @codigo varchar(30)='SV-'+CONVERT(varchar(24),CRYPT_GEN_RANDOM(12),2);
        INSERT dbo.Cupones(Codigo,Tipo,Valor,LimiteUsos,Personalizado,DestinatarioId,EsCanje)
            VALUES(@codigo,'MontoFijo',@Premio,1,1,@UsuarioId,1);
        SET @cupon=SCOPE_IDENTITY();
        INSERT dbo.CanjesCliente(UsuarioId,IntentoId,CuponId,Puntos)
            VALUES(@UsuarioId,@IntentoId,@cupon,100);
    END
    COMMIT;
    SELECT Codigo FROM dbo.Cupones WHERE CuponId=@cupon;
END
GO
