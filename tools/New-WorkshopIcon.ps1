using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
#requires -Version 7.2

# 在 Windows 上运行 pwsh -NoProfile -STA -File tools\New-WorkshopIcon.ps1 即可重建。
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$output=Join-Path $root 'src\Assets\Workshop.ico'
$preview=New-Item -ItemType Directory -Path (Join-Path $root 'artifacts') -Force
$sizes=16,20,24,32,40,48,64,128,256

function New-WorkshopGradient([string[]]$colors,[double]$angle=72) {
    $paint=[LinearGradientBrush]::new([Colors]::White,[Colors]::Black,$angle)
    $paint.GradientStops.Clear()
    for($i=0;$i -lt $colors.Length;$i++) {
        $paint.GradientStops.Add([GradientStop]::new($colors[$i],$i/($colors.Length-1)))
    }
    return $paint
}

function New-WorkshopFrame([int]$size) {
    $small=$size -le 24
    $fine=$size -ge 48
    $visual=[DrawingVisual]::new()
    $canvas=$visual.RenderOpen()
    $scale=[Math]::Max(4,[Math]::Ceiling(256/$size))
    $canvas.PushTransform([ScaleTransform]::new($size*$scale/100,$size*$scale/100))

    function Add-WorkshopPath([string]$shape,$color,$edge=$null,[double]$line=1) {
        $pen=if($edge) {
            $p=[Pen]::new($edge,$line)
            $p.LineJoin=[PenLineJoin]::Round
            $p.StartLineCap=$p.EndLineCap=[PenLineCap]::Round
            $p
        }
        $canvas.DrawGeometry($color,$pen,[Geometry]::Parse($shape))
    }
    function Add-WorkshopEllipse($x,$y,$rx,$ry,$color,$edge=$null,$line=1) {
        $pen=if($edge){[Pen]::new($edge,$line)}
        $canvas.DrawEllipse($color,$pen,[Point]::new($x,$y),$rx,$ry)
    }
    $ink='#112338'
    $brass='#794021'
    $gold=New-WorkshopGradient '#FFF0AA','#F8BA48','#9B4B1A','#F3A33A' 73
    $glint=New-WorkshopGradient '#FFFADE','#FFE697','#FFA737' 78
    $cream=New-WorkshopGradient '#FFFFFF','#FFF9E7','#ECD6BE','#CA925B' 76
    $glass=New-WorkshopGradient '#153851','#081C36','#092541','#155579' 90
    $eye=New-WorkshopGradient '#FEFFFF','#D5FFFF','#73EBFF','#31BFFF' 86
    $silk=New-WorkshopGradient '#FB6366','#BE203C','#791236','#AB1838' 63
    $blue=New-WorkshopGradient '#76F2F8','#1CBFE8','#11529A','#0D2F66' 71
    $mirror=[ScaleTransform]::new(-1,1,50,50)

    # 双环钥匙。中空区域保持全透明，让桌面原色透过环心。
    $key=if($small){'M 45,8 H55 V26 H45 Z'}else{'M46.7 8 H53.3 V24 H46.7 Z'}
    Add-WorkshopPath $key $gold $brass 1.2
    foreach($x in 41,59) {
        if($small) {
            Add-WorkshopEllipse $x 10.6 6.9 6.9 $null $brass 7.3
            Add-WorkshopEllipse $x 10.6 6.9 6.9 $null $glint 5.2
        }else{
            Add-WorkshopEllipse $x 10.2 6.8 6.8 $null $brass 6.3
            Add-WorkshopEllipse $x 10.2 6.8 6.8 $null $gold 4.5
            Add-WorkshopEllipse $x 10.2 7.35 7.35 $null $glint 2
        }
    }
    if(!$small) {
        Add-WorkshopPath 'M47.5 10 L50 5.6 52.5 10 50 14.8 Z' $glint $brass .7
        Add-WorkshopPath 'M44.5 15.6 Q50 14.6 55.5 15.6 V22 H44.5Z' $gold $brass 1
        Add-WorkshopPath 'M46 16.3 H54' $null '#FFF4BC' .95
    }

    # 瓷壳与耳轴。最小规格用整块明暗，避免轮齿和小螺丝互相粘连。
    Add-WorkshopPath 'M50 22 C17 22 5 42 10 64 C13 81 31 86 50 86 C69 86 87 81 90 64 C95 42 83 22 50 22Z' $cream $ink 2.1
    foreach($side in 0,1) {
        if($side){$canvas.PushTransform($mirror)}
        if($small) {
            Add-WorkshopEllipse 10.5 55 9 12 $glint $ink 2.9
        }else{
            Add-WorkshopPath 'M14 41 C10 41 7 43 6 47 L3.8 48 Q1.65 49 1.65 55 Q1.65 62 3.8 63 L6 64 C7 69 12 71 18 69 L21 43Z' $gold $ink 1.5
            Add-WorkshopPath 'M7.7 46 Q4.5 55 7.7 65' $null $brass 1.3
            Add-WorkshopEllipse 13.7 55.3 7 11 $glint $brass 1.1
            Add-WorkshopEllipse 14.6 55.3 4.6 8.1 $gold $brass .95
            if($fine) {
                Add-WorkshopEllipse 12.2 55.1 1.56 4.35 $ink $brass .8
                Add-WorkshopPath 'M3.4 50.5 Q2.6 53 3.2 56 M8.9 50 Q10 46 12.6 45.7' $null '#FFF3C2' 1.2
                Add-WorkshopPath 'M11.6 53.3 Q11 55 11.6 56.6' $null '#32A4BE' .74
            }
        }
        if($side){$canvas.Pop()}
    }

    # 面甲玻璃和黄铜嵌边。上半部为冷蓝天光，下缘反射眼灯。
    $face=if($small){
        'M50 30 C21 30 12 39 12 56 C12 73 25 81 50 81 C75 81 88 73 88 56 C88 39 79 30 50 30 Z'
    }else{
        'M50 31 C23 31 15 41 15 56 Q15 79 50 79 Q85 79 85 56 C85 41 77 31 50 31 Z'
    }
    if(!$small){
        Add-WorkshopPath $face $ink $brass 6
        Add-WorkshopPath $face $ink (New-WorkshopGradient '#B25817','#FFE799','#FFC464','#9A5321' 35) 4.4
    }
    Add-WorkshopPath $face $glass $ink 1.6
    if(!$small){
        Add-WorkshopPath 'M17 56 Q18 33 50 33 Q82 33 83 56 Q73 44 50 44 Q27 44 17 56 Z' (New-WorkshopGradient '#70237AAD','#405AAADE')
        Add-WorkshopPath 'M20 63 C27 79 73 79 80 63 C74 83 26 83 20 63 Z' '#6030B5DA'
        if($fine) {
            Add-WorkshopPath 'M17.8 54 C19 47 23 43.8 29 42 C24.6 44.5 21.5 48.3 19.6 54 Q18 56 17.8 54' '#7BD0F5FF'
            Add-WorkshopEllipse 21 57.5 1.13 1.13 '#70ACDCFF'
            Add-WorkshopPath 'M46 66.3 Q50 70.2 54 66.3' $null '#91EDFF' 1.55
        }
    }
    foreach($side in 0,1){
        if($side){$canvas.PushTransform($mirror)}
        if($small){
            Add-WorkshopEllipse 37 55.9 6.9 11.3 $eye
        }else{
            $glow=[RadialGradientBrush]::new('#AF52D8FF','#0039C5F8')
            Add-WorkshopEllipse 36.2 56 13.5 16 $glow
            Add-WorkshopEllipse 36.2 56 5.45 9.6 $eye '#7CF4FF' .66
            if($fine) {
                Add-WorkshopEllipse 35.7 54.4 3.75 7.5 (New-WorkshopGradient '#FFFFFF','#00FFFFFF')
                Add-WorkshopPath 'M32.3 60.1 Q36.2 68 40.1 60.1 Q36.2 64 32.3 60.1' '#7FFFFF'
                Add-WorkshopPath 'M25.5 62 L24.6 64 M28 62.5 L27.1 64.5' $null '#F9928A' 1.08
            }
        }
        if($side){$canvas.Pop()}
    }

    # 荷叶边冠帽的左右褶片从外向内叠压，中心用一粒黄铜花钉收拢。
    $capEdge=if($small){2.5}else{1.6}
    Add-WorkshopPath 'M13 47 C7 43 9 33 17 31 C15 23 27 17 34 21 C42 15 58 15 66 21 C73 17 85 23 83 31 C91 33 93 43 87 47 Q53 24 13 47 Z' $cream $ink $capEdge
    foreach($side in 0,1){
        if($side){$canvas.PushTransform($mirror)}
        if(!$small) {
            Add-WorkshopPath 'M15 45 Q9 41 14 35 Q17 31 21 33 L25 37.5 Q23 40 23 43 Q24 60 14 67.5 Q19 58 15 45Z' $cream $brass 1
            Add-WorkshopPath 'M15 40 Q15 36 18 35 M17.2 49 Q18.7 52 17.8 56' $null '#FFFEFA' 1.7
            Add-WorkshopPath 'M18 31 Q15 23 26 21 Q33 20 38 26 L41 33 L25 40 Z' $cream $brass 1.05
            Add-WorkshopPath 'M20 28 Q21 24 26 23.5 Q22 26 22 31 Z' '#FFFEFA'
            Add-WorkshopPath 'M22 32 L28 37 24 31 Q23 30 22 32' '#B99579'
        }
        Add-WorkshopPath 'M29 25 C28 16 41 14 47 20 L50 32 36 36 Z' $cream $brass 1.06
        if($fine) {
            Add-WorkshopPath 'M32.4 24 Q33.5 19.5 39 19.4 Q34.6 21.4 34.5 25Z' '#FFFFFF'
            Add-WorkshopPath 'M34 26 L40 34 37 26 Q35.5 23 34 26' '#D3AF92'
        }
        if($side){$canvas.Pop()}
    }
    Add-WorkshopPath 'M40 22 C40 15 60 15 60 22 L56 33 H44 Z' $cream $brass 1.1
    if(!$small) {
        Add-WorkshopPath 'M42 22 C43 17 57 17 58 22 Q49 19 42 22' '#FFFFFF'
        Add-WorkshopPath 'M15 45 C29 26 71 26 85 45 Q50 25 15 45 Z' $glint $brass 1.1
        if($fine){
            Add-WorkshopPath 'M22 39 Q50 23 78 39' $null '#FFF0B3' .91
            Add-WorkshopPath 'M42 32 L50 26 58 32 50 40 Z' $gold $brass 1
            Add-WorkshopPath 'M44 32 L50 27.5 56 32 50 38 Z' $glint
            Add-WorkshopPath 'M46.4 32 L50 29 53.6 32 50 36 Z' $blue $ink .72
            Add-WorkshopPath 'M47.8 32 L50 30.3 49 32.5 Z' '#EDFFFF'
        }
    }

    # 两层酒红绸缎与蓝宝石领扣。轮廓在小尺寸下更宽、更饱满。
    foreach($side in 0,1){
        if($side){$canvas.PushTransform($mirror)}
        if(!$small){
            Add-WorkshopPath 'M48 84 Q41 86 36 97 L42 95 46 98 Q46 92 51 88 Z' $silk $ink 1.38
            Add-WorkshopPath 'M40 93 L45 88' $null '#F4686A' 1
        }
        $loop=if($small){
            'M50 84 C29 73 24 73 25 86 Q24 101 35 96 L50 90Z'
        }else{
            'M49 83 C28 72 24 72 27 85 Q24 99 39 92 L49 88Z'
        }
        Add-WorkshopPath $loop $silk $ink 1.72
        if(!$small){
            Add-WorkshopPath 'M46 85 Q35 79 32 83 Q31 86 45 86 M46 88 Q37 89 34 92 L44 89' '#6F112B'
            Add-WorkshopPath 'M29 82 Q27 74 40 81' $null '#FF9489' 1.5
            Add-WorkshopPath 'M31 88 Q34 90 42 87' $null '#EA485A' 1.2
        }
        if($side){$canvas.Pop()}
    }
    Add-WorkshopEllipse 50 86 7.1 8 $glint $brass 1.4
    Add-WorkshopEllipse 50 86 4.9 5.7 $blue $ink .97
    if(!$small) {
        Add-WorkshopEllipse 48.7 84 1.6 1.65 '#ECFFFF'
        Add-WorkshopPath 'M47.6 88.5 Q50 90 52.4 88.5 Q50 91.7 47.6 88.5Z' '#49DAFF'
    }
    $canvas.Pop()
    $canvas.Close()
    $surface=[RenderTargetBitmap]::new($size*$scale,$size*$scale,96,96,[PixelFormats]::Pbgra32)
    $surface.Render($visual)
    return [TransformedBitmap]::new($surface,[ScaleTransform]::new(1/$scale,1/$scale))
}

