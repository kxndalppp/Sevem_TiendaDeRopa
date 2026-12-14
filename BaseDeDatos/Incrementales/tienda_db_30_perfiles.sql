CREATE TABLE dbo.PerfilesPanel (
    UsuarioId int NOT NULL PRIMARY KEY REFERENCES dbo.Usuarios,
    Perfil varchar(20) NOT NULL CHECK (Perfil IN ('Propietario','Administrador','Vendedor','Inventario','Envios')),
    Concedidos nvarchar(500) NOT NULL DEFAULT N'',
    Denegados nvarchar(500) NOT NULL DEFAULT N'',
    ModificadoPor int NULL REFERENCES dbo.Usuarios,
    ModificadoEnUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
);
-- Las cuentas anteriores conservan sus funciones sin recibir gestión de permisos.
INSERT dbo.PerfilesPanel(UsuarioId,Perfil)
SELECT UsuarioId,'Administrador' FROM dbo.Usuarios WHERE Rol='Admin';
