param([string]$Instancia = '.\MSSQLSERVER01')
$ErrorActionPreference = 'Stop'
$sql = @"
SET NOCOUNT ON;
DECLARE @archivo nvarchar(4000) = CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultBackupPath'))
    + N'\TiendaRopa-' + CONVERT(nvarchar(36),NEWID()) + N'.bak';
IF @archivo IS NULL THROW 51000, 'No se encontró el directorio de respaldo.', 1;
BACKUP DATABASE TiendaRopa TO DISK = @archivo WITH COPY_ONLY, CHECKSUM;
RESTORE VERIFYONLY FROM DISK = @archivo WITH CHECKSUM;
PRINT @archivo;
"@
sqlcmd -S $Instancia -E -C -b -l 15 -Q $sql
if ($LASTEXITCODE) { throw 'Falló el respaldo o su verificación.' }
