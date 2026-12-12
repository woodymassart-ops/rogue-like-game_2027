param([string]$OutDir = (Split-Path -Parent $MyInvocation.MyCommand.Path))
# Essai v2 : proportions toon façon Celeste (grosse tête, petit corps, grands yeux brillants).
Add-Type -AssemblyName System.Drawing
function New-Pal([string]$spec, $base=$null) { $h = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal); if ($base) { foreach($k in $base.Keys){ $h[$k]=$base[$k] } }; foreach($p in $spec.Split(';')){ if($p){ $kv=$p.Split('='); $h[$kv[0]]=$kv[1] } }; return $h }
function New-Grid { $g = New-Object 'char[,]' 32,32; for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){$g[$x,$y]='.'}}; return ,$g }
function Add-Layer($grid, [string[]]$rows, [int]$ox=0, [int]$oy=0, $remap=$null) {
  for($y=0;$y -lt $rows.Length;$y++){ $r=$rows[$y]; for($x=0;$x -lt $r.Length;$x++){ $c=[string]$r[$x]; if($c -eq '.' -or $c -eq ' '){continue}; if($remap -and $remap.ContainsKey($c)){ $c=$remap[$c] }; $px=$x+$ox; $py=$y+$oy; if($px -ge 0 -and $px -lt 32 -and $py -ge 0 -and $py -lt 32){ $grid[$px,$py]=[char]$c } } }
}
function Save-Sprite($grid, $pal, [string]$path, [int]$scale) {
  $bmp = New-Object Drawing.Bitmap (32*$scale),(32*$scale); $gr=[Drawing.Graphics]::FromImage($bmp); $gr.Clear([Drawing.Color]::Transparent)
  for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){ $c=[string]$grid[$x,$y]; if($c -eq '.'){continue}; $b=New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($pal[$c])); $gr.FillRectangle($b,$x*$scale,$y*$scale,$scale,$scale); $b.Dispose() }}
  $gr.Dispose(); $bmp.Save($path,[Drawing.Imaging.ImageFormat]::Png); return $bmp
}
$common = New-Pal "k=#1b1028;s=#ffd8b8;S=#f0a888;e=#2a1a40;i=#ffffff;p=#ff8aa0;m=#c04060;g=#ffc83c;G=#d08a20;b=#4a2c2a;M=#7a3a44"

# Gabarit humain toon (tête 11 px, corps 8 px). w/W = cheveux, n/N = tenue.
$hero = @(
".....kkkkkk.....",
"...kkwwwwwwkk...",
"..kwwwwwwwwwwk..",
".kwwwwwwwwwwwwk.",
".kwwWwwwwwwWwwk.",
"kwwWwwwwwwwwWwwk",
"kwWwsssssssswWwk",
"kwWsiessssiesWwk",
"kwWseesssseesWwk",
"kwWpsssmmssspWwk",
"kwWwksssssskwWwk",
"kwWwkkgnngkkwWwk",
"kwWknnngGnnnkWwk",
".kWknNngGnNnkWk.",
"..ksknngGnnkSk..",
"...kggggggggk...",
"...knnnkknnnk...",
"...kbbbk.kbbbk..",
"...kkkkk.kkkkk.."
)
# Gabarit masculin : sourcils épais, yeux plus étroits, pas de joues roses, mâchoire carrée, épaules larges.
$heroM = @(
".....kkkkkk.....",
"...kkwwwwwwkk...",
"..kwwwwwwwwwwk..",
".kwwwwwwwwwwwwk.",
".kwwWwwwwwwWwwk.",
"kwwWwwwwwwwwWwwk",
"kwWwswwsswwswWwk",
"kwWsBBssssBBsWwk",
"kwWsiessssiesWwk",
"kwWsssssssssSWwk",
"kwWssssMMsssSWwk",
"kwWwkSSSSSSkwWwk",
"kWknnnngGnnnnkWk",
"kWknNnngGnnNnkWk",
".kskNnngGnnNksk.",
"..kkggggggggkk..",
"...knnnkknnnk...",
"...kbbbk.kbbbk..",
"...kkkkk.kkkkk.."
)
$lance = @(".L.","LLL",".l.",".l.",".l.",".l.",".l.",".l.",".l.")
$sword = @("....xX","...xXx","..xXx.",".kXx..","kGk...",".k....")

