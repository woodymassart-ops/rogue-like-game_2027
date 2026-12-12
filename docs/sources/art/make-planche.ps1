# Depuis la racine du dépôt, dans une nouvelle session Windows PowerShell.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = Get-Content -Raw -Encoding UTF8 Assets/_Project/Editor/PrototypePixelArt.cs
Add-Type -TypeDefinition ($source + @"
public static class Preview {
    public static Dictionary<string, RogueLikeGame.EditorTools.PrototypePixelArt> Render() {
        return RogueLikeGame.EditorTools.PrototypePixelArt.Draw();
    }
}
"@).Replace('internal sealed class', 'public sealed class')
$art = [Preview]::Render()
$folder = 'Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits'
New-Item -ItemType Directory -Force $folder | Out-Null
$names = @{peikko='Peikko'}
$db = Get-Content -Raw Assets/_Project/Data/Prototype/GameDatabase.asset
foreach ($asset in Get-ChildItem Assets/_Project/Data/Prototype/*.asset) {
    $data = Get-Content -Encoding UTF8 -Raw $asset.FullName
    if ($data -notmatch 'Data.UnitData\r?\n') { continue }
    $guid = (Select-String '^guid: (.+)' ($asset.FullName+'.meta')).Matches.Groups[1].Value
    if (!$db.Contains($guid)) { continue }
    $id = [regex]::Match($data,'<Id>k__BackingField: (\S+)').Groups[1].Value
    if (!$art.ContainsKey($id)) { throw $id }
    $label = [regex]::Match($data,'<DisplayName>k__BackingField: (.+)').Groups[1].Value.Trim()
    $names[$id] = [regex]::Unescape($label.Trim('"'))
}
$sheet = New-Object Drawing.Bitmap 1440,2060
$g = [Drawing.Graphics]::FromImage($sheet)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#302649'))
$font = New-Object Drawing.Font 'Segoe UI',13,([Drawing.FontStyle]::Bold)
$title = New-Object Drawing.Font 'Segoe UI',18,([Drawing.FontStyle]::Bold)
function Write-Label($label,$x,$y,$face,$brush) {
    $width = $g.MeasureString($label,$face).Width
    $g.DrawString($label,$face,$brush,($x-$width/2),$y)
}
$groups = @(
    @{title='AVENTURIERS  /  UNITÉS'; top=0; ids='auron peikko dagslys dorchadas brok haraald thierry ignaf nox crocs brikk miguel'},
    @{title='MANOIR  /  INVOCATIONS'; top=524; ids='guerrier archer slime petit-slime alchimiste spectre pion tour fou rejeton objet-anime'},
    @{title='ÉLITES'; top=1048; ids='guerrier-elite archer-elite slime-elite petit-slime-elite spectre-elite alchimiste-elite pion-elite tour-elite fou-elite'},
    @{title='MANOIR  /  BOSS'; top=1572; ids='ysold varimas'}
)
$seen = @{}
foreach ($group in $groups) {
    $ids = $group.ids.Split(' ')
    Write-Label $group.title 720 ($group.top+16) $title ([Drawing.Brushes]::Gold)
    $index = 0
    foreach ($id in $ids) {
        $size = $art[$id].Size
        $columns = if ($size -eq 64) {2} else {6}
        $row = [Math]::Floor($index/$columns)
        $count = [Math]::Min([int]$columns,[int]($ids.Length-$row*$columns))
        $cx = 720 + (($index%$columns)-($count-1)/2)*(240*$size/32)
        $y = $group.top+48+232*$row
        $index++
        $seen[$id]=$true
        $hashes = @{}
        foreach ($pose in 0..4) {
            $pixels = $art[$id].Frame($pose)
            $bmp = New-Object Drawing.Bitmap $size,$size
            for ($v=0; $v -lt $size; $v++) {
                for ($u=0; $u -lt $size; $u++) {
                    $rgb = $pixels[$u,$v]
                    if (!$rgb) {continue}
                    $color = [Drawing.Color]::FromArgb(-16777216 -bor $rgb)
                    $bmp.SetPixel($u,$v,$color)
                    if ($pose -eq 0) {
                        $brush = New-Object Drawing.SolidBrush $color
                        $g.FillRectangle($brush,($cx-3*$size+6*$u),($y+6*$v),6,6)
                        $brush.Dispose()
                    }
                }
            }
            $path = Join-Path $PWD "$folder/${id}_$pose.png"
            $bmp.Save($path,[Drawing.Imaging.ImageFormat]::Png)
            $bmp.Dispose()
            $hashes[(Get-FileHash $path).Hash]=$true
        }
        if ($hashes.Count -ne 5) {throw "Poses identiques : $id"}
        $label = $names[($id -replace '-elite$','')]
        if (!$label) {throw "Nom absent : $id"}
        Write-Label $label $cx ($y+6*$size+2) $font ([Drawing.Brushes]::White)
    }
}
if ($seen.Count -ne $art.Count) {throw 'Planche incomplète'}
$sheet.Save("$PWD/docs/sources/art/planche-prototype.png",[Drawing.Imaging.ImageFormat]::Png)
New-Item -ItemType Directory -Force Logs | Out-Null
$thumb = New-Object Drawing.Bitmap $sheet,720,1030
$thumb.Save("$PWD/Logs/toon-preview.png",[Drawing.Imaging.ImageFormat]::Png)
$thumb.Dispose()
$g.Dispose()
$sheet.Dispose()
$font.Dispose()
$title.Dispose()
"$($names.Count) personnages, $($art.Count) séries de cinq poses"
