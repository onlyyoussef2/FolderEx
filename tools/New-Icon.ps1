$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $repo 'assets'
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
$outPath = Join-Path $outDir 'app.ico'

$sizes = @(16, 24, 32, 48, 64, 128, 256)

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $bg    = [System.Drawing.Color]::FromArgb(255, 14, 15, 19)
    $bgHi = [System.Drawing.Color]::FromArgb(255, 32, 34, 42)
    $accent = [System.Drawing.Color]::FromArgb(255, 124, 156, 255)
    $accent2= [System.Drawing.Color]::FromArgb(255, 91, 231, 196)
    $pad    = [int]($size * 0.05)
    $rect   = New-Object System.Drawing.Rectangle(0, 0, $size, $size)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $r = [int]($size * 0.22)
    $d = $r * 2
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($size - $d, 0, $d, $d, 270, 90)
    $path.AddArc($size - $d, $size - $d, $d, $d, 0, 90)
    $path.AddArc(0, $size - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($size, $size)), $bg, $bgHi)
    $g.FillPath($brush, $path)

    $fw = [int]($size * 0.66); $fh = [int]($size * 0.50)
    $fx = [int](($size - $fw) / 2); $fy = [int]($size * 0.30)
    $fr = [int]($size * 0.06)
    $folder = New-Object System.Drawing.Rectangle($fx, $fy, $fw, $fh)
    $fb = New-Object System.Drawing.SolidBrush($accent)
    $g.FillRectangle($fb, $fx, $fy + $fr, $fw, $fh - $fr)
    $g.FillRectangle($fb, $fx, $fy + $fr, [int]($fw * 0.45), [int]($fh * 0.28))

    $pw = [int]($size * 0.50); $ph = [int]($size * 0.20)
    $px = [int](($size - $pw) / 2); $py = [int]($size * 0.22)
    $pb = New-Object System.Drawing.SolidBrush($accent2)
    $g.FillRectangle($pb, $px, $py + [int]($fr * 0.6), $pw, $ph)

    $pen = New-Object System.Drawing.SolidBrush($accent2)
    $g.FillRectangle($pen, $fx, [int]($fy + $fh * 0.72), $fw, [Math]::Max(1, [int]($size * 0.02)))

    $g.SetClip($path)
    $g.ResetClip()

    $g.Dispose()
    return $bmp
}

$blobs = @()
foreach ($s in $sizes) {
    $b = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $blobs += ,@($s, $ms.ToArray())
    $b.Dispose()
}

$fs = [System.IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$blobs.Count)

$offset = 6 + (16 * $blobs.Count)
foreach ($entry in $blobs) {
    $sz  = $entry[0]
    $len = $entry[1].Length
    $dim = if ($sz -ge 256) { 0 } else { [byte]$sz }
    $bw.Write([byte]$dim)
    $bw.Write([byte]$dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$len)
    $bw.Write([uint32]$offset)
    $offset += $len
}
foreach ($entry in $blobs) { $bw.Write($entry[1]) }
$bw.Flush(); $bw.Close()

Write-Host "icon -> $outPath ($([math]::Round((Get-Item $outPath).Length/1kb,1)) KB, $($blobs.Count) sizes)"
