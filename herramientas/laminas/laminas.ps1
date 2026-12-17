param([string]$Root = "C:\Tamara\Final2D", [string]$Out = "C:\Tamara\Final2D\Entregable\Laminas")
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Out | Out-Null
$S = "$Root\Assets\_Project\Sprites"; $L = "$Root\Logs\laminas\src"
$W = 3840; $H = 2160

$pfc = New-Object System.Drawing.Text.PrivateFontCollection
$pfc.AddFontFile("$Root\Assets\_Project\Fuentes\Cinzel-Variable.ttf")
$pfc.AddFontFile("$Root\Assets\_Project\Fuentes\Lora-Regular.ttf")
$fTit = $pfc.Families | Where-Object { $_.Name -like "Cinzel*" } | Select-Object -First 1
$fTxt = $pfc.Families | Where-Object { $_.Name -like "Lora*" } | Select-Object -First 1
if (-not $fTit) { $fTit = New-Object System.Drawing.FontFamily "Georgia" }
if (-not $fTxt) { $fTxt = New-Object System.Drawing.FontFamily "Georgia" }
$crema = [System.Drawing.Color]::FromArgb(236, 222, 196); $cobre = [System.Drawing.Color]::FromArgb(196, 120, 64)
$gris = [System.Drawing.Color]::FromArgb(160, 150, 136)

$script:nLam = -1
$CapasDir = "$Root\Logs\laminas\capas"
function Q($g) { $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'AntiAliasGridFit' }
function F([System.Drawing.FontFamily]$fam, [float]$size, $style = 0) { New-Object System.Drawing.Font $fam, $size, ([System.Drawing.FontStyle]$style), ([System.Drawing.GraphicsUnit]::Pixel) }
function B($color) { New-Object System.Drawing.SolidBrush $color }

# Cada cosa que se dibuja va al compuesto y además a su propia capa (PNG recortado + entrada en el manifiesto).
function Capa($lam, [string]$nombre, [string]$grupo, [int]$x, [int]$y, [int]$w, [int]$h, [scriptblock]$dibujo, [string]$fx = '') {
  & $dibujo $lam.g
  if ($w -le 0 -or $h -le 0) { return }
  $b = New-Object System.Drawing.Bitmap $w, $h
  $g = [System.Drawing.Graphics]::FromImage($b); Q $g
  $g.TranslateTransform(-$x, -$y)
  & $dibujo $g
  $g.Dispose()
  $lam.n++
  $f = Join-Path $lam.dir ('{0:D3}.png' -f $lam.n)
  $b.Save($f); $b.Dispose()
  $lam.capas.Add([ordered]@{ nombre = $nombre; grupo = $grupo; x = $x; y = $y; archivo = $f; fx = $fx }) | Out-Null
}

# Texto en un rectángulo (alineado) o en un punto; la capa se recorta a lo que ocupa.
function Texto($lam, [string]$t, $font, $color, [float]$x, [float]$y, [float]$w = 0, [float]$h = 0, [string]$align = 'Near', [string]$grupo = 'Textos', [string]$fx = '') {
  if (-not $t) { return }
  $sz = $lam.g.MeasureString($t, $font)
  if ($w -le 0) { $w = $sz.Width + 4; $h = $sz.Height + 4 }
  $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = $align
  $r = New-Object System.Drawing.RectangleF $x, $y, $w, $h
  $tw = [Math]::Min($w, $sz.Width + 8); $tx = if ($align -eq 'Center') { $x + ($w - $tw) / 2 } else { $x }
  Capa $lam ('Texto: ' + $t) $grupo ([int]$tx - 4) ([int]$y) ([int]$tw + 8) ([int][Math]::Max($h, $sz.Height + 4)) { param($g) $g.DrawString($t, $font, (New-Object System.Drawing.SolidBrush $color), $r, $fmt) }.GetNewClosure() $fx
}

