# Creates Assets\app.ico + Assets\app.png for Alarm Clock branding.
# Uses System.Drawing only (no PowerShell modules). Full-path friendly.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$assets = Join-Path $root 'AlarmClock\Assets'
New-Item -ItemType Directory -Force -Path $assets | Out-Null

$pngPath = Join-Path $assets 'app.png'
$icoPath = Join-Path $assets 'app.ico'

# Optional high-quality source from Imagine session
$sourceCandidates = @(
    'C:\Users\KIIT0001\.grok\sessions\C%3A%5CUsers%5CKIIT0001\019f8fcc-c31f-7273-93fa-ba035f7ef485\images\1.jpg',
    (Join-Path $assets 'logo-source.jpg'),
    (Join-Path $assets 'logo-source.png')
)

function New-DrawnLogo([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # Rounded-square Fluent blue background
    $pad = [Math]::Max(1, [int]($size * 0.04))
    $radius = [Math]::Max(4, [int]($size * 0.22))
    $rect = New-Object System.Drawing.Rectangle $pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
    $path.AddArc($rect.Right - $d, $rect.Y, $d, $d, 270, 90)
    $path.AddArc($rect.Right - $d, $rect.Bottom - $d, $d, $d, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $c1 = [System.Drawing.Color]::FromArgb(255, 0, 120, 212)
    $c2 = [System.Drawing.Color]::FromArgb(255, 0, 78, 158)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $c1, $c2, 135.0
    $g.FillPath($brush, $path)

    # Soft inner highlight
    $hi = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(40, 255, 255, 255))
    $g.FillEllipse($hi, [int]($size * 0.12), [int]($size * 0.08), [int]($size * 0.55), [int]($size * 0.35))

    # Clock face
    $cx = $size / 2.0
    $cy = $size / 2.0 + $size * 0.02
    $faceR = $size * 0.28
    $faceRect = New-Object System.Drawing.RectangleF ($cx - $faceR), ($cy - $faceR), (2 * $faceR), (2 * $faceR)
    $g.FillEllipse([System.Drawing.Brushes]::White, $faceRect)

    $ringPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 0, 90, 158), [Math]::Max(1.5, $size * 0.025))
    $g.DrawEllipse($ringPen, $faceRect)

    # Tick marks (12)
    $tickPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 0, 90, 158), [Math]::Max(1.0, $size * 0.018))
    for ($i = 0; $i -lt 12; $i++) {
        $ang = ($i * 30 - 90) * [Math]::PI / 180.0
        $r1 = $faceR * 0.78
        $r2 = $faceR * 0.92
        $x1 = $cx + [Math]::Cos($ang) * $r1
        $y1 = $cy + [Math]::Sin($ang) * $r1
        $x2 = $cx + [Math]::Cos($ang) * $r2
        $y2 = $cy + [Math]::Sin($ang) * $r2
        $g.DrawLine($tickPen, [float]$x1, [float]$y1, [float]$x2, [float]$y2)
    }

    # Hands ~ 7:00 (hour at 210°, minute at 0° / 12)
    $handBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 0, 70, 130))
    $hourPen = New-Object System.Drawing.Pen $handBrush, ([Math]::Max(2.0, $size * 0.04))
    $hourPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $hourPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $minPen = New-Object System.Drawing.Pen $handBrush, ([Math]::Max(1.5, $size * 0.03))
    $minPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $minPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    $hourAng = (210 - 90) * [Math]::PI / 180.0  # 7 o'clock
    $minAng = (0 - 90) * [Math]::PI / 180.0     # 12 (0 minutes)
    $g.DrawLine($hourPen, [float]$cx, [float]$cy, [float]($cx + [Math]::Cos($hourAng) * $faceR * 0.5), [float]($cy + [Math]::Sin($hourAng) * $faceR * 0.5))
    $g.DrawLine($minPen, [float]$cx, [float]$cy, [float]($cx + [Math]::Cos($minAng) * $faceR * 0.68), [float]($cy + [Math]::Sin($minAng) * $faceR * 0.68))

    # Center dot
    $dotR = $size * 0.035
    $g.FillEllipse($handBrush, [float]($cx - $dotR), [float]($cy - $dotR), [float](2 * $dotR), [float](2 * $dotR))

    # Alarm bells
    $bellBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 210, 60))
    $bellOutline = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 180, 130, 20), [Math]::Max(1.0, $size * 0.015))
    $bellY = $cy - $faceR - $size * 0.02
    $bellR = $size * 0.08
    $leftX = $cx - $faceR * 0.55
    $rightX = $cx + $faceR * 0.55
    $g.FillEllipse($bellBrush, [float]($leftX - $bellR), [float]($bellY - $bellR), [float](2 * $bellR), [float](2 * $bellR))
    $g.FillEllipse($bellBrush, [float]($rightX - $bellR), [float]($bellY - $bellR), [float](2 * $bellR), [float](2 * $bellR))
    $g.DrawEllipse($bellOutline, [float]($leftX - $bellR), [float]($bellY - $bellR), [float](2 * $bellR), [float](2 * $bellR))
    $g.DrawEllipse($bellOutline, [float]($rightX - $bellR), [float]($bellY - $bellR), [float](2 * $bellR), [float](2 * $bellR))

    # Hammer
    $hamPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 220, 220, 230), [Math]::Max(1.5, $size * 0.03))
    $hamPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $hamPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($hamPen, [float]$cx, [float]($bellY - $bellR * 0.2), [float]$cx, [float]($bellY - $bellR * 1.6))

    $g.Dispose()
    $brush.Dispose()
    $path.Dispose()
    $ringPen.Dispose()
    $tickPen.Dispose()
    $hourPen.Dispose()
    $minPen.Dispose()
    $handBrush.Dispose()
    $bellBrush.Dispose()
    $bellOutline.Dispose()
    $hamPen.Dispose()
    $hi.Dispose()
    return $bmp
}

