-- Ejecutar una sola vez después de tienda_db_20_contenido_publico.sql.
USE TiendaRopa;
GO

IF COL_LENGTH(N'dbo.Productos', N'TipoProducto') IS NULL
	ALTER TABLE dbo.Productos ADD TipoProducto NVARCHAR(20) NOT NULL CONSTRAINT DF_Productos_TipoProducto DEFAULT(N'SegundaMano');
GO
IF COL_LENGTH(N'dbo.Productos', N'EstadoPrenda') IS NULL
	ALTER TABLE dbo.Productos ADD EstadoPrenda NVARCHAR(30) NOT NULL CONSTRAINT DF_Productos_EstadoPrenda DEFAULT(N'Sin especificar');
GO
IF COL_LENGTH(N'dbo.Productos', N'MarcaOriginal') IS NULL
	ALTER TABLE dbo.Productos ADD MarcaOriginal NVARCHAR(80) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'EpocaEstilo') IS NULL
	ALTER TABLE dbo.Productos ADD EpocaEstilo NVARCHAR(60) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'MedidasReales') IS NULL
	ALTER TABLE dbo.Productos ADD MedidasReales NVARCHAR(1200) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'DetallesEstado') IS NULL
	ALTER TABLE dbo.Productos ADD DetallesEstado NVARCHAR(1000) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'ReferenciaCalce') IS NULL
	ALTER TABLE dbo.Productos ADD ReferenciaCalce NVARCHAR(300) NULL;
GO
IF COL_LENGTH(N'dbo.Productos', N'EsPiezaUnica') IS NULL
	ALTER TABLE dbo.Productos ADD EsPiezaUnica BIT NOT NULL CONSTRAINT DF_Productos_EsPiezaUnica DEFAULT(0);
GO

UPDATE p
SET TipoProducto = N'MarcaPropia'
FROM dbo.Productos p
JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
WHERE LOWER(m.Nombre) LIKE N'%rag3sh%';
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Productos_TipoProducto')
	ALTER TABLE dbo.Productos ADD CONSTRAINT CK_Productos_TipoProducto CHECK (TipoProducto IN (N'SegundaMano', N'MarcaPropia'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Productos_EstadoPrenda')
	ALTER TABLE dbo.Productos ADD CONSTRAINT CK_Productos_EstadoPrenda CHECK (EstadoPrenda IN (N'Sin especificar', N'Nuevo con etiqueta', N'Excelente', N'Muy bueno', N'Bueno', N'Con detalles'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Productos_PiezaUnica')
	ALTER TABLE dbo.Productos ADD CONSTRAINT CK_Productos_PiezaUnica CHECK (EsPiezaUnica = 0 OR TipoProducto = N'SegundaMano');
GO

IF OBJECT_ID(N'dbo.ContenidoMarca', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.ContenidoMarca (
		MarcaId INT NOT NULL CONSTRAINT PK_ContenidoMarca PRIMARY KEY REFERENCES dbo.Marcas(MarcaId),
		Eslogan NVARCHAR(150) NULL,
		Historia NVARCHAR(3000) NULL,
		ImagenPortadaUrl NVARCHAR(400) NULL,
		ActualizadaEnUtc DATETIME2 NOT NULL CONSTRAINT DF_ContenidoMarca_ActualizadaEnUtc DEFAULT(SYSUTCDATETIME())
	);
END;
GO

IF COL_LENGTH(N'dbo.Colecciones', N'EsLanzamiento') IS NULL
	ALTER TABLE dbo.Colecciones ADD EsLanzamiento BIT NOT NULL CONSTRAINT DF_Colecciones_EsLanzamiento DEFAULT(0);
GO
IF COL_LENGTH(N'dbo.Colecciones', N'LanzamientoEnUtc') IS NULL
	ALTER TABLE dbo.Colecciones ADD LanzamientoEnUtc DATETIME2 NULL;
GO
IF COL_LENGTH(N'dbo.Colecciones', N'AvisosEnviadosEnUtc') IS NULL
	ALTER TABLE dbo.Colecciones ADD AvisosEnviadosEnUtc DATETIME2 NULL;
GO

IF OBJECT_ID(N'dbo.SuscripcionesLanzamiento', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.SuscripcionesLanzamiento (
		SuscripcionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SuscripcionesLanzamiento PRIMARY KEY,
		ColeccionId INT NOT NULL CONSTRAINT FK_SuscripcionesLanzamiento_Colecciones REFERENCES dbo.Colecciones(ColeccionId),
		Correo NVARCHAR(254) NOT NULL,
		ConsentimientoEnUtc DATETIME2 NOT NULL CONSTRAINT DF_SuscripcionesLanzamiento_Consentimiento DEFAULT(SYSUTCDATETIME()),
		NotificadoEnUtc DATETIME2 NULL,
		CONSTRAINT UX_SuscripcionesLanzamiento_ColeccionCorreo UNIQUE(ColeccionId, Correo)
	);
	CREATE INDEX IX_SuscripcionesLanzamiento_Pendientes ON dbo.SuscripcionesLanzamiento(ColeccionId, NotificadoEnUtc);
END;
GO
