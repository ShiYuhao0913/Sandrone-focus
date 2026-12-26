#requires -Version 7.2
# 从本地源码生成带窗口清单和应用图标的标准 Windows 桌面程序。
param([string]$PackageSource)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$dotnet=(Get-Command -Name dotnet.exe -CommandType Application | Select-Object -First 1).Source
if(!(& $dotnet --list-runtimes | Where-Object {$_ -match '^Microsoft\.WindowsDesktop\.App 9\.'})){
    throw '请先安装 Windows x64 的 .NET 9 桌面运行时，或使用 app 中的自包含版本。'
}
$version=([xml](Get-Content -LiteralPath (Join-Path $root 'src\Atelier.csproj') -Raw)).Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+\.\d+$'){throw '桌面版缺少版本号'}
# 固定程序位置，升级后沿用同一个通知区标识和用户选择的图标位置。
$dir=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\SandroneFocus'
$sourceArg='--workshop-root "'+$root+'"'
if(Test-Path -LiteralPath $dir){
    $existing=Get-Item -LiteralPath $dir -Force
    if(!$existing.PSIsContainer -or ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0){
        throw '本地应用目录不可用。请检查 Programs\SandroneFocus。'
    }
}
$dll=Join-Path $dir '工坊自习室.dll'
$exe=Join-Path $dir '工坊自习室.exe'
$desktop=[Environment]::GetFolderPath('Desktop')
$path=Join-Path $desktop '工坊自习室.lnk'
$shell=New-Object -ComObject WScript.Shell
$link=$shell.CreateShortcut($path)
$base=[regex]::Escape((Join-Path $root 'artifacts\desktop'))
$localPattern='^"'+$base+'(?:-\d+\.\d+\.\d+)?\\工坊自习室\.dll" --desktop$'
$legacy=$link.TargetPath -eq $dotnet -and $link.Arguments -match $localPattern
$current=$link.TargetPath -eq $exe -and $link.Arguments -match '^--workshop-root "[^"]+"$'
if((Test-Path -LiteralPath $path) -and !$legacy -and !$current){
    throw '桌面已有同名的其他快捷方式，已保留原文件。'
}
if(Get-Process -Name '工坊自习室' -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}){
    throw '请先完成本轮计时和复盘，从托盘退出桌面版再更新。'
}
$options=@()
if($PackageSource){$options+=@('--source',$PackageSource)}
& $dotnet publish (Join-Path $root 'src\Atelier.csproj') -c Release -r win-x64 --self-contained false -p:UseAppHost=true -p:PublishSingleFile=false --artifacts-path (Join-Path $root 'artifacts\desktop-build') --output $dir @options
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $dll) -or !(Test-Path -LiteralPath $exe) -or
    (Get-Item -LiteralPath $exe).VersionInfo.FileVersion -ne "$version.0"){
    throw '桌面版构建未完成。请检查 .NET SDK，更新前先退出正在运行的桌面版。'
}
$link.TargetPath=$exe
$link.Arguments=$sourceArg
$link.WorkingDirectory=$dir
$link.WindowStyle=1
$link.Description='桑多涅 · 工坊自习室（本机 .NET 桌面版）'
$link.IconLocation=$exe+',0'
$link.Save()
$read=$shell.CreateShortcut($path)
if($read.TargetPath -ne $exe -or $read.Arguments -ne $sourceArg -or $read.WorkingDirectory -ne $dir){throw '快捷方式验证失败'}
Write-Output "桌面入口已更新 $path"