function ConvertTo-WorkshopPng([BitmapSource]$image) {
    $encoder=[PngBitmapEncoder]::new()
    $encoder.Frames.Add([BitmapFrame]::Create($image))
    $stream=[IO.MemoryStream]::new()
    try { $encoder.Save($stream); return ,$stream.ToArray() }
    finally { $stream.Dispose() }
}

function ConvertTo-WorkshopDib([BitmapSource]$image) {
    # 小图保存为 BGRA 位图与逐行补齐到 32 位的透明蒙版，兼容通知区域的原生读取器。
    $n=$image.PixelWidth
    $stride=$n*4
    $pixels=[byte[]]::new($n*$stride)
    $source=[FormatConvertedBitmap]::new($image,[PixelFormats]::Bgra32,$null,0)
    $source.CopyPixels($pixels,$stride,0)
    $maskWidth=[int][Math]::Ceiling($n/32)*4
    $mask=[byte[]]::new($maskWidth*$n)
    $stream=[IO.MemoryStream]::new()
    $writer=[IO.BinaryWriter]::new($stream)
    try {
        foreach($value in 40,$n,(2*$n),0x200001,0,$pixels.Length,0,0,0,0){$writer.Write([int]$value)}
        for($y=0;$y -lt $n;$y++) {
            $start=($n-1-$y)*$stride
            $writer.Write($pixels,$start,$stride)
            for($x=0;$x -lt $n;$x++) {
                if(!$pixels[$start+$x*4+3]) {
                    $slot=$y*$maskWidth+($x -shr 3)
                    $mask[$slot]=$mask[$slot] -bor (128 -shr ($x%8))
                }
            }
        }
        $writer.Write($mask)
        return ,$stream.ToArray()
    } finally { $writer.Dispose() }
}

