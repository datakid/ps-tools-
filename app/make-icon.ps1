Add-Type -AssemblyName System.Drawing

function New-Brush($hex) { New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex)) }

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

function New-Pen($width) {
    $pen = New-Object Drawing.Pen ([Drawing.Color]::White), $width
    $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
    $pen
}

function Draw($size) {
    $bmp = New-Object Drawing.Bitmap $size, $size
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([Drawing.Color]::Transparent)
    $g.ScaleTransform($size / 64.0, $size / 64.0)

    $blue = New-Brush '#2f76e8'
    $dark = New-Brush '#1d63d8'
    $white = [Drawing.Brushes]::White

    $g.FillPath($blue, (New-RoundPath 0 0 64 64 12))
    $g.FillEllipse($white, 16, 15, 30, 30)
    foreach ($angle in 0, 45, 90, 135, 180, 225, 270, 315) {
        $state = $g.Save()
        $g.TranslateTransform(31, 30)
        $g.RotateTransform($angle)
        $g.TranslateTransform(-31, -30)
        $g.FillPath($white, (New-RoundPath 27.5 10 7 9 2))
        $g.Restore($state)
    }
    $g.FillEllipse($dark, 21, 20, 20, 20)

    $pen = New-Pen 2.6
    $g.DrawLines($pen, [Drawing.PointF[]]@(
        (New-Object Drawing.PointF 25.5, 26),
        (New-Object Drawing.PointF 29.5, 30),
        (New-Object Drawing.PointF 25.5, 34)))
    $g.DrawLine($pen, 32, 34, 37.5, 34)

    $g.FillEllipse($blue, 42.5, 42.5, 11, 11)
    $g.DrawEllipse((New-Pen 3.2), 42.5, 42.5, 11, 11)
    $g.DrawLine((New-Pen 3.6), 52, 52, 56.5, 56.5)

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
