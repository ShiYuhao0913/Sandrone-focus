#requires -Version 7.2
# 从仓库里的代码和 WAV 重新生成可独立运行的 Windows x64 版本。
param([switch]$SkipChecks, [string]$PackageSource)
$ErrorActionPreference = 'Stop'
$base = $PSScriptRoot
$project = Join-Path $base 'src\Atelier.csproj'
$output = Join-Path $base 'artifacts\portable'
$restoreArgs = @('-p:NuGetAudit=false', '--verbosity', 'quiet')
if ($PackageSource) { $restoreArgs += @('--source', $PackageSource) }
function Invoke-StudyBuildStep {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet 执行失败，退出码 $LASTEXITCODE" }
}
Push-Location -LiteralPath $base
try {
    if (-not $SkipChecks) {
        foreach ($test in @('EngineTests','SessionTests','SensorTests','ActivityCounterTests','SoundTests','MessagePaneTests','BrowserTests','PreferencesTests','PlannerTests','QuickCalendar','CalendarPreview')) {
            $file = Join-Path $base "tests\$test\$test.csproj"
            Write-Host "正在测试 $test"
            Invoke-StudyBuildStep restore $file @restoreArgs
            $options = @('run','--project',$file,'-c','Release','--no-restore')
            if ($test -eq 'EngineTests') {
                $options += @('--','--rulebook',(Join-Path $base '应用与网站规则.md'))
            } elseif ($test -eq 'QuickCalendar') {
                $options += @('--','--popup')
            }
            Invoke-StudyBuildStep @options
        }
    }
    $properties = @('-r','win-x64','-p:SelfContained=true','-p:PublishSingleFile=true',
        '-p:EnableCompressionInSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=false',
        '-p:SatelliteResourceLanguages=zh-Hans')
    Invoke-StudyBuildStep restore $project @properties @restoreArgs
    Invoke-StudyBuildStep publish $project -c Release --no-restore @properties --output $output
    $exe = Join-Path $output '工坊自习室.exe'
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw '缺少自包含程序' }
    # 增量发布可能跳过之前输出过的原生库。每次都从本次构建的运行时补齐，避免在另一台电脑上缺少 WPF 组件。
    $compiled = Join-Path $base 'src\bin\Release\net9.0-windows\win-x64'
    foreach ($dll in @('D3DCompiler_47_cor3.dll','PenImc_cor3.dll','PresentationNative_cor3.dll','vcruntime140_cor3.dll','wpfgfx_cor3.dll')) {
        Copy-Item -LiteralPath (Join-Path $compiled $dll) -Destination (Join-Path $output $dll) -Force
    }
    if (-not $SkipChecks) {
        & (Join-Path $base 'tests\VerifyBundle.ps1') -Root $base -Executable $exe -CheckBuild
        # 直接运行发布的可执行文件，验证资源、界面与业务逻辑。测试模式只处理模拟数据。
        & (Join-Path $base 'verify.ps1') -Executable $exe
        & (Join-Path $base 'verify.ps1') -Executable $exe -Visits
    }
    foreach ($doc in @('使用说明.md','应用与网站规则.md','齿轮结算.md','THIRD_PARTY_NOTICES.md','licenses')) {
        Copy-Item -LiteralPath (Join-Path $base $doc) -Destination $output -Recurse -Force
    }
    $examples = New-Item -ItemType Directory -Path (Join-Path $output 'docs\images') -Force
    foreach ($name in @('折算规则.png','齿轮复盘.png','垂直工坊.png','工坊剖面.png','茶会厅.png','河畔私邸.png','整栋剖面.png','二层会客厅.png','首座高架.png','私邸扩建.png')) {
        Copy-Item -LiteralPath (Join-Path $base "docs\images\$name") -Destination $examples.FullName -Force
    }
    Get-Item -LiteralPath $exe | Select-Object FullName,Length,LastWriteTime
} finally {
    Pop-Location
}