$frames=@{}
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
try {
    $writer.Write([int]65536)
    $writer.Write([uint16]$sizes.Count)
    $pos=6+16*$sizes.Count
    foreach($size in $sizes) {
        $image=New-WorkshopFrame $size
        $frames[$size]=if($size -ge 128){ConvertTo-WorkshopPng $image}else{ConvertTo-WorkshopDib $image}
        $writer.Write([int](($size%256)*257))
        $writer.Write([int]0x200001)
        $writer.Write([int]$frames[$size].Length)
        $writer.Write([int]$pos)
        $pos+=$frames[$size].Length
    }
    foreach($size in $sizes){$writer.Write([byte[]]$frames[$size])}
    [IO.File]::WriteAllBytes($output,$stream.ToArray())
} finally { $writer.Dispose() }

# 用系统解码器回读成品，在明暗两种背景下按真实大小检查图标。
$icons=[IconBitmapDecoder]::new([Uri]::new($output),[BitmapCreateOptions]::IgnoreImageCache,[BitmapCacheOption]::OnLoad)
$ordered=$icons.Frames | Sort-Object PixelWidth
$sheet=[DrawingVisual]::new()
$dc=$sheet.RenderOpen()
foreach($row in 0,1) {
    $dc.DrawRectangle(@('#F1F3F8','#1B212D')[$row],$null,[Rect]::new(0,280*$row,880,280))
    $x=16
    foreach($index in 0..($sizes.Count-1)) {
        $n=$sizes[$index]
        $frame=$ordered[$index]
        if($frame.PixelWidth -ne $n -or $frame.PixelHeight -ne $n){throw "尺寸不符 $n"}
        $dc.DrawImage($frame,[Rect]::new($x,280*$row+140-$n/2,$n,$n))
        $x+=$n+24
    }
}
$dc.Close()
$board=[RenderTargetBitmap]::new(880,560,96,96,[PixelFormats]::Pbgra32)
$board.Render($sheet)
[IO.File]::WriteAllBytes((Join-Path $preview.FullName 'Workshop-preview.png'),(ConvertTo-WorkshopPng $board))
[IO.File]::WriteAllBytes((Join-Path $preview.FullName 'Workshop-large.png'),(ConvertTo-WorkshopPng (New-WorkshopFrame 512)))
Write-Output "已生成 $output，共 $($sizes.Count) 个尺寸。"
