param([string]$Instancia = '.\MSSQLSERVER01')
$ErrorActionPreference = 'Stop'
# El destino nunca se toma de un parámetro. El servidor usa archivos independientes.
$id = [Guid]::NewGuid().ToString('N')
$destino = "RAGESHITRestauracion_$id"
$sql = @"
SET NOCOUNT ON;
DECLARE @ruta nvarchar(4000)=CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultBackupPath'))+N'\TiendaRopa-$id.bak',
        @mdf nvarchar(4000)=CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultDataPath'))+N'\$destino.mdf',
        @ldf nvarchar(4000)=CONVERT(nvarchar(3800),SERVERPROPERTY('InstanceDefaultLogPath'))+N'\$destino.ldf',
        @datos sysname,@log sysname;
IF DB_ID(N'TiendaRopa') IS NULL OR DB_ID(N'$destino') IS NOT NULL
    THROW 51200,'No se pudo validar el origen o el destino.',1;
IF @ruta IS NULL OR @mdf IS NULL OR @ldf IS NULL
    THROW 51201,'Revisá las rutas predeterminadas de SQL Server.',1;
IF (SELECT COUNT(*) FROM sys.master_files WHERE database_id=DB_ID('TiendaRopa'))<>2
    THROW 51202,'Este ensayo requiere un archivo de datos y uno de registro.',1;
SELECT @datos=name FROM sys.master_files WHERE database_id=DB_ID('TiendaRopa') AND type=0;
SELECT @log=name FROM sys.master_files WHERE database_id=DB_ID('TiendaRopa') AND type=1;
IF @datos IS NULL OR @log IS NULL THROW 51203,'No se pudieron identificar los archivos.',1;
BACKUP DATABASE TiendaRopa TO DISK=@ruta WITH COPY_ONLY,CHECKSUM;
PRINT @ruta;
RESTORE VERIFYONLY FROM DISK=@ruta WITH CHECKSUM;
RESTORE DATABASE [$destino] FROM DISK=@ruta
    WITH CHECKSUM, MOVE @datos TO @mdf, MOVE @log TO @ldf, RECOVERY, RESTRICTED_USER;
BEGIN TRY
    DBCC CHECKDB(N'$destino') WITH NO_INFOMSGS, ALL_ERRORMSGS;
    IF @@ERROR <> 0 THROW 51204,'Error de integridad.',1;
    EXEC(N'SELECT (SELECT COUNT(*) FROM [$destino].dbo.Pedidos) Pedidos,
                  (SELECT COUNT(*) FROM [$destino].dbo.VentasPersona) POS,
                  (SELECT COUNT(*) FROM [$destino].dbo.Productos) Productos,
                  (SELECT SUM(Stock) FROM [$destino].dbo.Variantes) Stock,
                  (SELECT COUNT(*) FROM [$destino].dbo.RageshitMigraciones) Migraciones;');
END TRY
BEGIN CATCH
    DROP DATABASE [$destino];
    THROW;
END CATCH;
DROP DATABASE [$destino];
IF DB_ID(N'$destino') IS NOT NULL THROW 51205,'El destino temporal sigue presente.',1;
PRINT N'Restauración comprobada. Base temporal eliminada.';
"@
sqlcmd -S $Instancia -E -C -d master -l 15 -b -W -Q $sql
if ($LASTEXITCODE) { throw "Falló el ensayo. Revisá si existe el destino temporal $destino." }
