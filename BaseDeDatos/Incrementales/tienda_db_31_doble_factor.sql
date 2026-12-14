-- Las cuentas existentes continúan con el mismo método de ingreso hasta confirmar el alta.
ALTER TABLE dbo.PerfilesPanel ADD
    VersionAcceso uniqueidentifier NULL,
    SecretoProtegido nvarchar(1024) NULL,
    UltimoPaso bigint NULL;
GO
ALTER TABLE dbo.PerfilesPanel ADD CONSTRAINT CK_PerfilesPanel_Factor
    CHECK ((SecretoProtegido IS NULL AND UltimoPaso IS NULL)
        OR (SecretoProtegido IS NOT NULL AND UltimoPaso IS NOT NULL AND VersionAcceso IS NOT NULL));
CREATE TABLE dbo.RecuperacionPanel (
    UsuarioId int NOT NULL REFERENCES dbo.PerfilesPanel,
    Huella binary(32) NOT NULL,
    PRIMARY KEY(UsuarioId,Huella)
);
