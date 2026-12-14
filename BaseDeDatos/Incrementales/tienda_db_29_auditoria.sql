CREATE TABLE dbo.AuditoriaAdmin (
    EventoId bigint IDENTITY PRIMARY KEY,
    FechaUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    AdministradorId int NOT NULL,
    Controlador nvarchar(80) NOT NULL,
    Accion nvarchar(100) NOT NULL,
    EstadoHttp int NOT NULL,
    Solicitud nvarchar(100) NOT NULL
);
CREATE INDEX IX_AuditoriaAdmin_Administrador ON dbo.AuditoriaAdmin(AdministradorId,EventoId DESC);
