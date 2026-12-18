<#
Ciclo completo del Estudio de Batalla para agentes: graba una escena con el build del Estudio,
la edita y deja la publicacion en Pendientes para que Pablo la apruebe.

Ejemplos:
  powershell -ExecutionPolicy Bypass -File tools/estudio-batalla/ciclo_agente.ps1
  powershell -ExecutionPolicy Bypass -File tools/estudio-batalla/ciclo_agente.ps1 -Escena "$HOME\Documents\Black Breath Estudio\Escenas\01_duelista_vs_lobos.json" -Titulo "La Duelista no perdona"

No publica nada. Para publicar lo aprobado: python tools/estudio-batalla/publicar_instagram.py
#>
param(
  [string]$Escena = "",
  [string]$Exe = "",
  [ValidateSet("vertical", "cuadrado", "horizontal")][string]$Formato = "vertical",
  [ValidateSet("marco", "recorte")][string]$Estilo = "marco",
  [string]$Titulo = "",
  [string]$Subtitulo = "",
  [double]$Duracion = 25,
  [string]$Musica = "",
  [int]$TimeoutMinutos = 15
)

$ErrorActionPreference = "Stop"
$raiz = Join-Path ([Environment]::GetFolderPath("MyDocuments")) "Black Breath Estudio"
$repo = Resolve-Path (Join-Path $PSScriptRoot "..\..")
if (-not $Exe) {
  # build.txt (en la carpeta del Estudio) dice dónde está el build si no está en Documentos.
  $puntero = Join-Path $raiz "build.txt"
  $carpetaBuild = if (Test-Path $puntero) { (Get-Content $puntero -Raw).Trim() } else { Join-Path $raiz "Build" }
  $Exe = Join-Path $carpetaBuild "BlackBreathEstudio.exe"
}
if (-not (Test-Path $Exe)) { throw "No existe el build del Estudio: $Exe. Construirlo desde Unity: Tools > Estudio de Batalla > Construir build del Estudio (Windows)." }

$escenas = Join-Path $raiz "Escenas"
if (-not $Escena) {
  $candidatas = Get-ChildItem $escenas -Filter *.json | Where-Object { $_.Name -notlike "99_*" }
  if (-not $candidatas) { throw "No hay escenas en $escenas" }
  $Escena = ($candidatas | Get-Random).FullName
}
if (-not (Test-Path $Escena)) { throw "No existe la escena $Escena" }

$videos = Join-Path $raiz "Videos"
$logs = Join-Path $raiz "Logs"
New-Item -ItemType Directory -Force $videos, $logs | Out-Null
$sello = Get-Date -Format "yyyyMMdd_HHmmss"
$inicio = Get-Date
$log = Join-Path $logs "estudio_$sello.log"

Write-Host "Grabando $Escena"
$argumentos = @("-estudio", "`"$Escena`"", "-estudio-auto", "-estudio-grabar", "-estudio-salir",
  "-screen-width", "1920", "-screen-height", "1080", "-screen-fullscreen", "0", "-logFile", "`"$log`"")
$proc = Start-Process -FilePath $Exe -ArgumentList $argumentos -PassThru
if (-not $proc.WaitForExit($TimeoutMinutos * 60 * 1000)) {
  Stop-Process -Id $proc.Id -Force
  throw "El Estudio no termino en $TimeoutMinutos minutos. Ver $log"
}

$crudo = Get-ChildItem $videos -Filter *.mp4 | Where-Object { $_.LastWriteTime -ge $inicio -and $_.BaseName -notmatch "_(vertical|cuadrado|horizontal)$" } |
  Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $crudo) { throw "No aparecio ningun video nuevo en $videos. Ver $log" }
Write-Host "Video crudo: $($crudo.FullName)"

$editados = Join-Path $raiz "Editados"
New-Item -ItemType Directory -Force $editados | Out-Null
$py = @((Join-Path $repo "tools\estudio-batalla\editar_video.py"), $crudo.FullName, "--formato", $Formato, "--estilo", $Estilo,
  "--duracion", "$Duracion", "--salida", $editados)
if ($Titulo) { $py += @("--titulo", $Titulo) }
if ($Subtitulo) { $py += @("--subtitulo", $Subtitulo) }
if ($Musica) { $py += @("--musica", $Musica) }
& python @py
if ($LASTEXITCODE -ne 0) { throw "Fallo la edicion del video." }

$baseEditado = Join-Path $editados ($crudo.BaseName + "_" + $Formato)
$nombre = $sello + "_" + ([IO.Path]::GetFileNameWithoutExtension($Escena) -replace "[^\w\-]", "_")
$pendiente = Join-Path $raiz "Publicaciones\Pendientes\$nombre"
New-Item -ItemType Directory -Force $pendiente | Out-Null
Copy-Item "$baseEditado.mp4" (Join-Path $pendiente "video.mp4")
Copy-Item "$baseEditado`_portada.jpg" (Join-Path $pendiente "portada.jpg")
Copy-Item "$baseEditado`_post.txt" (Join-Path $pendiente "post.txt")
$meta = [ordered]@{
  escena = $Escena; crudo = $crudo.FullName; marcadores = ($crudo.FullName -replace "\.mp4$", "_marcadores.json")
  formato = $Formato; estilo = $Estilo; creado = (Get-Date -Format "s"); log = $log
}
$meta | ConvertTo-Json | Out-File (Join-Path $pendiente "meta.json") -Encoding utf8
Write-Host "Listo para revisar: $pendiente"
Write-Host "Para aprobarlo, mover la carpeta a: $(Join-Path $raiz 'Publicaciones\Aprobados')"
