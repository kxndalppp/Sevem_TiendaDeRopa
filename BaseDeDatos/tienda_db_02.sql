-- Ejecutar una sola vez, después de tienda_db.sql
USE TiendaRopa;
GO
CREATE TABLE dbo.ZonasEnvio (
    ZonaId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(40) NOT NULL UNIQUE,
    Tarifa DECIMAL(10,2) NULL CHECK (Tarifa >= 0) -- se define desde el panel
);
INSERT INTO dbo.ZonasEnvio (Nombre) VALUES (N'GAM'), (N'Fuera de la GAM');

ALTER TABLE dbo.Pedidos ADD
    ZonaId INT NULL REFERENCES dbo.ZonasEnvio,
    NumeroGuia VARCHAR(50) NULL,
    EnviadoEn DATETIME2 NULL,
    EntregadoEn DATETIME2 NULL;

CREATE TABLE dbo.VentasPersona (
    VentaId INT IDENTITY PRIMARY KEY,
    MetodoPago VARCHAR(10) NOT NULL CHECK (MetodoPago IN ('Efectivo','SINPE')),
    Fecha DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE TABLE dbo.VentaPersonaDetalle (
    VentaId INT NOT NULL REFERENCES dbo.VentasPersona,
    VarianteId INT NOT NULL REFERENCES dbo.Variantes,
    Cantidad INT NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (VentaId, VarianteId)
);
CREATE TABLE dbo.MovimientosInventario (
    MovimientoId INT IDENTITY PRIMARY KEY,
    VarianteId INT NOT NULL REFERENCES dbo.Variantes,
    Cambio INT NOT NULL,
    StockResultante INT NOT NULL,
    Motivo NVARCHAR(50) NOT NULL,
    Fecha DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
-- Historial automático de todo cambio de stock
CREATE TRIGGER dbo.trg_Variantes_Stock ON dbo.Variantes AFTER INSERT, UPDATE AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.MovimientosInventario (VarianteId, Cambio, StockResultante, Motivo)
    SELECT i.VarianteId, i.Stock - ISNULL(d.Stock, 0), i.Stock,
           ISNULL(CAST(SESSION_CONTEXT(N'Motivo') AS NVARCHAR(50)), N'Ajuste manual')
    FROM inserted i LEFT JOIN deleted d ON d.VarianteId = i.VarianteId
    WHERE i.Stock <> ISNULL(d.Stock, 0);
END
GO
ALTER PROCEDURE dbo.sp_LiberarPedidosVencidos AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @v TABLE (PedidoId INT PRIMARY KEY);
    BEGIN TRAN;
    UPDATE dbo.Pedidos SET Estado = 'Cancelado' OUTPUT inserted.PedidoId INTO @v
    WHERE Estado = 'Pendiente' AND VenceEn < SYSUTCDATETIME();
    EXEC sys.sp_set_session_context N'Motivo', N'Apartado vencido';
    UPDATE v SET Stock = v.Stock + d.Cantidad
    FROM dbo.Variantes v
    JOIN (SELECT VarianteId, SUM(Cantidad) AS Cantidad FROM dbo.PedidoDetalle
          WHERE PedidoId IN (SELECT PedidoId FROM @v) GROUP BY VarianteId) d
      ON d.VarianteId = v.VarianteId;
    EXEC sys.sp_set_session_context N'Motivo', NULL;
    COMMIT;
END
GO
ALTER PROCEDURE dbo.sp_CrearPedido
    @UsuarioId INT = NULL, @NombreCliente NVARCHAR(100), @Telefono VARCHAR(20),
    @Correo NVARCHAR(150) = NULL, @MetodoEntrega VARCHAR(10),
    @Direccion NVARCHAR(400), @ZonaId INT, @Items dbo.ItemsPedido READONLY
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    EXEC dbo.sp_LiberarPedidosVencidos;
    IF NOT EXISTS (SELECT 1 FROM @Items) THROW 50001, 'El pedido no tiene prendas.', 1;

    DECLARE @Envio DECIMAL(10,2), @ZonaGuardada INT = NULLIF(@ZonaId, 0);
    IF @MetodoEntrega = 'Correos'
    BEGIN
        SELECT @Envio = Tarifa FROM dbo.ZonasEnvio WHERE ZonaId = @ZonaGuardada;
        IF @Envio IS NULL THROW 50004, 'La zona no tiene tarifa definida.', 1;
    END
    ELSE IF @MetodoEntrega = 'UberFlash'
    BEGIN
        SET @Envio = 0;
        SET @ZonaGuardada = NULL;
    END
    ELSE
        THROW 50009, 'El método de entrega no es válido.', 1;

    BEGIN TRAN;
    EXEC sys.sp_set_session_context N'Motivo', N'Pedido web';
    UPDATE v SET Stock = v.Stock - i.Cantidad
    FROM dbo.Variantes v
    JOIN @Items i ON i.VarianteId = v.VarianteId
    JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1
    WHERE v.Stock >= i.Cantidad;
    IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
        THROW 50002, 'Alguna prenda ya no está disponible.', 1;

    INSERT INTO dbo.Pedidos (UsuarioId, NombreCliente, Telefono, Correo, MetodoEntrega, Direccion, CostoEnvio, ZonaId)
    VALUES (@UsuarioId, @NombreCliente, @Telefono, @Correo, @MetodoEntrega, @Direccion, @Envio, @ZonaGuardada);
    DECLARE @Id INT = SCOPE_IDENTITY();
    INSERT INTO dbo.PedidoDetalle (PedidoId, VarianteId, Cantidad, PrecioUnitario)
    SELECT @Id, i.VarianteId, i.Cantidad, p.Precio
    FROM @Items i
    JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
    JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
    EXEC sys.sp_set_session_context N'Motivo', NULL;
    COMMIT;
    SELECT PedidoId, Codigo, VenceEn FROM dbo.Pedidos WHERE PedidoId = @Id;
END
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.sp_AprobarPago @PedidoId INT, @AdminId INT AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRAN;
    UPDATE dbo.Pedidos SET Estado = 'Pagado'
    WHERE PedidoId = @PedidoId
      AND (Estado = 'EnRevision' OR (Estado = 'Pendiente' AND VenceEn >= SYSUTCDATETIME()));
    IF @@ROWCOUNT = 0 THROW 50005, 'El pedido venció o ya no está pendiente de pago.', 1;
    UPDATE dbo.Comprobantes SET AprobadoPor = @AdminId WHERE PedidoId = @PedidoId;
    COMMIT;
END
GO
-- Sirve también para rechazar un comprobante
CREATE PROCEDURE dbo.sp_CancelarPedido @PedidoId INT AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRAN;
    UPDATE dbo.Pedidos SET Estado = 'Cancelado'
    WHERE PedidoId = @PedidoId AND Estado IN ('Pendiente','EnRevision');
    IF @@ROWCOUNT = 0 THROW 50006, 'El pedido no se puede cancelar.', 1;
    EXEC sys.sp_set_session_context N'Motivo', N'Pedido cancelado';
    UPDATE v SET Stock = v.Stock + d.Cantidad
    FROM dbo.Variantes v
    JOIN dbo.PedidoDetalle d ON d.VarianteId = v.VarianteId AND d.PedidoId = @PedidoId;
    EXEC sys.sp_set_session_context N'Motivo', NULL;
    COMMIT;
END
GO
CREATE PROCEDURE dbo.sp_RegistrarEnvio @PedidoId INT, @NumeroGuia VARCHAR(50) AS
BEGIN
    UPDATE dbo.Pedidos SET NumeroGuia = @NumeroGuia, EnviadoEn = SYSUTCDATETIME()
    WHERE PedidoId = @PedidoId AND Estado = 'Pagado' AND EnviadoEn IS NULL
      AND NULLIF(LTRIM(RTRIM(@NumeroGuia)), '') IS NOT NULL;
    IF @@ROWCOUNT = 0 THROW 50007, 'La guía no es válida o el pedido no está pendiente de envío.', 1;
END
GO
CREATE PROCEDURE dbo.sp_MarcarEntregado @PedidoId INT AS
BEGIN
    UPDATE dbo.Pedidos SET Estado = 'Entregado', EntregadoEn = SYSUTCDATETIME()
    WHERE PedidoId = @PedidoId AND Estado = 'Pagado' AND EnviadoEn IS NOT NULL;
    IF @@ROWCOUNT = 0 THROW 50008, 'Solo se marcan entregados pedidos ya enviados.', 1;
END
GO
CREATE PROCEDURE dbo.sp_VentaPersona @MetodoPago VARCHAR(10), @Items dbo.ItemsPedido READONLY AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    EXEC dbo.sp_LiberarPedidosVencidos;
    IF NOT EXISTS (SELECT 1 FROM @Items) THROW 50001, 'La venta no tiene prendas.', 1;
    BEGIN TRAN;
    EXEC sys.sp_set_session_context N'Motivo', N'Venta en persona';
    UPDATE v SET Stock = v.Stock - i.Cantidad
    FROM dbo.Variantes v JOIN @Items i ON i.VarianteId = v.VarianteId
    WHERE v.Stock >= i.Cantidad;
    IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
        THROW 50002, 'No hay stock suficiente.', 1;
    INSERT INTO dbo.VentasPersona (MetodoPago) VALUES (@MetodoPago);
    DECLARE @Id INT = SCOPE_IDENTITY();
    INSERT INTO dbo.VentaPersonaDetalle (VentaId, VarianteId, Cantidad, PrecioUnitario)
    SELECT @Id, i.VarianteId, i.Cantidad, p.Precio
    FROM @Items i
    JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
    JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
    EXEC sys.sp_set_session_context N'Motivo', NULL;
    COMMIT;
END
GO
