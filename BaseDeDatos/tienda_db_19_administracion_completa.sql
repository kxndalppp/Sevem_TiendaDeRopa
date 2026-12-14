-- Ejecutar una sola vez después de tienda_db_18_catalogo_avanzado.sql.
USE TiendaRopa;
GO

IF COL_LENGTH(N'dbo.Usuarios', N'Suspendida') IS NULL
	ALTER TABLE dbo.Usuarios ADD Suspendida BIT NOT NULL CONSTRAINT DF_Usuarios_Suspendida DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.Variantes', N'StockMinimo') IS NULL
	ALTER TABLE dbo.Variantes ADD StockMinimo INT NOT NULL CONSTRAINT DF_Variantes_StockMinimo DEFAULT(2);
GO
IF COL_LENGTH(N'dbo.CalificacionesProducto', N'EstadoModeracion') IS NULL
	ALTER TABLE dbo.CalificacionesProducto ADD EstadoModeracion VARCHAR(12) NOT NULL CONSTRAINT DF_Calificaciones_EstadoModeracion DEFAULT('Aprobada');
GO

IF OBJECT_ID(N'dbo.BannersInicio', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.BannersInicio (
		BannerId INT IDENTITY PRIMARY KEY,
		Titulo NVARCHAR(120) NOT NULL,
		Enlace NVARCHAR(400) NULL,
		ImagenBlobName NVARCHAR(50) NOT NULL,
		Orden INT NOT NULL DEFAULT 0,
		Activo BIT NOT NULL DEFAULT 1,
		CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
	);
END;
GO

IF OBJECT_ID(N'dbo.Colecciones', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Colecciones (
		ColeccionId INT IDENTITY PRIMARY KEY,
		Nombre NVARCHAR(100) NOT NULL UNIQUE,
		Descripcion NVARCHAR(500) NULL,
		ImagenBlobName NVARCHAR(50) NULL,
		Activa BIT NOT NULL DEFAULT 1,
		Destacada BIT NOT NULL DEFAULT 0,
		Orden INT NOT NULL DEFAULT 0,
		CreadaEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
	);
	CREATE TABLE dbo.ProductosColeccion (
		ColeccionId INT NOT NULL REFERENCES dbo.Colecciones(ColeccionId),
		ProductoId INT NOT NULL REFERENCES dbo.Productos(ProductoId),
		Orden INT NOT NULL DEFAULT 0,
		CONSTRAINT PK_ProductosColeccion PRIMARY KEY(ColeccionId, ProductoId)
	);
END;
GO

IF OBJECT_ID(N'dbo.SeleccionInicio', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.SeleccionInicio (
		SeleccionId INT IDENTITY PRIMARY KEY,
		Tipo VARCHAR(12) NOT NULL CHECK (Tipo IN ('Producto','Categoria','Coleccion')),
		ReferenciaId INT NOT NULL,
		Orden INT NOT NULL DEFAULT 0,
		Activa BIT NOT NULL DEFAULT 1,
		CreadaEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
		CONSTRAINT UX_SeleccionInicio UNIQUE(Tipo, ReferenciaId)
	);
END;
GO

IF OBJECT_ID(N'dbo.MovimientosCaja', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.MovimientosCaja (
		MovimientoCajaId BIGINT IDENTITY PRIMARY KEY,
		FechaCaja DATE NOT NULL,
		Tipo VARCHAR(8) NOT NULL CHECK (Tipo IN ('Ingreso','Egreso')),
		Descripcion NVARCHAR(200) NOT NULL,
		Monto DECIMAL(12,2) NOT NULL CHECK (Monto > 0),
		CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
	);
	CREATE INDEX IX_MovimientosCaja_Fecha ON dbo.MovimientosCaja(FechaCaja, Tipo);
END;
GO

IF COL_LENGTH(N'dbo.CierresCaja', N'FondoInicial') IS NULL
	ALTER TABLE dbo.CierresCaja ADD FondoInicial DECIMAL(12,2) NOT NULL CONSTRAINT DF_CierresCaja_FondoInicial DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.CierresCaja', N'IngresosExtra') IS NULL
	ALTER TABLE dbo.CierresCaja ADD IngresosExtra DECIMAL(12,2) NOT NULL CONSTRAINT DF_CierresCaja_IngresosExtra DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.CierresCaja', N'Egresos') IS NULL
	ALTER TABLE dbo.CierresCaja ADD Egresos DECIMAL(12,2) NOT NULL CONSTRAINT DF_CierresCaja_Egresos DEFAULT(0);
GO

CREATE OR ALTER PROCEDURE dbo.sp_RegistrarMovimientoCaja
	@FechaCaja DATE,
	@Tipo VARCHAR(8),
	@Descripcion NVARCHAR(200),
	@Monto DECIMAL(12,2)
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
	SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
	IF @FechaCaja IS NULL OR @Tipo IS NULL OR @Tipo NOT IN ('Ingreso','Egreso') OR @Monto IS NULL OR @Monto <= 0
		OR @Descripcion IS NULL OR NULLIF(LTRIM(RTRIM(@Descripcion)), N'') IS NULL
		THROW 50040, 'El movimiento de caja no es válido.', 1;

	BEGIN TRANSACTION;
	IF EXISTS (SELECT 1 FROM dbo.CierresCaja WITH (UPDLOCK, HOLDLOCK) WHERE FechaCaja = @FechaCaja)
		THROW 50041, 'La caja de esta fecha ya fue cerrada.', 1;
	INSERT INTO dbo.MovimientosCaja(FechaCaja, Tipo, Descripcion, Monto)
	VALUES (@FechaCaja, @Tipo, LTRIM(RTRIM(@Descripcion)), @Monto);
	COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CerrarCajaDia
	@FechaCaja DATE,
	@DesdeUtc DATETIME2,
	@HastaUtc DATETIME2,
	@FondoInicial DECIMAL(12,2),
	@EfectivoContado DECIMAL(12,2),
	@SinpeContado DECIMAL(12,2)
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
	SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
	IF @FondoInicial < 0 OR @EfectivoContado < 0 OR @SinpeContado < 0
		THROW 50042, 'Los montos de caja no pueden ser negativos.', 1;

	BEGIN TRANSACTION;
	IF EXISTS (SELECT 1 FROM dbo.CierresCaja WITH (UPDLOCK, HOLDLOCK) WHERE FechaCaja = @FechaCaja)
		THROW 50012, 'La caja de esta fecha ya fue cerrada.', 1;

	DECLARE @VentasEfectivo INT, @VentasSinpe INT, @EfectivoVentas DECIMAL(12,2), @SinpeVentas DECIMAL(12,2),
			@Ingresos DECIMAL(12,2), @Egresos DECIMAL(12,2);
	SELECT @VentasEfectivo = COALESCE(SUM(CASE WHEN vp.MetodoPago = 'Efectivo' THEN 1 ELSE 0 END), 0),
		   @VentasSinpe = COALESCE(SUM(CASE WHEN vp.MetodoPago = 'SINPE' THEN 1 ELSE 0 END), 0),
		   @EfectivoVentas = COALESCE(SUM(CASE WHEN vp.MetodoPago = 'Efectivo' THEN detalle.Total ELSE 0 END), 0),
		   @SinpeVentas = COALESCE(SUM(CASE WHEN vp.MetodoPago = 'SINPE' THEN detalle.Total ELSE 0 END), 0)
	FROM dbo.VentasPersona vp WITH (UPDLOCK, HOLDLOCK, INDEX(IX_VentasPersona_Fecha))
	CROSS APPLY (SELECT SUM(Cantidad * PrecioUnitario) AS Total FROM dbo.VentaPersonaDetalle WHERE VentaId = vp.VentaId) detalle
	WHERE vp.Fecha >= @DesdeUtc AND vp.Fecha < @HastaUtc;

	SELECT @Ingresos = COALESCE(SUM(CASE WHEN Tipo = 'Ingreso' THEN Monto ELSE 0 END), 0),
		   @Egresos = COALESCE(SUM(CASE WHEN Tipo = 'Egreso' THEN Monto ELSE 0 END), 0)
	FROM dbo.MovimientosCaja WITH (UPDLOCK, HOLDLOCK)
	WHERE FechaCaja = @FechaCaja;

	INSERT INTO dbo.CierresCaja (
		FechaCaja, DesdeUtc, HastaUtc, VentasEfectivo, VentasSinpe,
		EfectivoEsperado, SinpeEsperado, EfectivoContado, SinpeContado,
		FondoInicial, IngresosExtra, Egresos)
	VALUES (@FechaCaja, @DesdeUtc, @HastaUtc, @VentasEfectivo, @VentasSinpe,
			@FondoInicial + @EfectivoVentas + @Ingresos - @Egresos, @SinpeVentas,
			@EfectivoContado, @SinpeContado, @FondoInicial, @Ingresos, @Egresos);

	COMMIT TRANSACTION;
	SELECT FechaCaja, VentasEfectivo, VentasSinpe, EfectivoEsperado, SinpeEsperado,
		   EfectivoContado, SinpeContado, CerradoEnUtc, FondoInicial, IngresosExtra, Egresos
	FROM dbo.CierresCaja WHERE FechaCaja = @FechaCaja;
END;
GO
