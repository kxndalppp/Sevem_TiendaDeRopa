-- Tienda Sevem + rag3sh!t (SQL Server). Fechas en UTC.
CREATE DATABASE TiendaRopa;
GO
USE TiendaRopa;
GO

CREATE TABLE dbo.Marcas (
    MarcaId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(50) NOT NULL UNIQUE
);
CREATE TABLE dbo.Categorias (
    CategoriaId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(50) NOT NULL UNIQUE
);
-- La cuenta es opcional para comprar; el panel usa el rol Admin
CREATE TABLE dbo.Usuarios (
    UsuarioId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL,
    Correo NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(300) NOT NULL,
    Rol VARCHAR(10) NOT NULL DEFAULT 'Cliente' CHECK (Rol IN ('Cliente','Admin'))
);
CREATE TABLE dbo.Productos (
    ProductoId INT IDENTITY PRIMARY KEY,
    MarcaId INT NOT NULL REFERENCES dbo.Marcas,
    CategoriaId INT NOT NULL REFERENCES dbo.Categorias,
    Nombre NVARCHAR(120) NOT NULL,
    Descripcion NVARCHAR(1000) NULL,
    Precio DECIMAL(10,2) NOT NULL CHECK (Precio > 0),
    Activo BIT NOT NULL DEFAULT 1
);
CREATE TABLE dbo.ProductoImagenes (
    ImagenId INT IDENTITY PRIMARY KEY,
    ProductoId INT NOT NULL REFERENCES dbo.Productos,
    Url NVARCHAR(400) NOT NULL,
    Orden INT NOT NULL DEFAULT 0
);
-- Pieza única = una sola variante con Stock 1
CREATE TABLE dbo.Variantes (
    VarianteId INT IDENTITY PRIMARY KEY,
    ProductoId INT NOT NULL REFERENCES dbo.Productos,
    Talla NVARCHAR(10) NOT NULL,
    Color NVARCHAR(30) NOT NULL,
    Stock INT NOT NULL CHECK (Stock >= 0),
    UNIQUE (ProductoId, Talla, Color)
);
CREATE TABLE dbo.Pedidos (
    PedidoId INT IDENTITY PRIMARY KEY,
    Codigo UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID() UNIQUE, -- enlace del invitado
    UsuarioId INT NULL REFERENCES dbo.Usuarios,
    NombreCliente NVARCHAR(100) NOT NULL,
    Telefono VARCHAR(20) NOT NULL,
    Correo NVARCHAR(150) NULL,
    MetodoEntrega VARCHAR(10) NOT NULL CHECK (MetodoEntrega IN ('Correos','UberFlash')),
    Direccion NVARCHAR(400) NOT NULL,
    CostoEnvio DECIMAL(10,2) NOT NULL DEFAULT 0,
    Estado VARCHAR(12) NOT NULL DEFAULT 'Pendiente'
        CHECK (Estado IN ('Pendiente','EnRevision','Pagado','Entregado','Cancelado')),
    CreadoEn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    VenceEn DATETIME2 NOT NULL DEFAULT DATEADD(MINUTE, 30, SYSUTCDATETIME())
);
CREATE TABLE dbo.PedidoDetalle (
    PedidoId INT NOT NULL REFERENCES dbo.Pedidos,
    VarianteId INT NOT NULL REFERENCES dbo.Variantes,
    Cantidad INT NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (PedidoId, VarianteId)
);
CREATE TABLE dbo.Comprobantes (
    ComprobanteId INT IDENTITY PRIMARY KEY,
    PedidoId INT NOT NULL REFERENCES dbo.Pedidos,
    Referencia VARCHAR(50) NOT NULL UNIQUE, -- evita reutilizar un SINPE
    ImagenUrl NVARCHAR(400) NOT NULL,
    SubidoEn DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    AprobadoPor INT NULL REFERENCES dbo.Usuarios
);
CREATE TYPE dbo.ItemsPedido AS TABLE (
    VarianteId INT PRIMARY KEY,
    Cantidad INT NOT NULL CHECK (Cantidad > 0)
);
INSERT INTO dbo.Marcas (Nombre) VALUES (N'Sevem'), (N'rag3sh!t');
GO

CREATE PROCEDURE dbo.sp_LiberarPedidosVencidos AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @vencidos TABLE (PedidoId INT PRIMARY KEY);
    BEGIN TRAN;
    UPDATE dbo.Pedidos SET Estado = 'Cancelado'
    OUTPUT inserted.PedidoId INTO @vencidos
    WHERE Estado = 'Pendiente' AND VenceEn < SYSUTCDATETIME();

    UPDATE v SET Stock = v.Stock + d.Cantidad
    FROM dbo.Variantes v
    JOIN (SELECT VarianteId, SUM(Cantidad) AS Cantidad
          FROM dbo.PedidoDetalle
          WHERE PedidoId IN (SELECT PedidoId FROM @vencidos)
          GROUP BY VarianteId) d ON d.VarianteId = v.VarianteId;
    COMMIT;
END
GO

CREATE PROCEDURE dbo.sp_CrearPedido
    @UsuarioId INT = NULL,
    @NombreCliente NVARCHAR(100),
    @Telefono VARCHAR(20),
    @Correo NVARCHAR(150) = NULL,
    @MetodoEntrega VARCHAR(10),
    @Direccion NVARCHAR(400),
    @CostoEnvio DECIMAL(10,2),
    @Items dbo.ItemsPedido READONLY
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    EXEC dbo.sp_LiberarPedidosVencidos;
    IF NOT EXISTS (SELECT 1 FROM @Items) THROW 50001, 'El pedido no tiene prendas.', 1;

    BEGIN TRAN;
    UPDATE v SET Stock = v.Stock - i.Cantidad
    FROM dbo.Variantes v
    JOIN @Items i ON i.VarianteId = v.VarianteId
    JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1
    WHERE v.Stock >= i.Cantidad;

    IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
        THROW 50002, 'Alguna prenda ya no está disponible.', 1;

    INSERT INTO dbo.Pedidos (UsuarioId, NombreCliente, Telefono, Correo, MetodoEntrega, Direccion, CostoEnvio)
    VALUES (@UsuarioId, @NombreCliente, @Telefono, @Correo, @MetodoEntrega, @Direccion, @CostoEnvio);
    DECLARE @PedidoId INT = SCOPE_IDENTITY();

    INSERT INTO dbo.PedidoDetalle (PedidoId, VarianteId, Cantidad, PrecioUnitario)
    SELECT @PedidoId, i.VarianteId, i.Cantidad, p.Precio
    FROM @Items i
    JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
    JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
    COMMIT;

    SELECT PedidoId, Codigo, VenceEn FROM dbo.Pedidos WHERE PedidoId = @PedidoId;
END
GO

CREATE PROCEDURE dbo.sp_RegistrarComprobante
    @Codigo UNIQUEIDENTIFIER, @Referencia VARCHAR(50), @ImagenUrl NVARCHAR(400)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRAN;
    UPDATE dbo.Pedidos SET Estado = 'EnRevision'
    WHERE Codigo = @Codigo AND Estado = 'Pendiente' AND VenceEn >= SYSUTCDATETIME();
    IF @@ROWCOUNT = 0 THROW 50003, 'El pedido venció o no admite comprobante.', 1;

    INSERT INTO dbo.Comprobantes (PedidoId, Referencia, ImagenUrl)
    SELECT PedidoId, @Referencia, @ImagenUrl FROM dbo.Pedidos WHERE Codigo = @Codigo;
    COMMIT;
END
GO