$peikko = @(
".....kkkkkk.....",
"...kkhhhhhhkk...",
"..khhhhhhhhhhk..",
".khhhhhhhhhhhhk.",
".khhHHHHHHHHhhk.",
"khhHmmmmmmmmHhhk",
"khHmEEEmmEEEmHhk",
"khHmEieEEieEmHhk",
"khHmEeeEEeeEmHhk",
"khHmmEEmmEEmmHhk",
".khHmmmmmmmmHhk.",
"..kkhhhhhhhhkk..",
"..kCCCcecCCCk...",
".kOkCcCCCCcCkCk.",
"kOoOkCCCCCCkkCk.",
".kOkCCCCCCCCk...",
"...kHHkkkkHHk...",
"...kccHk.kHcck..",
"...kkkkk.kkkkk.."
)
$turret = @(".kkkkk.","kttttk.","ktrRtk.","kTTTTk.",".kkkk..",".kt.tk.","kk...kk")

$palAuron = New-Pal "w=#eef2ff;W=#a8b4d8;n=#2c3e8c;N=#1a2458;l=#d8e4ff;L=#7ae8ff;B=#5a6488" $common
$palDag   = New-Pal "w=#ffe066;W=#e0a030;n=#fff8ee;N=#d8ccb8;x=#fffbd0;X=#ffd23c;B=#a86a20" $common
$palDor   = New-Pal "w=#3a2c52;W=#20182e;n=#3c2c5c;N=#22183a;s=#e8d0d8;S=#c0a0b8;x=#e2b8ff;X=#a060f0;G=#7040b0;g=#9a60e0;v=#b080ff;B=#120a1c" $common
$palPei   = New-Pal "h=#8a5a3a;H=#5c3a26;m=#2c2838;E=#e0a848;e=#58d8ff;C=#a87850;c=#e0a060;O=#c0f0ff;o=#40a0ff;t=#9a8070;T=#6a5448;r=#ff7a30;R=#ffe0a0" $common

$sprites = @()
$g = New-Grid; Add-Layer $g $heroM 8 11; Add-Layer $g $lance 3 12; Add-Layer $g $lance 26 12; $sprites += ,@('Auron',$g,$palAuron)
$g = New-Grid; Add-Layer $g $peikko 6 11; Add-Layer $g $turret 23 23; $sprites += ,@('Peikko',$g,$palPei)
$g = New-Grid; Add-Layer $g $heroM 8 11; Add-Layer $g $sword 22 20; $sprites += ,@('Dagslys',$g,$palDag)
$g = New-Grid; Add-Layer $g @("v......v","........","..v.....",".......v","v.......") 6 12; Add-Layer $g $heroM 8 11; Add-Layer $g $sword 22 20; $sprites += ,@('Dorchadas',$g,$palDor)
$palFem = New-Pal "w=#ff7a9c;W=#d04a78;n=#3aa88a;N=#226a5a" $common
$g = New-Grid; Add-Layer $g $hero 8 11; $sprites += ,@('Exemple F',$g,$palFem)

$scale=10; $sheet = New-Object Drawing.Bitmap (5*32*$scale + 6*40), (32*$scale + 110)
$gs=[Drawing.Graphics]::FromImage($sheet); $gs.Clear([Drawing.ColorTranslator]::FromHtml('#3a2f5a'))
$font = New-Object Drawing.Font 'Segoe UI', 22, ([Drawing.FontStyle]::Bold); $i=0
foreach($s in $sprites){ $n=$s[0]; (Save-Sprite $s[1] $s[2] (Join-Path $OutDir "$($n.ToLower())-toon-32.png") 1).Dispose(); $big=Save-Sprite $s[1] $s[2] (Join-Path $OutDir "$($n.ToLower())-toon-x10.png") $scale; $x=40+$i*(32*$scale+40); $gs.DrawImage($big,$x,30); $big.Dispose(); $gs.DrawString($n,$font,[Drawing.Brushes]::Gold,$x+100,32*$scale+50); $i++ }
$gs.Dispose(); $sheet.Save((Join-Path $OutDir 'aventuriers-dores-toon.png'),[Drawing.Imaging.ImageFormat]::Png); $sheet.Dispose(); "ok"
