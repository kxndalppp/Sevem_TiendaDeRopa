CREATE TABLE dbo.AvisosPedido (
    PedidoId int NOT NULL REFERENCES dbo.Pedidos(PedidoId) ON DELETE CASCADE,
    Tipo varchar(12) NOT NULL CHECK (Tipo IN ('Reserva','Vencimiento','Pago','Envio')),
    Intentos tinyint NOT NULL,
    DisponibleDesde datetime2 NOT NULL,
    EnviadoEn datetime2 NULL,
    PRIMARY KEY (PedidoId,Tipo)
);
GO
-- La transacción sólo cubre la toma del aviso. SMTP ocurre fuera del bloqueo.
CREATE PROCEDURE dbo.sp_TomarAvisoPedido @Desde datetime2 AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    DECLARE @bloqueo int;
    EXEC @bloqueo=sys.sp_getapplock @Resource='AvisosPedido', @LockMode='Exclusive',
        @LockOwner='Transaction', @LockTimeout=5000;
    IF @bloqueo<0 THROW 50133,'No se pudo reservar el aviso.',1;

    DECLARE @ahora datetime2=SYSUTCDATETIME(), @id int, @tipo varchar(12),
        @correo nvarchar(150), @vence datetime2, @guia varchar(50), @intentos int;
    SELECT TOP (1) @id=p.PedidoId,@tipo=e.Tipo,@correo=TRIM(p.Correo),
        @vence=p.VenceEn,@guia=p.NumeroGuia,@intentos=ISNULL(a.Intentos,0)+1
    FROM dbo.Pedidos p
    CROSS APPLY (VALUES
        ('Reserva',CASE WHEN p.Estado='Pendiente' AND p.VenceEn>DATEADD(minute,10,@ahora) THEN p.CreadoEn END),
        ('Vencimiento',CASE WHEN p.Estado='Pendiente' AND p.VenceEn>@ahora THEN DATEADD(minute,-10,p.VenceEn) END),
        ('Pago',CASE WHEN p.Estado IN ('Pagado','Entregado') THEN p.PagadoEn END),
        ('Envio',CASE WHEN p.Estado='Pagado' THEN p.EnviadoEn END)
    ) e(Tipo,Fecha)
    LEFT JOIN dbo.AvisosPedido a ON a.PedidoId=p.PedidoId AND a.Tipo=e.Tipo
    WHERE p.CreadoEn>=@Desde AND NULLIF(TRIM(p.Correo),'') IS NOT NULL
        AND e.Fecha BETWEEN DATEADD(day,-1,@ahora) AND @ahora
        AND a.EnviadoEn IS NULL AND (a.Intentos IS NULL OR (a.Intentos<3 AND a.DisponibleDesde<=@ahora))
    ORDER BY e.Fecha,p.PedidoId,e.Tipo;

    IF @id IS NOT NULL
    BEGIN
        IF @intentos=1
            INSERT dbo.AvisosPedido(PedidoId,Tipo,Intentos,DisponibleDesde)
            VALUES(@id,@tipo,1,DATEADD(minute,3,@ahora));
        ELSE
            UPDATE dbo.AvisosPedido SET Intentos=@intentos,DisponibleDesde=DATEADD(minute,3,@ahora)
            WHERE PedidoId=@id AND Tipo=@tipo;
    END
    COMMIT;
    SELECT @id PedidoId,@tipo Tipo,@correo Correo,@vence VenceEn,@guia Guia,@intentos Intentos WHERE @id IS NOT NULL;
END
GO
