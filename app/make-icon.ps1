Add-Type -AssemblyName System.Drawing

function New-RoundPath($x, $y, $w, $h, $r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    $p
}

function New-Pen($color, $width) {
    $pen = New-Object Drawing.Pen $color, $width
    $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
    $pen
}

function New-Point($x, $y) { New-Object Drawing.PointF $x, $y }

function Draw($size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([Drawing.Color]::Transparent)
    $g.ScaleTransform($size / 64.0, $size / 64.0)

    $tile = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Point 0 0), (New-Point 0 64), ([Drawing.ColorTranslator]::FromHtml('#3a4060')), ([Drawing.ColorTranslator]::FromHtml('#181a28'))
    $g.FillPath($tile, (New-RoundPath 0 0 64 64 15))

    $amber = New-Pen ([Drawing.ColorTranslator]::FromHtml('#ffb224')) 9
    $g.DrawLines($amber, [Drawing.PointF[]]@((New-Point 13 19), (New-Point 27 32), (New-Point 13 45)))

    $white = New-Pen ([Drawing.Color]::White) 7
    $g.DrawLine($white, 37, 20, 52, 20)
    $g.DrawLine($white, 40, 32, 48, 32)
    $g.DrawLine($white, 37, 44, 52, 44)

    $g.Dispose()
    $bmp
}

$imgs = 16, 24, 32, 48, 64, 256 | ForEach-Object {
    $ms = New-Object IO.MemoryStream
    (Draw $_).Save($ms, [Drawing.Imaging.ImageFormat]::Png)
    , @($_, $ms.ToArray())
}

$out = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$imgs.Count)
$offset = 6 + 16 * $imgs.Count
foreach ($i in $imgs) {
    $dim = if ($i[0] -ge 256) { 0 } else { $i[0] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$i[1].Length); $w.Write([uint32]$offset)
    $offset += $i[1].Length
}
foreach ($i in $imgs) { $w.Write([byte[]]$i[1]) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'app.ico'), $out.ToArray())
