#requires -Version 7.0
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$destino = Join-Path $root ("artifacts/azure/" + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$salida = Join-Path $destino 'web'
$intermedio = Join-Path ([IO.Path]::GetTempPath()) ("RageBuild-" + [guid]::NewGuid().ToString('N'))
$proyecto = Join-Path $root 'Web/Web.csproj'
dotnet publish $proyecto -c Release --artifacts-path $intermedio -o $salida -p:UseAppHost=false -p:DebugType=None -p:DebugSymbols=false
if ($LASTEXITCODE) { throw "Falló dotnet publish." }
foreach ($archivo in 'web.config','Web.dll','Web.runtimeconfig.json','wwwroot/css/site.css','appsettings.json') {
    if (!(Test-Path -LiteralPath (Join-Path $salida $archivo))) { throw "Falta $archivo" }
}
$config = Join-Path $salida 'appsettings.json'
$sinpe = (Get-Content $config -Raw | ConvertFrom-Json).PagoSinpe
if (!$sinpe.Titular -or $sinpe.Numero -notmatch '^\d{8}$' -or $sinpe.WhatsApp -notmatch '^506\d{8}$') { throw 'Revisá PagoSinpe.' }
@{PagoSinpe=@{Numero=$sinpe.Numero;Titular=$sinpe.Titular;WhatsApp=$sinpe.WhatsApp}} | ConvertTo-Json | Set-Content -LiteralPath $config -Encoding utf8NoBOM
$privados = Get-ChildItem $salida -Recurse -Force -File | Where-Object {
    $_.Name -match '^(appsettings\..+\.json|\.env.*|secrets\.json)$|\.(bak|bacpac|mdf|ldf|pfx|pem|sql|pubxml|glb)$'
}
if ($privados) { throw "Revisá los archivos privados incluidos en la salida de publicación." }
$zip = Join-Path $destino 'RAGESHIT.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($salida,$zip)
$modelos = Join-Path $root 'Web/App_Data/Modelos'
if (Test-Path $modelos) {
    $carpeta = New-Item -ItemType Directory -Path (Join-Path $destino 'Modelos')
    Get-ChildItem $modelos -File -Filter '*.glb' | Where-Object Name -Match '^\d+\.glb$' |
        Copy-Item -Destination $carpeta.FullName
}
Write-Output "Paquete para App Service Windows: $zip"
Write-Output "Copiá los modelos aparte a %HOME%\App_Data\Modelos conservando los IDs del catálogo."