function Save-MultiSizeIcon([System.Drawing.Bitmap[]]$bitmaps, [string]$path) {
    # ICO: ICONDIR + ICONDIRENTRY[] + image data (PNG-encoded images work on Vista+)
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $ms

    $count = $bitmaps.Length
    $bw.Write([uint16]0)      # reserved
    $bw.Write([uint16]1)      # type icon
    $bw.Write([uint16]$count) # count

    $imageStreams = @()
    foreach ($b in $bitmaps) {
        $png = New-Object System.IO.MemoryStream
        $b.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
        $imageStreams += , $png
    }

    $offset = 6 + (16 * $count)
    for ($i = 0; $i -lt $count; $i++) {
        $b = $bitmaps[$i]
        $w = if ($b.Width -ge 256) { 0 } else { [byte]$b.Width }
        $h = if ($b.Height -ge 256) { 0 } else { [byte]$b.Height }
        $bw.Write([byte]$w)
        $bw.Write([byte]$h)
        $bw.Write([byte]0)  # colors
        $bw.Write([byte]0)  # reserved
        $bw.Write([uint16]1) # planes
        $bw.Write([uint16]32) # bit count
        $bw.Write([uint32]$imageStreams[$i].Length)
        $bw.Write([uint32]$offset)
        $offset += $imageStreams[$i].Length
    }

    foreach ($png in $imageStreams) {
        $bw.Write($png.ToArray())
        $png.Dispose()
    }

    $bw.Flush()
    [System.IO.File]::WriteAllBytes($path, $ms.ToArray())
    $bw.Dispose()
    $ms.Dispose()
}

$baseBmp = $null
foreach ($src in $sourceCandidates) {
    if (Test-Path -LiteralPath $src) {
        try {
            $loaded = [System.Drawing.Image]::FromFile($src)
            $baseBmp = New-Object System.Drawing.Bitmap 256, 256
            $g = [System.Drawing.Graphics]::FromImage($baseBmp)
            $g.Clear([System.Drawing.Color]::Transparent)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.DrawImage($loaded, 0, 0, 256, 256)
            $g.Dispose()
            $loaded.Dispose()
            Write-Host "Using source art: $src"
            break
        } catch {
            Write-Host "Could not load $src : $($_.Exception.Message)"
        }
    }
}

if ($null -eq $baseBmp) {
    Write-Host "Drawing built-in Fluent alarm logo..."
    $baseBmp = New-DrawnLogo 256
}

# PNG for in-app UI
$baseBmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
Write-Host "Wrote $pngPath"

# Multi-size ICO for exe / tray / taskbar
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$bmps = @()
foreach ($s in $sizes) {
    if ($s -eq 256) {
        $bmps += $baseBmp
    } else {
        $scaled = New-Object System.Drawing.Bitmap $s, $s
        $g = [System.Drawing.Graphics]::FromImage($scaled)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImage($baseBmp, 0, 0, $s, $s)
        $g.Dispose()
        $bmps += $scaled
    }
}

Save-MultiSizeIcon $bmps $icoPath
Write-Host "Wrote $icoPath"

foreach ($b in $bmps) {
    if (-not [object]::ReferenceEquals($b, $baseBmp)) { $b.Dispose() }
}
$baseBmp.Dispose()
Write-Host "Icon generation complete."
