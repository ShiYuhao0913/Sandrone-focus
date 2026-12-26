#requires -Version 7.2
# 从当前源码构建依赖本机 .NET 的桌面版。快捷方式直连 .NET 运行时，启动时不再调用脚本。
param([string]$PackageSource)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$dotnet=(Get-Command -Name dotnet.exe -CommandType Application | Select-Object -First 1).Source
if(!(& $dotnet --list-runtimes | Where-Object {$_ -match '^Microsoft\.WindowsDesktop\.App 9\.'})){
    throw '请先安装 Windows x64 的 .NET 9 桌面运行时，或使用 app 中的自包含版本。'
}
$version=([xml](Get-Content -LiteralPath (Join-Path $root 'src\Atelier.csproj') -Raw)).Project.PropertyGroup.Version
if($version -notmatch '^\d+\.\d+\.\d+$'){throw '桌面版缺少版本号'}
$dir=Join-Path $root "artifacts\desktop-$version"
$dll=Join-Path $dir '工坊自习室.dll'
$desktop=[Environment]::GetFolderPath('Desktop')
$path=Join-Path $desktop '工坊自习室.lnk'
$shell=New-Object -ComObject WScript.Shell
$link=$shell.CreateShortcut($path)
$base=[regex]::Escape((Join-Path $root 'artifacts\desktop'))
$localPattern='^"'+$base+'(?:-\d+\.\d+\.\d+)?\\工坊自习室\.dll" --desktop$'
if((Test-Path -LiteralPath $path) -and ($link.TargetPath -ne $dotnet -or $link.Arguments -notmatch $localPattern)){
    throw '桌面已有同名的其他快捷方式，已保留原文件。'
}
$options=@()
if($PackageSource){$options+=@('--source',$PackageSource)}
& $dotnet publish (Join-Path $root 'src\Atelier.csproj') -c Release -r win-x64 --self-contained false -p:UseAppHost=false -p:PublishSingleFile=false --artifacts-path (Join-Path $root 'artifacts\desktop-build') --output $dir @options
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $dll)){throw '桌面版构建未完成。请检查 .NET SDK，更新前先退出正在运行的桌面版。'}
$link.TargetPath=$dotnet
$link.Arguments='"'+$dll+'" --desktop'
$link.WorkingDirectory=$dir
$link.WindowStyle=1
$link.Description='桑多涅 · 工坊自习室（本机 .NET 桌面版）'
$link.IconLocation=(Join-Path $root 'src\Assets\Workshop.ico')+',0'
$link.Save()
$read=$shell.CreateShortcut($path)
if($read.TargetPath -ne $dotnet -or $read.Arguments -ne $link.Arguments){throw '快捷方式验证失败'}
Write-Output "桌面入口已更新 $path"
