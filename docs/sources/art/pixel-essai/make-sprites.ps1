param([string]$OutDir)
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null

function New-Grid { $g = New-Object 'char[,]' 32,32; for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){$g[$x,$y]='.'}}; return ,$g }
function Add-Layer($grid, [string[]]$rows, [int]$ox=0, [int]$oy=0, [hashtable]$remap=$null) {
  for($y=0;$y -lt $rows.Length;$y++){ $r=$rows[$y]; for($x=0;$x -lt $r.Length;$x++){ $c=$r[$x]; if($c -eq '.' -or $c -eq ' '){continue}; if($remap -and $remap.ContainsKey([string]$c)){ $c=[char]$remap[[string]$c] }; $px=$x+$ox; $py=$y+$oy; if($px -ge 0 -and $px -lt 32 -and $py -ge 0 -and $py -lt 32){ $grid[$px,$py]=$c } } }
}
function New-Pal([string]$spec, $base=$null) { $h = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal); if ($base) { foreach($k in $base.Keys){ $h[$k]=$base[$k] } }; foreach($p in $spec.Split(';')){ if($p){ $kv=$p.Split('='); $h[$kv[0]]=$kv[1] } }; return $h }
function Save-Sprite($grid, [hashtable]$pal, [string]$path, [int]$scale) {
  $bmp = New-Object Drawing.Bitmap (32*$scale),(32*$scale)
  $gr=[Drawing.Graphics]::FromImage($bmp); $gr.Clear([Drawing.Color]::Transparent)
  for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){ $c=[string]$grid[$x,$y]; if($c -eq '.'){continue}; $col=[Drawing.ColorTranslator]::FromHtml($pal[$c]); $b=New-Object Drawing.SolidBrush $col; $gr.FillRectangle($b,$x*$scale,$y*$scale,$scale,$scale); $b.Dispose() }}
  $gr.Dispose(); $bmp.Save($path,[Drawing.Imaging.ImageFormat]::Png); return $bmp
}

$common = New-Pal "k=#1a1420;s=#f0c8a0;S=#c8906c;g=#e0b040;G=#a07020"

# ---------- Auron ----------
$auron = @(
"................................",
"...L.........................L..",
"..LLL.......kkkkkkkk........LLL.",
"...l.......kwwwwwwwwk........l..",
"...l......kwwwwwwwwwwk.......l..",
"...l......kwwsssssswwk.......l..",
"...l......kwsksssskswk.......l..",
"...l......kwssssssssWk.......l..",
"...l......kwWssSSssWWk.......l..",
"...l.......kwWssssWwk........l..",
"...l......kwwkkSSkkwwk.......l..",
"...l.....kgwnngggnnwgk.......l..",
"...l....knnwnnngGnnnwnnk.....l..",
"...l...knNnwnnngGnnnwnNnk....l..",
"...l...knNkwnnngGnnnwkNnk....l..",
"...l...ksSknnnngGnnnnkSsk....l..",
"...l....kk.kgggggggggk.kk....l..",
"...l.......knnnnGnnnnk.......l..",
"...l......knNnnnGnnnNnk......l..",
"...l......knNnnnGnnnNnk......l..",
"...l.....knNNnnnGnnnNNnk.....l..",
".........kgnNnnkkknnNngk........",
".........kgggk.kNk.kgggk........",
"...........kbbk...kbbk..........",
"...........kbgk...kgbk..........",
"...........kbbk...kbbk..........",
"..........kbbbk...kbbbk.........",
"..........kkkkk...kkkkk........."
)
$palAuron = New-Pal "w=#d8dce8;W=#9aa3b8;n=#24305a;N=#141b33;b=#3a2a20;l=#c0c8d8;L=#9fe8ff" $common

# ---------- Peikko ----------
$peikko = @(
"................................",
"................................",
"................................",
"................................",
"................................",
"................................",
"................................",
"................................",
"..............kkk...............",
".............khhhk..............",
"............khhhhhk.............",
"...........khhhhhhhk............",
"..........khhHHHHHhhk...........",
"..........khHmmmmmHhk...........",
"..........khmEEmEEmhk...........",
"..........khmeEmeEmhk...........",
"..........khHmmmmmHhk...........",
"..........kCChhhhhCCk...........",
".......kOk.kCCcecCCk.k..........",
"......kOoOkkCCcccCCkkCk.........",
".......kokkCCCCCCCCkCCk.........",
"..........kCcCCCCcCk.k..........",
"..........kCcCCCCcCk............",
"..........kCCCCCCCCk............",
"...........kHHkkHHk.............",
"...........kccHkcck.............",
"..........kHHHkkHHHk............",
"..........kkkkkkkkkk............"
)
$turret = @(
" kkkkk",
"ktttttk",
"kttrRtk",
"ktTTTtk",
" kkkkk",
"  ktk",
" kt.tk",
"kk...kk"
)
$palPeikko = New-Pal "h=#6b4a30;H=#4a3020;m=#2a2a30;e=#4fc8ff;E=#b08040;c=#c08040;C=#7a5838;o=#3a8cff;O=#a8e0ff;t=#7a6050;T=#55402f;r=#ff7a30;R=#ffd0a0" $common

