param([string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path (Split-Path -Parent $root) '下班倒计时.exe'
$ico = Join-Path $root 'app.ico'

$normalizedVersion = $Version.Trim().TrimStart('v', 'V')
if ($normalizedVersion -notmatch '^[0-9A-Za-z.+_-]+$' -or
    $normalizedVersion -notmatch '^(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?') {
    throw "版本号格式不正确：$Version（示例：1.0.1）"
}
$v1 = $Matches[1]
$v2 = $Matches[2]
$v3 = if ($Matches[3]) { $Matches[3] } else { '0' }
$v4 = if ($Matches[4]) { $Matches[4] } else { '0' }
$assemblyVersion = "$v1.$v2.$v3.$v4"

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

$versionFile = Join-Path ([System.IO.Path]::GetTempPath()) ("WorkCountdown.Version." + [Guid]::NewGuid().ToString("N") + ".cs")
$versionCode = @"
using System.Reflection;
[assembly: AssemblyVersion("$assemblyVersion")]
[assembly: AssemblyFileVersion("$assemblyVersion")]
[assembly: AssemblyInformationalVersion("$normalizedVersion")]
"@
[System.IO.File]::WriteAllText($versionFile, $versionCode, (New-Object System.Text.UTF8Encoding($false)))
try {
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:$ico /out:$out `
        /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $sources $versionFile
    if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
}
finally {
    try {
        Remove-Item -LiteralPath $versionFile -Force -ErrorAction SilentlyContinue
    }
    catch {
    }
}

Write-Host "已生成: $out (版本 $normalizedVersion)"
