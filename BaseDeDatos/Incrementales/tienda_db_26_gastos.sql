CREATE TABLE dbo.GastosOperativos (
    GastoId bigint IDENTITY PRIMARY KEY,
    IntentoId uniqueidentifier NOT NULL UNIQUE,
    Fecha date NOT NULL,
    Categoria nvarchar(60) NOT NULL,
    Descripcion nvarchar(200) NOT NULL,
    Monto decimal(12,2) NOT NULL CHECK (Monto > 0),
    MovimientoCajaId bigint NULL REFERENCES dbo.MovimientosCaja,
    AdministradorId int NOT NULL REFERENCES dbo.Usuarios,
    CreadoEnUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),
    AnuladoPor int NULL REFERENCES dbo.Usuarios,
    AnuladoEnUtc datetime2 NULL,
    MotivoAnulacion nvarchar(200) NULL
);
CREATE INDEX IX_GastosOperativos_Fecha ON dbo.GastosOperativos(Fecha) INCLUDE(Monto,AnuladoEnUtc);
CREATE UNIQUE INDEX UX_GastosOperativos_Caja ON dbo.GastosOperativos(MovimientoCajaId)
    WHERE MovimientoCajaId IS NOT NULL AND AnuladoEnUtc IS NULL;
GO
CREATE PROCEDURE dbo.sp_GuardarGasto
    @IntentoId uniqueidentifier, @Fecha date, @Categoria nvarchar(60), @Descripcion nvarchar(200),
    @Monto decimal(12,2), @MovimientoCajaId bigint, @AdministradorId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@AdministradorId AND Rol='Admin')
        THROW 51100, 'Administrador inválido.', 1;
    DECLARE @Id bigint;
    SELECT @Id=GastoId FROM dbo.GastosOperativos WITH(UPDLOCK,HOLDLOCK) WHERE IntentoId=@IntentoId;
    IF @Id IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.GastosOperativos WHERE GastoId=@Id AND AdministradorId=@AdministradorId
            AND Categoria=@Categoria AND Descripcion=@Descripcion AND Fecha=@Fecha AND Monto=@Monto
            AND ISNULL(MovimientoCajaId,0)=ISNULL(@MovimientoCajaId,0))
            THROW 51102, 'El intento pertenece a otro gasto.', 1;
    END
    ELSE
    BEGIN
        IF @Fecha > CONVERT(date,DATEADD(hour,-6,SYSUTCDATETIME()))
            THROW 51103, 'La fecha no puede ser futura.', 1;
        IF @MovimientoCajaId IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.MovimientosCaja WITH(UPDLOCK,HOLDLOCK)
            WHERE MovimientoCajaId=@MovimientoCajaId AND FechaCaja=@Fecha AND Tipo='Egreso' AND Monto=@Monto)
            THROW 51104, 'No coincide el egreso de caja.', 1;
        INSERT dbo.GastosOperativos(IntentoId,Fecha,Categoria,Descripcion,Monto,MovimientoCajaId,AdministradorId)
        VALUES(@IntentoId,@Fecha,@Categoria,@Descripcion,@Monto,@MovimientoCajaId,@AdministradorId);
        SET @Id=SCOPE_IDENTITY();
    END
    COMMIT;
    SELECT @Id;
END
