$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'LogoEdit.png'))
$left = $source.Width
$top = $source.Height
$right = -1
$bottom = -1
try {
    for ($y = 0; $y -lt $source.Height; $y++) {
        for ($x = 0; $x -lt $source.Width; $x++) {
            if ($source.GetPixel($x, $y).A -lt 64) { continue }
            if ($x -lt $left) { $left = $x }
            if ($y -lt $top) { $top = $y }
            if ($x -gt $right) { $right = $x }
            if ($y -gt $bottom) { $bottom = $y }
        }
    }
    if ($right -lt $left) { throw 'Logo has no visible pixels.' }
    $crop = [Drawing.Rectangle]::new($left, $top, $right - $left + 1, $bottom - $top + 1)
    $bitmap = [Drawing.Bitmap]::new(226, 115, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        $scale = [Math]::Min($bitmap.Width / $crop.Width, $bitmap.Height / $crop.Height)
        $width = [int]($crop.Width * $scale)
        $height = [int]($crop.Height * $scale)
        $dest = [Drawing.Rectangle]::new(0, [int](($bitmap.Height - $height) / 2), $width, $height)
        $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.DrawImage($source, $dest, $crop, [Drawing.GraphicsUnit]::Pixel)
        $stream = [IO.File]::Create((Join-Path $PSScriptRoot 'Logo.dvpx'))
        $writer = [IO.BinaryWriter]::new($stream)
        try {
            for ($y = 0; $y -lt $bitmap.Height; $y++) {
                for ($x = 0; $x -lt $bitmap.Width; $x++) {
                    $pixel = $bitmap.GetPixel($x, $y)
                    $writer.Write($pixel.R)
                    $writer.Write($pixel.G)
                    $writer.Write($pixel.B)
                    $writer.Write($pixel.A)
                }
            }
        }
        finally { $writer.Dispose() }
        "Logo crop: $crop"
    }
    finally { $graphics.Dispose(); $bitmap.Dispose() }
}
finally { $source.Dispose() }
