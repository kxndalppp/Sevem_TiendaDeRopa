param([datetime]$Hora = [datetime]::Today.AddHours(21))
$ErrorActionPreference = 'Stop'
$nombre = 'RAGESHIT - Respaldo diario TiendaRopa'
$script = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'Respaldar.ps1')).Path
$usuario = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
$accion = New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'pwsh.exe') -Argument ('-NoProfile -NonInteractive -File "{0}"' -f $script)
$disparador = New-ScheduledTaskTrigger -Daily -At $Hora
$opciones = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 1)
$principal = New-ScheduledTaskPrincipal -UserId $usuario -LogonType Interactive -RunLevel Limited
Register-ScheduledTask -TaskName $nombre -Action $accion -Trigger $disparador -Settings $opciones -Principal $principal -Description 'Copia independiente con checksum y verificación en SQL Server local.'
