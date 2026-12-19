-- Ejecutar una sola vez, después de tienda_db_09_gestion_clientes.sql
USE TiendaRopa;
GO

CREATE INDEX IX_VentasPersona_Fecha ON dbo.VentasPersona (Fecha, MetodoPago);
GO
CREATE TABLE dbo.CierresCaja (
	CierreId INT IDENTITY PRIMARY KEY,
	FechaCaja DATE NOT NULL UNIQUE,
	DesdeUtc DATETIME2 NOT NULL,
	HastaUtc DATETIME2 NOT NULL,
	VentasEfectivo INT NOT NULL,
	VentasSinpe INT NOT NULL,
	EfectivoEsperado DECIMAL(12,2) NOT NULL,
	SinpeEsperado DECIMAL(12,2) NOT NULL,
	EfectivoContado DECIMAL(12,2) NOT NULL CHECK (EfectivoContado >= 0),
	SinpeContado DECIMAL(12,2) NOT NULL CHECK (SinpeContado >= 0),
	CerradoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	CHECK (DesdeUtc < HastaUtc)
);
GO
CREATE TRIGGER dbo.trg_VentasPersona_CajaCerrada ON dbo.VentasPersona AFTER INSERT AS
BEGIN
	SET NOCOUNT ON;
	IF EXISTS (
		SELECT 1
		FROM inserted venta
		JOIN dbo.CierresCaja cierre
		  ON venta.Fecha >= cierre.DesdeUtc AND venta.Fecha < cierre.HastaUtc)
		THROW 50013, 'La caja de esta fecha ya fue cerrada.', 1;
END
GO
CREATE PROCEDURE dbo.sp_CerrarCajaDia
	@FechaCaja DATE,
	@DesdeUtc DATETIME2,
	@HastaUtc DATETIME2,
	@EfectivoContado DECIMAL(12,2),
	@SinpeContado DECIMAL(12,2)
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
	SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

	BEGIN TRAN;
	IF EXISTS (SELECT 1 FROM dbo.CierresCaja WITH (UPDLOCK, HOLDLOCK) WHERE FechaCaja = @FechaCaja)
		THROW 50012, 'La caja de esta fecha ya fue cerrada.', 1;

	INSERT INTO dbo.CierresCaja (
		FechaCaja, DesdeUtc, HastaUtc, VentasEfectivo, VentasSinpe,
		EfectivoEsperado, SinpeEsperado, EfectivoContado, SinpeContado)
	SELECT @FechaCaja, @DesdeUtc, @HastaUtc,
		   COALESCE(SUM(CASE WHEN MetodoPago = 'Efectivo' THEN 1 ELSE 0 END), 0),
		   COALESCE(SUM(CASE WHEN MetodoPago = 'SINPE' THEN 1 ELSE 0 END), 0),
		   COALESCE(SUM(CASE WHEN MetodoPago = 'Efectivo' THEN detalle.Total ELSE 0 END), 0),
		   COALESCE(SUM(CASE WHEN MetodoPago = 'SINPE' THEN detalle.Total ELSE 0 END), 0),
		   @EfectivoContado, @SinpeContado
	FROM dbo.VentasPersona vp WITH (UPDLOCK, HOLDLOCK, INDEX(IX_VentasPersona_Fecha))
	CROSS APPLY (
		SELECT SUM(Cantidad * PrecioUnitario) AS Total
		FROM dbo.VentaPersonaDetalle
		WHERE VentaId = vp.VentaId
	) detalle
	WHERE vp.Fecha >= @DesdeUtc AND vp.Fecha < @HastaUtc;

	COMMIT;
	SELECT FechaCaja, VentasEfectivo, VentasSinpe, EfectivoEsperado, SinpeEsperado,
		   EfectivoContado, SinpeContado, CerradoEnUtc
	FROM dbo.CierresCaja WHERE FechaCaja = @FechaCaja;
