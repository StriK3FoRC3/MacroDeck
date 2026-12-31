Add-Type -AssemblyName System.Drawing
$source=[Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'new icon.png'))
$frames=@()
try {
 foreach($size in @(16,20,24,32,48,64,128,256)){
  $im=New-Object Drawing.Bitmap $size,$size
  $g=[Drawing.Graphics]::FromImage($im)
  $g.Clear([Drawing.Color]::Transparent)
  $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $ratio=[Math]::Min($size/$source.Width,$size/$source.Height)
  $w=[Math]::Max(1,[Math]::Round($source.Width*$ratio));$h=[Math]::Max(1,[Math]::Round($source.Height*$ratio))
  $g.DrawImage($source,[int](($size-$w)/2),[int](($size-$h)/2),[int]$w,[int]$h)
  $ms=New-Object IO.MemoryStream
  $im.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
  $frames+=,@{Size=$size;Data=$ms.ToArray()}
  $ms.Dispose();$g.Dispose();$im.Dispose()
 }
} finally {$source.Dispose()}
$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'app.ico'));$writer=New-Object IO.BinaryWriter $stream
try {
 $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count);$offset=6+16*$frames.Count
 foreach($frame in $frames){$writer.Write([byte]($frame.Size%256));$writer.Write([byte]($frame.Size%256));$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$frame.Data.Length);$writer.Write([uint32]$offset);$offset+=$frame.Data.Length}
 foreach($frame in $frames){$writer.Write([byte[]]$frame.Data)}
} finally {$writer.Dispose();$stream.Dispose()}
