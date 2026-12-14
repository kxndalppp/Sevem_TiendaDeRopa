-- Ejecutar una sola vez en TiendaRopa después de tienda_db_12_favoritos.sql.
USE TiendaRopa;
GO
CREATE TABLE dbo.CarritoCliente (
	UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
	VarianteId INT NOT NULL REFERENCES dbo.Variantes(VarianteId),
	Cantidad INT NOT NULL,
	ActualizadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	CONSTRAINT PK_CarritoCliente PRIMARY KEY (UsuarioId, VarianteId),
	CONSTRAINT CK_CarritoCliente_Cantidad CHECK (Cantidad BETWEEN 1 AND 20)
);
GO
