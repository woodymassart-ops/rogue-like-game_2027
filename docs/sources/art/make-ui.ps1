$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$folder = [IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot '../../../Assets/_Project/Art/UI/Resources/Manor'))
function Save-Art($name) {
    $bmp.Save((Join-Path $folder.FullName "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
function Paint-Pixel($x,$y,$hex) {
    $bmp.SetPixel($x,$y,[Drawing.ColorTranslator]::FromHtml("#$hex"))
}
$icons = @{
    Light='ffbb35 ...X... ..XXX.. .XXOXX. XXOOOXX .XXOXX. ..XXX.. ...X...'
    Veil='ba92ff XX...XX XOX.XOX .XXOXX. X.XOX.X X.XOX.X .X.O.X. ..XXX..'
    Heart='ff5376 .XX.XX. XOOXXXX XOXXXXX XXXXXXX .XXXXX. ..XXX.. ...X...'
    Sword='83dfff .....OO ....OXO ...OXO. X.OXO.. .XXO... .XXX... O..X...'
    Shield='589eff ...O... OOOOOOO OXXOXXO OXXOXXO .OXOXO. ..OOO.. ...O...'
    Mana='37baff ...X... ...X... ..XXX.. .XOXXX. XOXXXXX XOXXXXX .XXXXX.'
    Earth='f99752 ...XX.. ..XOX.. .XOXXX. .XXXXXX XXX.OXX XX.OOXX XXXXXXX'
    Void='bf77ff ..XXX.. .X...X. X..O..X X.OOO.X X..O..X .X...X. ..XXX..'
    Celestial='ffda6d ...X... X..O..X .XOOOX. XOOOOOX .XOOOX. X..O..X ...X...'
    Abyssal='39dfdf .X...X. X.X.X.X ...X... .X...X. X.X.X.X ...X... .......'
    Flame='ff6a35 ...X... ..XX... ..XXX.X X.XXXXX XXXOXXX .XOOOX. ..OOO..'
    Nature='81eb69 ....XXX ..XXXOX .XXXOXX .XXOXXX .XOXXX. .OXX... X......'
    Rarity='ffce66 ...O... ...O... XXOOOXX .XOOOX. ..XXX.. .XX.XX. .X...X.'
}
foreach ($name in $icons.Keys) {
    $bmp = [Drawing.Bitmap]::new(10,10)
    $rows = $icons[$name].Split(' ')
    foreach ($pass in 0,1) {
        foreach ($y in 1..7) {
            foreach ($x in 1..7) {
                $c = $rows[$y][$x-1]
                if ($c -eq '.') {continue}
                if (!$pass) {
                    foreach ($i in -1..1) { foreach ($j in -1..1) { Paint-Pixel ($x+$i) ($y+$j+1) '100e26' } }
                } elseif ($c -eq 'O') { Paint-Pixel $x $y 'fffada' }
                else { Paint-Pixel $x $y $rows[0] }
            }
        }
    }
    Save-Art $name
}
$frames = @{
    Panel='efb661 1b2045 343967'
    Rest='729bc9 304779 486498'
    Hover='8bfff6 405e99 568ac0'
    Down='ffbf54 222343 171634'
    Enemy='aa577b 402543 603457'
    Common='9acfea 1d2b50 36416d'
    Uncommon='53e4bf 163453 245675'
    Rare='e28aff 362557 624087'
}
foreach ($name in $frames.Keys) {
    $bmp = [Drawing.Bitmap]::new(24,24)
    $colors = $frames[$name].Split(' ')
    foreach ($y in 0..23) { foreach ($x in 0..23) {
        $a = [math]::Min($x,23-$x)
        $b = [math]::Min($y,23-$y)
        $d = [math]::Min($a,$b)
        if ($a+$b -lt 4) {continue}
        $color = $colors[1]
        if ($d -eq 0 -or $a+$b -lt 6 -or $y -ge 21) {$color='0e0c26'}
        elseif ($d -le 2 -or $a+$b -lt 9) {$color=$colors[0]}
        elseif ($y -lt 6) {$color=$colors[2]}
        if ($a -eq 4 -and $b -eq 4) {$color='fff8ba'}
        Paint-Pixel $x $y $color
    }}
    Save-Art $name
}
$bmp = [Drawing.Bitmap]::new(320,180)
$g = [Drawing.Graphics]::FromImage($bmp)
function Draw-Block($x,$y,$w,$h,$hex) {
    $brush = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$hex"))
    $g.FillRectangle($brush,[int]$x,[int]$y,[int]$w,[int]$h)
    $brush.Dispose()
}
foreach ($y in 0..179) {
    $t = [math]::Min(1.0,[math]::Floor($y/4)/32)
    Draw-Block 0 $y 320 1 ('{0:x2}{1:x2}{2:x2}' -f [int](18+112*$t),[int](16+42*$t),[int](58+86*$t))
}
foreach ($i in 1..100) { Draw-Block (($i*113)%320) (($i*$i*7)%91) 1 1 'ffe4b2' }
foreach ($y in -16..16) {
    $r = [int][math]::Sqrt(256-$y*$y)
    Draw-Block (160-$r) (29+$y) (2*$r+1) 1 'fff0ba'
}
foreach ($x in 18,74,246,302) {
    Draw-Block ($x-16) 56 33 90 '201942'
    foreach ($i in 0..19) { Draw-Block ($x-$i) (18+2*$i) (2*$i+1) 2 '151532' }
    Draw-Block $x 10 1 12 '151532'
    Draw-Block ($x+1) 11 7 4 'b64c72'
    Draw-Block ($x-18) 58 37 2 '694782'
    foreach ($y in 66,95) { foreach ($offset in -10,0,10) {
        $u = $x+$offset
        Draw-Block ($u-3) $y 7 17 '473060'
        Draw-Block ($u-2) ($y+2) 5 14 'ff995e'
        Draw-Block ($u-1) $y 3 12 'ffe592'
        Draw-Block $u $y 1 16 '39224e'
        Draw-Block ($u-3) ($y+6) 7 1 '39224e'
    }}
}
Draw-Block 0 135 320 45 '161631'
foreach ($i in 0..15) {
    Draw-Block ($i*22) 120 7 15 '161631'
    Draw-Block ($i*22-1) 119 9 2 '65407e'
    Draw-Block 0 (137+$i*$i) 320 1 '332551'
}
Draw-Block 0 124 320 2 '161631'
$g.Dispose()
Save-Art 'Night'