function New-Lamina([string]$titulo, [string]$sub, [string]$id) {
  $bmp = New-Object System.Drawing.Bitmap $W, $H
  $g = [System.Drawing.Graphics]::FromImage($bmp); Q $g
  $script:nLam++; $id = "L{0:D2}" -f $script:nLam
  $dir = Join-Path $CapasDir $id; New-Item -ItemType Directory -Force $dir | Out-Null
  Get-ChildItem $dir -Filter *.png | Remove-Item
  $lam = @{ bmp = $bmp; g = $g; dir = $dir; n = 0; capas = (New-Object System.Collections.ArrayList); id = $id }
  Capa $lam 'Fondo degradado' 'Fondo' 0 0 $W $H {
    param($g)
    $rect = New-Object System.Drawing.Rectangle 0, 0, $W, $H
    $g.FillRectangle((New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(30, 24, 22)), ([System.Drawing.Color]::FromArgb(14, 12, 12)), 90), $rect)
  }
  $c = $cobre; $ww = $W; $hh = $H; $tt = $titulo
  Capa $lam 'Marco de cobre' 'Fondo' 0 0 $W $H {
    param($g)
    $pen = New-Object System.Drawing.Pen $c, 4
    $g.DrawRectangle($pen, 40, 40, $ww - 80, $hh - 80)
    if ($tt) { $g.DrawLine($pen, 110, 285, $ww - 110, 285) }
  }.GetNewClosure() 'resplandor'
  Texto $lam $titulo (F $fTit 96 1) $crema 110 90 0 0 'Near' 'Encabezado' 'sombra'
  Texto $lam $sub (F $fTxt 44 2) $gris 116 210 0 0 'Near' 'Encabezado'
  Texto $lam 'La Cripta del Bosque  ·  Diseño y Animación 2D  ·  UAI 2026' (F $fTxt 30) $gris 110 ($H - 110) 0 0 'Near' 'Encabezado'
  return $lam
}

# Dibuja una imagen encajada en la caja (x,y,w,h), con su nombre debajo.
function Put($lam, [string]$file, [int]$x, [int]$y, [int]$w, [int]$h, [string]$label, [bool]$fondo = $true) {
  $grupo = if ($label) { $label } else { [IO.Path]::GetFileNameWithoutExtension($file) }
  if ($fondo) { Capa $lam 'Caja' $grupo $x $y $w $h { param($g) $g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(40, 34, 30))), $x, $y, $w, $h) }.GetNewClosure() 'sombraInterior' }
  if (Test-Path $file) {
    $img = [System.Drawing.Image]::FromFile($file)
    $k = [Math]::Min(($w - 30) / $img.Width, ($h - 30) / $img.Height)
    $iw = [int]($img.Width * $k); $ih = [int]($img.Height * $k)
    $ix = [int]($x + ($w - $iw) / 2); $iy = [int]($y + ($h - $ih) / 2)
    Capa $lam ('Asset: ' + [IO.Path]::GetFileName($file)) $grupo $ix $iy $iw $ih { param($g) $g.DrawImage($img, $ix, $iy, $iw, $ih) }.GetNewClosure() $(if ($fondo) { 'sombra' } else { '' })
    $img.Dispose()
  } else { Write-Warning "falta $file" }
  if ($label) { Texto $lam $label (F $fTxt 36) $crema $x ($y + $h + 10) $w 60 'Center' $grupo }
}

# Junta capas de fondo (de atrás hacia adelante) en un PNG temporal.
function Compose([string[]]$files, [string]$dest) {
  $b = New-Object System.Drawing.Bitmap 1920, 1080; $g = [System.Drawing.Graphics]::FromImage($b)
  foreach ($f in $files) { $i = [System.Drawing.Image]::FromFile($f); $g.DrawImage($i, 0, 0, 1920, 1080); $i.Dispose() }
  $b.Save($dest); $g.Dispose(); $b.Dispose()
}

function Save($lam, [string]$name) {
  $lam.bmp.Save("$Out\$name.png"); $lam.g.Dispose(); $lam.bmp.Dispose()
  [ordered]@{ nombre = $name; ancho = $W; alto = $H; compuesto = "$Out\$name.png"; capas = $lam.capas } | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8 (Join-Path $lam.dir 'manifiesto.json')
  Write-Output "lamina $name"
}

