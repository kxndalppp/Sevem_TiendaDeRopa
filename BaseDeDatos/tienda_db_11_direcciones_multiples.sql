-- Ejecutar una sola vez en TiendaRopa después de tienda_db_10_caja_cupones.sql.
USE TiendaRopa;
GO
CREATE TABLE dbo.DireccionesCliente (
	DireccionId INT IDENTITY PRIMARY KEY,
	UsuarioId INT NOT NULL REFERENCES dbo.Usuarios(UsuarioId),
	Etiqueta NVARCHAR(40) NOT NULL,
	Provincia NVARCHAR(80) NOT NULL,
	Canton NVARCHAR(100) NOT NULL,
	Distrito NVARCHAR(100) NOT NULL,
	OtrasSenas NVARCHAR(300) NOT NULL,
	ZonaId INT NOT NULL REFERENCES dbo.ZonasEnvio(ZonaId),
	EsPredeterminada BIT NOT NULL DEFAULT 0,
	CreadaEnUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO
CREATE INDEX IX_DireccionesCliente_UsuarioId_DireccionId
	ON dbo.DireccionesCliente (UsuarioId, DireccionId);
GO
CREATE UNIQUE INDEX UX_DireccionesCliente_Predeterminada
	ON dbo.DireccionesCliente (UsuarioId)
	WHERE EsPredeterminada = 1;
GO
INSERT INTO dbo.DireccionesCliente (
	UsuarioId, Etiqueta, Provincia, Canton, Distrito, OtrasSenas, ZonaId, EsPredeterminada)
SELECT u.UsuarioId, N'Principal', u.DireccionProvincia, u.DireccionCanton,
	   u.DireccionDistrito, u.DireccionOtrasSenas, u.DireccionZonaId, 1
FROM dbo.Usuarios u
WHERE u.Rol = 'Cliente'
  AND u.DireccionProvincia IS NOT NULL
  AND u.DireccionCanton IS NOT NULL
  AND u.DireccionDistrito IS NOT NULL
  AND u.DireccionOtrasSenas IS NOT NULL
  AND u.DireccionZonaId IS NOT NULL
  AND NOT EXISTS (
	  SELECT 1 FROM dbo.DireccionesCliente d WHERE d.UsuarioId = u.UsuarioId);
GO
