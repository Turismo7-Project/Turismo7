# FIX-GT7-341: Discord center-crops the small activity asset to a circle.
# Render the whole wordmark inside its safe area at 8x the displayed resolution.
param([string]$Output = "$PSScriptRoot/../assets/turismo7/discord-badge.png")
Add-Type -AssemblyName System.Drawing
$logo = [Drawing.Image]::FromFile((Resolve-Path "$PSScriptRoot/../site/logo.png").Path)
$badge = [Drawing.Bitmap]::new(256,256)
$canvas = [Drawing.Graphics]::FromImage($badge)
try {
    $canvas.Clear([Drawing.Color]::FromArgb(17,22,32))
    $canvas.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $canvas.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $width = 228
    $height = [int][Math]::Round($width * $logo.Height / $logo.Width)
    if ($width*$width + $height*$height -gt 248*248) { throw 'Logo outside badge safe area' }
    $canvas.DrawImage($logo, [Drawing.Rectangle]::new((256-$width)/2,(256-$height)/2,$width,$height))
    $badge.Save($Output, [Drawing.Imaging.ImageFormat]::Png)
} finally {
    $canvas.Dispose()
    $badge.Dispose()
    $logo.Dispose()
}