# ---------- Gabarit chevalier (Dagslys / Dorchadas) ----------
$knight = @(
"................................",
"................................",
"................................",
"...........kkkkkkkk.............",
"..........kyyYyyyyYyyk..........",
"..........kyYssssssYyk..........",
"..........kysksssskSyk..........",
"..........kyssssssssYk..........",
"..........kYyssSSssyYk..........",
"...........kYssssssYk...........",
"..........kgaakkkkaagk..........",
".........kaaaagggaaaaak.........",
"........kaAaaagggaaaAak.........",
"........kaAaagaGagaaAak.........",
"........kaAkaaaGaaakAak.........",
"........ksSkaaaGaaaksSk.........",
".........kk.kgggggggk.kk........",
"...........kaaaGaaaak...........",
"..........kaAaaGaaaAak..........",
"..........kaAaaGaaaAak..........",
".........kaAAaaGaaaAAak.........",
".........kgaAaakkkaaAgk.........",
".........kgggkkkkkkkgggk........",
"...........kAAk...kAAk..........",
"...........kAgk...kgAk..........",
"...........kAAk...kAAk..........",
"..........kGGGk...kGGGk.........",
"..........kkkkk...kkkkk........."
)
$sword = @(
".......xX",
"......xXx",
".....xXx.",
"....xXx..",
"...xXx...",
"..xXx....",
".kXx.....",
"kGk......",
".k......."
)
$palDag = New-Pal "y=#f0c850;Y=#c09030;a=#f0eee8;A=#bdb8ae;x=#fff6c0;X=#ffd040" $common
# Dorchadas : même gabarit, couleurs sombres, ombre violette
$remapDor = New-Pal "y=d;Y=D;a=D;A=d;g=V;G=v;x=P;X=p"
$palDor = New-Pal "d=#1c1824;D=#342c44;v=#7a4ab0;V=#4a2c70;p=#d0a0ff;P=#8a50d0;s=#d8c0b0;S=#a08878;w=#5a3a8a" $common
$wisps = @(
"..........w.........w...",
"........w...............",
"......w.................",
"................w.......",
".....w...............w..",
"........................",
"....w..................w",
"........................",
".....w.................w",
"........................",
"......w...............w.",
"........................",
"....w...................",
"........................",
".......w..............w."
)

$sprites = @()
$g = New-Grid; Add-Layer $g $auron; $sprites += ,@('Auron', $g, $palAuron)
$g = New-Grid; Add-Layer $g $peikko; Add-Layer $g $turret 23 20; $sprites += ,@('Peikko', $g, $palPeikko)
$g = New-Grid; Add-Layer $g $knight; Add-Layer $g $sword 22 7; $sprites += ,@('Dagslys', $g, $palDag)
$g = New-Grid; Add-Layer $g $wisps 4 6; Add-Layer $g $knight 0 0 $remapDor; Add-Layer $g $sword 22 7 $remapDor; $sprites += ,@('Dorchadas', $g, $palDor)

$scale = 10
$sheet = New-Object Drawing.Bitmap (4*32*$scale + 5*40), (32*$scale + 110)
$gs = [Drawing.Graphics]::FromImage($sheet); $gs.Clear([Drawing.ColorTranslator]::FromHtml('#2b2233'))
$font = New-Object Drawing.Font 'Segoe UI', 22, ([Drawing.FontStyle]::Bold)
$i = 0
foreach ($s in $sprites) {
  $name=$s[0]; Save-Sprite $s[1] $s[2] (Join-Path $OutDir "$($name.ToLower())-32.png") 1 | ForEach-Object { $_.Dispose() }
  $big = Save-Sprite $s[1] $s[2] (Join-Path $OutDir "$($name.ToLower())-x10.png") $scale
  $x = 40 + $i*(32*$scale + 40)
  $gs.DrawImage($big, $x, 30); $big.Dispose()
  $gs.DrawString($name, $font, [Drawing.Brushes]::Gold, $x + 100, 32*$scale + 50)
  $i++
}
$gs.Dispose(); $sheet.Save((Join-Path $OutDir 'aventuriers-dores-pixel.png'), [Drawing.Imaging.ImageFormat]::Png); $sheet.Dispose()
"ok"
