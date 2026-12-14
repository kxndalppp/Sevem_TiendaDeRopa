-- Ejecutar una sola vez en TiendaRopa después de tienda_db_08_direccion_predeterminada.sql.
USE TiendaRopa;
GO
IF COL_LENGTH(N'dbo.Usuarios', N'CreadoEn') IS NULL
	ALTER TABLE dbo.Usuarios ADD CreadoEn DATETIME2 NOT NULL CONSTRAINT DF_Usuarios_CreadoEn DEFAULT SYSUTCDATETIME();
GO
IF NOT EXISTS (
	SELECT 1 FROM sys.indexes
	WHERE object_id = OBJECT_ID(N'dbo.Usuarios') AND name = N'IX_Usuarios_Clientes_Busqueda'
)
	CREATE INDEX IX_Usuarios_Clientes_Busqueda
		ON dbo.Usuarios (Nombre, Correo, Telefono, UsuarioId)
		WHERE Rol = 'Cliente';
GO
