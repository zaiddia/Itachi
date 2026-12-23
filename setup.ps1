# Revisa esta PC, compila ITACHI si hace falta y crea los accesos directos. Se puede repetir. No necesita permisos de administrador.
#   .\setup.ps1                     revisa, compila si falta y agrega un acceso directo al menú Inicio
#   .\setup.ps1 -Desktop            también un acceso directo en el escritorio
#   .\setup.ps1 -StartWithWindows   también inicia al entrar a Windows
#   .\setup.ps1 -Models             también descarga los modelos locales (unos 9.5 GB)
#   .\setup.ps1 -Remove             quita los accesos directos (tus datos se quedan)
param([switch]$Desktop, [switch]$StartWithWindows, [switch]$Models, [switch]$Remove, [string]$MenuFolder = [Environment]::GetFolderPath('Programs'), [string]$DesktopFolder = [Environment]::GetFolderPath('Desktop'), [string]$StartupFolder = [Environment]::GetFolderPath('Startup'))
$ErrorActionPreference = 'Stop'; $root = $PSScriptRoot; $exe = Join-Path $root 'dist\v2\ItachiSpatial.exe'
$links = @{ Menu = Join-Path $MenuFolder 'ITACHI.lnk'; Desktop = Join-Path $DesktopFolder 'ITACHI.lnk'; Startup = Join-Path $StartupFolder 'ITACHI.lnk' }
function Say($ok, $text) { Write-Host ("  {0}  {1}" -f ($(if ($ok) { 'ok   ' } else { 'falta' })), $text) -ForegroundColor $(if ($ok) { 'Gray' } else { 'Yellow' }) }
function Add-Link($path, $arguments = '') { $s = (New-Object -ComObject WScript.Shell).CreateShortcut($path); $s.TargetPath = $exe; $s.Arguments = $arguments; $s.WorkingDirectory = Split-Path $exe; $s.Description = 'ITACHI'; $s.Save(); Say $true "acceso directo: $path" }

if ($Remove) { foreach ($l in $links.Values) { if (Test-Path $l) { Remove-Item $l; Say $true "se quitó $l" } }; Write-Host "Tus datos siguen en $root\data. Borra tú esa carpeta si ya no los quieres."; return }

Write-Host "Revisando esta PC"
$build = [Environment]::OSVersion.Version.Build; Say ($build -ge 19041) "Windows 11, o Windows 10 versión 2004 o posterior (compilación $build)"
$sdk = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-sdks) -match '^10\.'); $run = (Get-Command dotnet -ErrorAction SilentlyContinue) -and ((dotnet --list-runtimes) -match 'WindowsDesktop\.App 10\.')
Say ([bool]$run) "Runtime de escritorio de .NET 10 (https://dotnet.microsoft.com/download/dotnet/10.0)"
Say ([bool](Get-Command ffmpeg -ErrorAction SilentlyContinue)) "FFmpeg, para quitar silencios y hacer subtítulos"
$gpu = (Get-Command nvidia-smi -ErrorAction SilentlyContinue) -and [int]((nvidia-smi --query-gpu=memory.total --format=csv,noheader,nounits | Select-Object -First 1)) -ge 12000; Say ([bool]$gpu) "Tarjeta gráfica NVIDIA de 12 GB o más, para el modelo local"
Say (Test-Path (Join-Path $root 'models\llm\*.gguf')) "modelo local de pensamiento"; Say (Test-Path (Join-Path $root 'models\asr\*.bin')) "modelo de reconocimiento de voz"; Say (Test-Path (Join-Path $root 'models\audio\kokoro-multi-lang-v1_0\model.onnx')) "voz sin conexión"

$bash = @("$env:ProgramFiles\Git\bin\bash.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($Models) { if (-not $bash) { throw 'Para descargar los modelos hace falta Git para Windows.' }; & $bash (Join-Path $root 'scripts/get-models.sh') all; if ($LASTEXITCODE) { throw 'Falló una descarga. Ejecuta esto otra vez; continúa donde se quedó.' } }
if (-not (Test-Path $exe)) {
    if (-not $sdk) { throw 'ITACHI todavía no está compilado, y para compilarlo hace falta el SDK de .NET 10.' }
    Write-Host "Compilando"; foreach ($p in 'Itachi.Shell', 'Itachi.Service', 'Itachi.Cli', 'Itachi.Control') { dotnet build (Join-Path $root "src\$p") -c Release -v q --nologo -o (Join-Path $root 'dist\app'); if ($LASTEXITCODE) { throw "Falló la compilación de $p." } }
    dotnet build (Join-Path $root 'src\Itachi.Spatial') -c Release -v q --nologo -o (Join-Path $root 'dist\v2'); if ($LASTEXITCODE) { throw 'Falló la compilación de la pantalla.' }
}
Add-Link $links.Menu; if ($Desktop) { Add-Link $links.Desktop }; if ($StartWithWindows) { Add-Link $links.Startup '--quiet-start --rest' }
Write-Host "Listo. Abre ITACHI desde el menú Inicio y presiona Ctrl+Alt+Espacio para escribir (Ctrl+Alt+I si otro programa usa esa tecla) o Ctrl+Alt+V para hablar."