# 1. Portada
$p = New-Lamina "" ""
Put $p "$S\UI\Pantallas\Menu_Fondo.png" 40 40 ($W - 80) ($H - 80) "" $false
Capa $p "Oscurecer" "Fondo" 40 40 ($W - 80) ($H - 80) { param($g) $g.FillRectangle((B ([System.Drawing.Color]::FromArgb(150, 10, 8, 8))), 40, 40, $W - 80, $H - 80) }
Put $p "$S\UI\Logo.png" 1020 330 1800 900 "" $false
$fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'
Texto $p "Láminas de assets 2D" (F $fTit 90 1) $crema 0 1330 $W 140 "Center" "Portada" "sombra"
Texto $p "Trabajo final  ·  Diseño y Animación 2D  ·  UAI" (F $fTxt 54 2) $gris 0 1480 $W 100 "Center" "Portada"
Texto $p "Tamara  ·  Alejo Warner" (F $fTxt 60) $crema 0 1620 $W 100 "Center" "Portada"
Save $p "00_Portada"

# 2. Héroes
$p = New-Lamina "Héroes" "Personajes rigueados por partes (PSD Importer + 2D Animation): retrato y 6 habilidades cada uno"
Put $p "$L\Arponero.png" 120 340 1100 1150 "El Arponero"
Put $p "$L\Mangual.png" 1960 340 1100 1150 "El Mangual"
Put $p "$S\UI\Retratos\Arpon.png" 1260 340 380 380 "Retrato"
Put $p "$S\UI\Retratos\Mangual.png" 3100 340 380 380 "Retrato"
for ($i = 1; $i -le 6; $i++) {
  Put $p "$S\UI\Iconos\Arpon_$i.png" (120 + ($i - 1) * 300) 1600 260 260 ""
  Put $p "$S\UI\Iconos\Mangual_$i.png" (1960 + ($i - 1) * 300) 1600 260 260 ""
}
Texto $p "Iconos de habilidad" (F $fTxt 36) $crema 120 1880 0 0 "Near" "Iconos del Arponero"
Texto $p "Iconos de habilidad" (F $fTxt 36) $crema 1960 1880 0 0 "Near" "Iconos del Mangual"
Save $p "01_Heroes"

# 3. Enemigos
$p = New-Lamina "Enemigos" "Uno por zona: Bosque Profundo (Ciervo Hueco y Plañidera) y la Cripta (el Señor de la Cripta, jefe final)"
Put $p "$L\Ciervo.png" 120 340 1100 1500 "Ciervo Hueco"
Put $p "$L\Planidera.png" 1370 340 1100 1500 "La Plañidera"
Put $p "$L\Jefe.png" 2620 340 1100 1500 "Señor de la Cripta (jefe)"
Save $p "02_Enemigos"

# 4. Bocetos
if (Test-Path "$Root\Arte\Enemigos\Concepts\Comparativa_concepts.png") {
  $p = New-Lamina "Bocetos de enemigos" "Exploración de conceptos antes de elegir los diseños finales"
  Put $p "$Root\Arte\Enemigos\Concepts\Comparativa_concepts.png" 120 340 ($W - 240) 1600 ""
  Save $p "03_Bocetos"
}

# 5. Escenarios
$tmp = "$Root\Logs\laminas"
foreach ($z in "Bosque", "BosqueProfundo", "Cripta") {
  Compose @("$S\Fondos\${z}_Cielo.png", "$S\Fondos\${z}_Medio.png", "$S\Fondos\${z}_Suelo.png", "$S\Fondos\${z}_Frente.png") "$tmp\zona_$z.png"
}
$p = New-Lamina "Escenarios" "Collage fotográfico con filtros, en 4 capas que se repiten de costado (Cielo, Medio, Suelo, Frente)"
Put $p "$tmp\zona_Bosque.png" 120 330 1760 900 "Bosque"
Put $p "$tmp\zona_BosqueProfundo.png" 1960 330 1760 900 "Bosque Profundo"
Put $p "$tmp\zona_Cripta.png" 120 1320 1180 620 "Cripta"
Put $p "$S\Fondos\Sala_Cripta.png" 1360 1320 1180 620 "Sala de pelea de la Cripta"
Put $p "$S\Fondos\Bosque_Medio.png" 2600 1320 1120 620 "Capa Medio (transparente)"
Save $p "04_Escenarios"

# 6. Capas de un escenario
$p = New-Lamina "Capas del Bosque Profundo" "Cada zona se arma con 4 PNG de 1920×1080 que se mueven juntos al caminar"
$i = 0
foreach ($c in "Cielo", "Medio", "Suelo", "Frente") {
  $x = 120 + ($i % 2) * 1840; $y = 330 + [Math]::Floor($i / 2) * 900
  Put $p "$S\Fondos\BosqueProfundo_$c.png" $x $y 1760 800 $c; $i++
}
Save $p "05_Capas_Escenario"

