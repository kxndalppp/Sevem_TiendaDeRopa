-- Ejecutar una sola vez en TiendaRopa después de tienda_db_11_direcciones_multiples.sql.
USE TiendaRopa;
GO
CREATE TABLE dbo.FavoritosCliente (
	UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
	ProductoId INT NOT NULL REFERENCES dbo.Productos(ProductoId),
	CreadoEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
	CONSTRAINT PK_FavoritosCliente PRIMARY KEY (UsuarioId, ProductoId)
);
GO
CREATE INDEX IX_FavoritosCliente_UsuarioId_CreadoEnUtc
	ON dbo.FavoritosCliente (UsuarioId, CreadoEnUtc DESC);
GO
