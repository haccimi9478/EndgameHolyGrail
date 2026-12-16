$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Join-Path $PSScriptRoot 'Councillor'
New-Item -ItemType Directory -Force -Path "$root/Cards" | Out-Null
$cards=Get-Content "$root/Deck.json" -Raw | ConvertFrom-Json
$src=@([Drawing.Image]::FromFile("$root/A.png"),[Drawing.Image]::FromFile("$root/B.png"))
function FillBox($color,$x,$y,$w,$h){
 $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($color))
 $g.FillRectangle($brush,$x,$y,$w,$h)
 $brush.Dispose()
}
function Caption($value,$size,$color,$x,$y,$w,$h){
 $font=[Drawing.Font]::new('Microsoft YaHei',$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($color))
 $format=[Drawing.StringFormat]::new()
 $format.Alignment='Center'
 $format.LineAlignment='Center'
 $g.DrawString($value,$font,$brush,[Drawing.RectangleF]::new($x,$y,$w,$h),$format)
 $brush.Dispose();$font.Dispose();$format.Dispose()
}
$ink='#12213B'
$paper='#FFF7E4'
$gold='#F6BE54'
$blue='#50D8FA'
$all=[Drawing.Bitmap]::new(1600,1470)
$sheet=[Drawing.Graphics]::FromImage($all)
$sheet.Clear([Drawing.ColorTranslator]::FromHtml($ink))
$order=0
foreach($c in $cards){
 $i=$c[1];$j=$i%9;$img=$src[[int]($i -ge 9)]
 $unit=$img.Width/3
 $x=[int](($j%3)*$unit)+4
 $y=[int]([math]::Floor($j/3)*$unit)+4
 $art=[Drawing.Rectangle]::new($x,$y,($unit-8),($unit-8))
 $a=[Drawing.Bitmap]::new(600,900)
 $g=[Drawing.Graphics]::FromImage($a)
 $g.TextRenderingHint='AntiAliasGridFit'
 $g.InterpolationMode='HighQualityBicubic'
 $mode=if($c[0] -in 4,7,8){'共通'}elseif($i -in 2,4,6,10,11){'炮形态'}else{'锤形态'}
 $tone=if($mode -eq '共通'){'#B5B2FE'}elseif($mode -eq '炮形态'){$blue}else{$gold}
 FillBox $ink 0 0 600 900
 FillBox $tone 9 9 582 882
 FillBox $ink 13 13 574 874
 $g.DrawImage($img,[Drawing.Rectangle]::new(22,22,556,556),$art,[Drawing.GraphicsUnit]::Pixel)
 FillBox $ink 22 22 144 50
 Caption ('0'+$c[0]+'   /   '+$mode) 20 $tone 22 22 144 50
 FillBox $tone 420 22 158 50
 Caption $c[3] 24 $ink 420 22 158 50
 FillBox $tone 22 574 556 5
 Caption $c[2] 42 $paper 20 579 560 77
 FillBox $paper 22 656 556 164
 Caption $c[4] 28 $ink 45 659 510 157
 Caption $c[5] 25 $tone 22 820 556 64
 $a.Save("$root/Cards/$i.png",[Drawing.Imaging.ImageFormat]::Png)
 $sheet.DrawImage($a, [Drawing.Rectangle]::new((12+($order%5)*318),(10+[math]::Floor($order/5)*488),304,456))
 $g.Dispose();$a.Dispose();$order++
}
$sheet.DrawImage($src[1],[Drawing.Rectangle]::new(1000,968,456,456),[Drawing.Rectangle]::new(1028,516,504,504),[Drawing.GraphicsUnit]::Pixel)
$all.Save("$root/Overview.png",[Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose();$all.Dispose()
foreach($img in $src){$img.Dispose()}
