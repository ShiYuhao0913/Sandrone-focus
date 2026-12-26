# 在独立目录验证便携程序，不启动真实计时，不连接真实窗口，也不播放声音。
param([string]$Executable = (Join-Path $PSScriptRoot 'app\工坊自习室.exe'),[switch]$Visits,[switch]$Tray)
$ErrorActionPreference = 'Stop'
if($Tray -and $Visits){throw '请分别运行托盘和行程检查。'}
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = (Resolve-Path -LiteralPath $Executable).Path
$folder = Split-Path -Parent $info.FileName
foreach ($dll in @('D3DCompiler_47_cor3.dll','PenImc_cor3.dll','PresentationNative_cor3.dll','vcruntime140_cor3.dll','wpfgfx_cor3.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $folder $dll) -PathType Leaf)) {
        throw "便携目录缺少 $dll，请完整解压或重新构建。"
    }
}
$report = Join-Path $PSScriptRoot 'artifacts\UI\check.txt'
if($Visits){$report=Join-Path $PSScriptRoot 'artifacts\Visits\visits.txt'}
if($Tray){$report=Join-Path $PSScriptRoot 'artifacts\Tray\tray.txt'}
$oldTime = [IO.File]::GetLastWriteTimeUtc($report)
$info.WorkingDirectory = $PSScriptRoot
$info.UseShellExecute = $false
$info.CreateNoWindow = $true
$info.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
$info.Arguments = '--verify artifacts\UI'
if($Visits){$info.Arguments='--verify-visits artifacts\Visits'}
if($Tray){$info.Arguments='--verify-tray artifacts\Tray'}
$info.EnvironmentVariables['DOTNET_ROOT'] = (Join-Path $PSScriptRoot 'artifacts\no-installed-runtime')
$info.EnvironmentVariables['DOTNET_MULTILEVEL_LOOKUP'] = '0'
$p = [System.Diagnostics.Process]::Start($info)
try {
    if (-not $p.WaitForExit(180000)) {
        $p.Kill()
        throw '自检未在 180 秒内完成'
    }
    $fresh = [IO.File]::Exists($report) -and [IO.File]::GetLastWriteTimeUtc($report) -ne $oldTime
    if ($fresh) { Get-Content -LiteralPath $report -Encoding UTF8 }
    if ($p.ExitCode -ne 0 -or -not $fresh) {
        throw "程序自检失败，退出码 $($p.ExitCode)"
    }
} finally {
    $p.Dispose()
}
