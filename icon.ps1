$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
function New-StudioIconFrame([int]$size) {
    $visual=[Windows.Media.DrawingVisual]::new()
    $dc=$visual.RenderOpen()
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($size/256,$size/256))
    $tile=[Windows.Media.LinearGradientBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#24354D'),[Windows.Media.ColorConverter]::ConvertFromString('#101023'),65)
    $dc.DrawRoundedRectangle($tile,[Windows.Media.Pen]::new([Windows.Media.Brushes]::SlateGray,2),[Windows.Rect]::new(5,5,246,246),55,55)
    $mint=[Windows.Media.LinearGradientBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#ADFFDD'),[Windows.Media.ColorConverter]::ConvertFromString('#36D9D5'),65)
    $stroke=[Windows.Media.Pen]::new($mint,13)
    $stroke.StartLineCap=$stroke.EndLineCap='Round'
    $dc.DrawGeometry($null,$stroke,[Windows.Media.Geometry]::Parse('M83,41 H60 Q41,41 41,60 V83 M41,173 V196 Q41,215 60,215 H83 M173,215 H196 Q215,215 215,196 V173 M215,83 V60 Q215,41 196,41 H173'))
    $dc.DrawGeometry($mint,$null,[Windows.Media.Geometry]::Parse('M61,184 C67,144 95,129 128,129 C161,129 189,144 195,184 Q128,213 61,184 Z'))
    $dc.DrawEllipse($tile,$null,[Windows.Point]::new(128,106),50,51)
    $dc.DrawEllipse([Windows.Media.Brushes]::White,$null,[Windows.Point]::new(128,105),39,39)
    $dc.DrawGeometry($tile,$null,[Windows.Media.Geometry]::Parse('M159,147 Q185,140 187,113 Q193,140 220,147 Q193,153 187,181 Q182,154 159,147Z'))
    $dc.DrawGeometry([Windows.Media.Brushes]::White,$null,[Windows.Media.Geometry]::Parse('M166,146 Q184,143 188,122 Q192,143 211,146 Q192,150 188,170 Q184,150 166,146Z'))
    $dc.Pop();$dc.Close()
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $buffer=[IO.MemoryStream]::new()
    $png.Save($buffer)
    return ,$buffer.ToArray()
}
$sizes=16,20,24,32,40,48,64,128,256
$images=@{}
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
foreach($size in $sizes){
    $images[$size]=New-StudioIconFrame $size
    $writer.Write([byte]($size%256));$writer.Write([byte]($size%256))
    $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32)
    $writer.Write([int]$images[$size].Length);$writer.Write([int]$offset)
    $offset+=$images[$size].Length
}
foreach($size in $sizes){$writer.Write([byte[]]$images[$size])}
[IO.File]::WriteAllBytes("$PSScriptRoot\Studio.ico",$stream.ToArray())
[IO.File]::WriteAllBytes("$PSScriptRoot\Studio.png",$images[256])