END
GO
CREATE TABLE dbo.Cupones (
	CuponId INT IDENTITY PRIMARY KEY,
	Codigo VARCHAR(30) NOT NULL UNIQUE,
	Tipo VARCHAR(12) NOT NULL CHECK (Tipo IN ('Porcentaje', 'MontoFijo')),
	Valor DECIMAL(10,2) NOT NULL CHECK (Valor > 0),
	Activo BIT NOT NULL DEFAULT 1,
	CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	CHECK (Tipo <> 'Porcentaje' OR Valor <= 100)
);
GO
ALTER TABLE dbo.Pedidos ADD
	CuponId INT NULL REFERENCES dbo.Cupones(CuponId),
	Descuento DECIMAL(10,2) NOT NULL CONSTRAINT DF_Pedidos_Descuento DEFAULT 0
		CHECK (Descuento >= 0);
GO
ALTER PROCEDURE dbo.sp_CrearPedido
	@UsuarioId INT = NULL,
	@NombreCliente NVARCHAR(100),
	@Telefono VARCHAR(20),
	@Correo NVARCHAR(150) = NULL,
	@MetodoEntrega VARCHAR(10),
	@Direccion NVARCHAR(400),
	@ZonaId INT,
	@Items dbo.ItemsPedido READONLY,
	@CodigoCupon VARCHAR(30) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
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

	DECLARE @CuponId INT = NULL, @TipoCupon VARCHAR(12), @ValorCupon DECIMAL(10,2),
			@Subtotal DECIMAL(12,2), @Descuento DECIMAL(10,2) = 0;

	BEGIN TRAN;
	EXEC sys.sp_set_session_context N'Motivo', N'Pedido web';
	UPDATE v SET Stock = v.Stock - i.Cantidad
	FROM dbo.Variantes v
	JOIN @Items i ON i.VarianteId = v.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId AND p.Activo = 1
	WHERE v.Stock >= i.Cantidad;
	IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
		THROW 50002, 'Alguna prenda ya no está disponible.', 1;

	SELECT @Subtotal = SUM(i.Cantidad * p.Precio)
	FROM @Items i
	JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;

	IF NULLIF(LTRIM(RTRIM(@CodigoCupon)), '') IS NOT NULL
	BEGIN
		SELECT @CuponId = CuponId, @TipoCupon = Tipo, @ValorCupon = Valor
		FROM dbo.Cupones WITH (UPDLOCK, HOLDLOCK)
		WHERE Codigo = UPPER(LTRIM(RTRIM(@CodigoCupon))) AND Activo = 1;
		IF @CuponId IS NULL THROW 50010, 'El cupón no existe o está inactivo.', 1;

		SET @Descuento = CASE WHEN @TipoCupon = 'Porcentaje'
			THEN ROUND(@Subtotal * @ValorCupon / 100, 2)
			ELSE @ValorCupon END;
		IF @Descuento > @Subtotal SET @Descuento = @Subtotal;
	END;

	INSERT INTO dbo.Pedidos (
		UsuarioId, NombreCliente, Telefono, Correo, MetodoEntrega, Direccion,
		CostoEnvio, ZonaId, CuponId, Descuento)
	VALUES (
		@UsuarioId, @NombreCliente, @Telefono, @Correo, @MetodoEntrega, @Direccion,
		@Envio, @ZonaGuardada, @CuponId, @Descuento);
	DECLARE @Id INT = SCOPE_IDENTITY();
	INSERT INTO dbo.PedidoDetalle (PedidoId, VarianteId, Cantidad, PrecioUnitario)
	SELECT @Id, i.VarianteId, i.Cantidad, p.Precio
	FROM @Items i
	JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
	EXEC sys.sp_set_session_context N'Motivo', NULL;
	COMMIT;

	SELECT PedidoId, Codigo, VenceEn, Descuento FROM dbo.Pedidos WHERE PedidoId = @Id;
END
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
ALTER PROCEDURE dbo.sp_AprobarPago @PedidoId INT, @AdminId INT AS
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
