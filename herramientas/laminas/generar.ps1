# Arma las láminas de assets 2D de la entrega, en PNG y en PSD con capas.
# Uso (desde la raíz del repo): powershell -File herramientas/laminas/generar.ps1
# La primera vez instala las dependencias de node (ag-psd y pngjs).
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path "$PSScriptRoot\..\..").Path
$Aqui = $PSScriptRoot
if (-not (Test-Path "$Aqui\node_modules")) { Push-Location $Aqui; npm install --silent; Pop-Location }

# 1. Imagen compuesta de cada personaje, sacada de su PSD/PSB.
$src = "$Root\Logs\laminas\src"; New-Item -ItemType Directory -Force $src | Out-Null
$sp = "$Root\Assets\_Project\Sprites"
$personajes = @{ Arponero = "$sp\Jugador2.psb"; Mangual = "$sp\Jugasdor1.psb.psd"; Jefe = "$sp\EnemigoDJ.psb.psd"; Ciervo = "$sp\CiervoHueco.psb"; Planidera = "$sp\Planidera.psb" }
foreach ($k in $personajes.Keys) { node "$Aqui\psdinfo.mjs" $personajes[$k] "$src\$k.png" | Out-Null }
# El PSB del Ciervo v2 no guarda transparencia en el compuesto: se le quita el fondo negro.
node "$Aqui\quitarfondo.mjs" "$src\Ciervo.png"

# 2. Láminas en PNG y cada elemento como capa aparte.
& "$Aqui\laminas.ps1" -Root $Root -Out "$Root\Entregable\Laminas"

# 3. PSD con grupos, capas con nombre y estilos.
node "$Aqui\armar.mjs" "$Root\Logs\laminas\capas" "$Root\Entregable\Laminas\PSD"
