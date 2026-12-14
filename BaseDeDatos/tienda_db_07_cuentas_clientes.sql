-- Ejecutar una sola vez en TiendaRopa después de tienda_db_06_panel_admin.sql.
USE TiendaRopa;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'Telefono') IS NULL
	ALTER TABLE dbo.Usuarios ADD Telefono NVARCHAR(20) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'TokenRestablecimientoHash') IS NULL
	ALTER TABLE dbo.Usuarios ADD TokenRestablecimientoHash CHAR(64) NULL;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'TokenRestablecimientoVenceEn') IS NULL
	ALTER TABLE dbo.Usuarios ADD TokenRestablecimientoVenceEn DATETIME2 NULL;
GO
IF NOT EXISTS (
	SELECT 1 FROM sys.indexes
	WHERE object_id = OBJECT_ID(N'dbo.Usuarios') AND name = N'IX_Usuarios_TokenRestablecimiento'
)
	CREATE INDEX IX_Usuarios_TokenRestablecimiento
		ON dbo.Usuarios (TokenRestablecimientoHash, TokenRestablecimientoVenceEn)
		WHERE TokenRestablecimientoHash IS NOT NULL;
GO
