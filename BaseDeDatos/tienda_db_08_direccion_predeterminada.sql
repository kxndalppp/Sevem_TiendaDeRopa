-- Ejecutar una sola vez en TiendaRopa después de tienda_db_07_cuentas_clientes.sql.
USE TiendaRopa;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'DireccionProvincia') IS NULL
	ALTER TABLE dbo.Usuarios ADD DireccionProvincia NVARCHAR(80) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'DireccionCanton') IS NULL
	ALTER TABLE dbo.Usuarios ADD DireccionCanton NVARCHAR(100) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'DireccionDistrito') IS NULL
	ALTER TABLE dbo.Usuarios ADD DireccionDistrito NVARCHAR(100) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'DireccionOtrasSenas') IS NULL
	ALTER TABLE dbo.Usuarios ADD DireccionOtrasSenas NVARCHAR(300) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'DireccionZonaId') IS NULL
	ALTER TABLE dbo.Usuarios ADD DireccionZonaId INT NULL;
GO
IF NOT EXISTS (
	SELECT 1 FROM sys.foreign_keys
	WHERE name = N'FK_Usuarios_DireccionZona' AND parent_object_id = OBJECT_ID(N'dbo.Usuarios')
)
	ALTER TABLE dbo.Usuarios WITH CHECK
		ADD CONSTRAINT FK_Usuarios_DireccionZona FOREIGN KEY (DireccionZonaId) REFERENCES dbo.ZonasEnvio (ZonaId);
GO
