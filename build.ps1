﻿$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path (Split-Path -Parent $root) '下班倒计时.exe'
$ico = Join-Path $root 'app.ico'

Add-Type -AssemblyName System.Drawing

# 生成应用图标：绿色圆角方块 + 时钟
$bmp = New-Object System.Drawing.Bitmap 64, 64
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

$green = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(62, 224, 122))
$shape = New-Object System.Drawing.Drawing2D.GraphicsPath
$shape.AddArc(4, 4, 24, 24, 180, 90)
$shape.AddArc(36, 4, 24, 24, 270, 90)
$shape.AddArc(36, 36, 24, 24, 0, 90)
$shape.AddArc(4, 36, 24, 24, 90, 90)
$shape.CloseFigure()
$g.FillPath($green, $shape)

$handColor = [System.Drawing.Color]::FromArgb(246, 255, 250)
$penRing = New-Object System.Drawing.Pen $handColor, 4
$penHand = New-Object System.Drawing.Pen $handColor, 4
$g.DrawEllipse($penRing, 17, 17, 30, 30)
$g.DrawLine($penHand, 32, 32, 32, 21)
$g.DrawLine($penHand, 32, 32, 41, 36)

$handle = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($handle)
$stream = [System.IO.File]::Create($ico)
$icon.Save($stream)
$stream.Close()
$icon.Dispose()
$penRing.Dispose()
$penHand.Dispose()
$green.Dispose()
$shape.Dispose()
$g.Dispose()
$bmp.Dispose()

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 编译器：$csc"
}

$sources = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }

& $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:$ico /out:$out `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $sources
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }

Write-Host "已生成: $out"
