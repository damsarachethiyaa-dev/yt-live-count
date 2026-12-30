# Builds "YT Live Count.exe" with the C# compiler that ships with Windows.
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$fw = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
$out = Join-Path $here 'YTLiveCount.exe'
$ico = Join-Path $here 'icon.ico'

# Icon: the broadcast mark (red dot, white waves) on a black circle, the same drawing as the tray icon.
# Each size is drawn on its own pixel grid so the small ones stay sharp.
Add-Type -AssemblyName System.Drawing
function New-IconFrame([int]$s) {
    $bmp = New-Object Drawing.Bitmap($s, $s, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $edge = [Math]::Max(1, $s / 32)
    $g.FillEllipse([Drawing.Brushes]::Black, 0, 0, $s, $s)
    $g.DrawEllipse((New-Object Drawing.Pen([Drawing.Color]::FromArgb(70, 255, 255, 255), $edge)), $edge / 2, $edge / 2, $s - $edge, $s - $edge)
    $k = $s / 16 * 0.74
    $g.TranslateTransform($s / 2, $s / 2); $g.ScaleTransform($k, $k); $g.TranslateTransform(-8, -8)
    $g.FillEllipse((New-Object Drawing.SolidBrush([Drawing.Color]::FromArgb(245, 10, 10))), 6, 6, 4, 4)
    $pen = New-Object Drawing.Pen([Drawing.Color]::White, 1.5)
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    foreach ($arc in @(@(3.5, 9, 80), @(1, 14, 70))) {
        $g.DrawArc($pen, $arc[0], $arc[0], $arc[1], $arc[1], 180 - $arc[2] / 2, $arc[2])
        $g.DrawArc($pen, $arc[0], $arc[0], $arc[1], $arc[1], -$arc[2] / 2, $arc[2])
    }
    $g.Dispose()
    $bmp
}
$frames = foreach ($s in 16, 20, 24, 32, 40, 48, 64, 256) {
    $bmp = New-IconFrame $s
    $ms = New-Object IO.MemoryStream
    if ($s -eq 256) { $bmp.Save($ms, [Drawing.Imaging.ImageFormat]::Png) }
    else {
        # small sizes as plain 32-bit bitmaps, which every part of Windows reads
        $bw = New-Object IO.BinaryWriter($ms)
        $bw.Write([uint32]40); $bw.Write([int32]$s); $bw.Write([int32]($s * 2)); $bw.Write([uint16]1); $bw.Write([uint16]32)
        $bw.Write((New-Object byte[] 24))
        for ($y = $s - 1; $y -ge 0; $y--) {
            for ($x = 0; $x -lt $s; $x++) { $c = $bmp.GetPixel($x, $y); $bw.Write([byte[]]@($c.B, $c.G, $c.R, $c.A)) }
        }
        $bw.Write((New-Object byte[] ([Math]::Ceiling($s / 32.0) * 4 * $s)))
        $bw.Flush()
    }
    $bmp.Dispose()
    , @($s, $ms.ToArray())
}
$w = New-Object IO.BinaryWriter([IO.File]::Create($ico))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($f in $frames) {
    $side = [byte]($f[0] % 256)
    $w.Write($side); $w.Write($side); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$f[1].Length); $w.Write([uint32]$offset)
    $offset += $f[1].Length
}
foreach ($f in $frames) { $w.Write([byte[]]$f[1]) }
$w.Dispose()

# The font, packed inside the program
$res = Join-Path $here 'YTLiveCount.g.resources'
$writer = New-Object Resources.ResourceWriter($res)
$writer.AddResource('fonts/quicksand.otf', [IO.MemoryStream]::new([IO.File]::ReadAllBytes("$here\fonts\Quicksand.otf")))
$writer.Close()

& "$fw\csc.exe" /nologo /target:winexe /optimize+ "/out:$out" "/win32icon:$ico" "/win32manifest:$here\app.manifest" "/resource:$res,YTLiveCount.g.resources" `
    "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
    /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Core.dll "$here\YTCount.cs" "$here\Channel.cs"
if ($LASTEXITCODE -ne 0) { throw "compile failed ($LASTEXITCODE)" }
"built $out"

# The installer: the app packed inside, plus the icon for its window.
$setup = Join-Path $here 'YTLiveCountSetup.exe'
& "$fw\csc.exe" /nologo /target:winexe /optimize+ "/out:$setup" "/win32icon:$ico" "/win32manifest:$here\app.manifest" `
    "/resource:$out,app.exe" "/resource:$ico,icon.ico" `
    "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
    /r:System.Xaml.dll /r:Microsoft.CSharp.dll /r:System.Core.dll "$here\Setup.cs"
if ($LASTEXITCODE -ne 0) { throw "setup compile failed ($LASTEXITCODE)" }
$dist = Join-Path (Split-Path $here) 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item $setup (Join-Path $dist 'YTLiveCountSetup.exe') -Force
"built $(Join-Path $dist 'YTLiveCountSetup.exe')"