# 7. Objetos interactuables
$p = New-Lamina "Objetos interactuables" "Dos estados cada uno: sin usar y usado. Se activan con E al pasar cerca"
$i = 0
foreach ($o in @(@("Cofre", "Cofre"), @("Altar", "Altar"), @("Fogata", "Fogata"))) {
  Put $p "$S\Objetos\$($o[0])_1.png" (120 + $i * 1240) 340 560 700 "$($o[1]): sin usar"
  Put $p "$S\Objetos\$($o[0])_2.png" (720 + $i * 1240) 340 560 700 "$($o[1]): usado"
  $i++
}
$i = 0
foreach ($m in "Posicion", "Cofre", "Pelea", "Altar", "Fogata", "Jefe") { Put $p "$S\UI\Mapa\$m.png" (120 + $i * 310) 1260 260 260 $m; $i++ }
Put $p "$S\sprite_sheet_fuego.png" 2040 1260 1680 560 "Fuego animado (hoja de sprites)"
Texto $p "Iconos del mapa" (F $fTxt 40) $gris 120 1190 0 0 "Near" "Iconos del mapa"
Save $p "06_Objetos"

# 8. Interfaz (kit)
$p = New-Lamina "Interfaz: kit de UI" "Botones con 4 estados, paneles con 9-slice, barras, deslizador, casilla y marcadores de combate"
$x = 120
foreach ($b in "normal", "encima", "presionado", "deshabilitado") { Put $p "$S\UI\Boton_$b.png" $x 340 820 300 "Botón $b"; $x += 880 }
Put $p "$S\UI\Panel.png" 120 760 700 700 "Panel"
Put $p "$S\UI\Barra_Marco.png" 880 760 900 160 "Barra de vida: marco"
Put $p "$S\UI\Barra_Relleno.png" 880 1000 900 160 "Barra de vida: relleno"
Put $p "$S\UI\Deslizador_Pista.png" 880 1240 900 120 "Deslizador"
Put $p "$S\UI\Deslizador_Manija.png" 1840 760 260 260 "Manija"
Put $p "$S\UI\Casilla_Vacia.png" 1840 1100 260 260 "Casilla"
Put $p "$S\UI\Casilla_Marcada.png" 2160 1100 260 260 "Marcada"
Put $p "$S\UI\Marcador_Turno.png" 2160 760 260 260 "Turno"
Put $p "$S\UI\Marcador_Objetivo.png" 2480 760 600 260 "Objetivo"
Put $p "$S\UI\HUD\Antorcha.png" 2480 1100 600 260 "Antorcha"
Put $p "$S\UI\HUD\Ronda.png" 3140 760 580 260 "Ronda"
Put $p "$S\UI\HUD\Boton_Chico.png" 3140 1100 580 260 "Botón chico"
Put $p "$S\UI\HUD\Habilidad_Seleccion.png" 120 1560 300 300 "Elegida"
Put $p "$S\UI\HUD\Habilidad_Oscurecido.png" 480 1560 300 300 "En recarga"
Put $p "$S\UI\HUD\Mapa_Seleccion.png" 840 1560 300 300 "Mapa"
Put $p "$S\UI\HUD\Estadisticas.png" 1200 1560 1000 300 "Estadísticas"
Put $p "$S\UI\HUD\Panel.png" 2260 1560 1460 300 "Panel de combate"
Save $p "07_Interfaz_Kit"

# 9. Pantallas
$p = New-Lamina "Pantallas" "Menú principal, victoria y derrota"
Put $p "$S\UI\Pantallas\Menu_Fondo.png" 120 340 1760 990 "Fondo del menú"
Put $p "$S\UI\Logo.png" 1960 340 1760 990 "Logo"
Put $p "$S\UI\Pantallas\Victoria.png" 120 1420 1180 560 "Victoria"
Put $p "$S\UI\Pantallas\Derrota.png" 1360 1420 1180 560 "Derrota"
Put $p "$S\UI\Retratos\Jefe.png" 2600 1420 560 560 "Retrato del jefe"
Put $p "$S\UI\Retratos\Planidera.png" 3200 1420 520 560 "Retrato Plañidera"
Save $p "08_Pantallas"
