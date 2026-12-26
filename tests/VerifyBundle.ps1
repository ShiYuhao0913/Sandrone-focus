#requires -Version 7.2
# 检查本地发布文件中压缩的程序集，逐个比对嵌入资源与源文件。
param([string]$Root=(Split-Path -Parent $PSScriptRoot),[string]$Executable='.\app\工坊自习室.exe',[switch]$CheckBuild)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $Root
try {
$exe=(Resolve-Path -LiteralPath $Executable).Path
$signature=[Convert]::FromHexString('8B1202B96A612038727B930214D7A03213F5B9E6EFAE3318EE3B2DCE24B36AAE')
$binary=[IO.File]::ReadAllBytes($exe)
$pos=[Text.Encoding]::Latin1.GetString($binary).IndexOf([Text.Encoding]::Latin1.GetString($signature),[StringComparison]::Ordinal)
if($pos -lt 8){throw '未发现单文件清单'}
$header=[BitConverter]::ToInt64($binary,$pos-8)
$ms=[IO.MemoryStream]::new($binary)
$ms.Position=$header
$r=[IO.BinaryReader]::new($ms)
$major=$r.ReadUInt32()
$minor=$r.ReadUInt32()
$count=$r.ReadInt32()
$id=$r.ReadString()
if($major -ne 6){throw '不支持当前清单格式'}
$ms.Position+=40
$list=@{}
for($i=0;$i -lt $count;$i++) {
    $offset=$r.ReadInt64()
    $size=$r.ReadInt64()
    $compressed=$r.ReadInt64()
    $type=$r.ReadByte()
    $file=$r.ReadString()
    $list[$file] = [pscustomobject]@{Name=$file;Offset=$offset;Size=$size;Compressed=$compressed;Type=$type}
}
"清单 $major.$minor 共 $count 个文件"
function Read-BundleBytes([string]$name) {
    $item=$list[$name]
    if($null -eq $item){throw "缺失 $name"}
    $ms.Position=$item.Offset
    if(!$item.Compressed){return ,$r.ReadBytes([int]$item.Size)}
    $deflate=[IO.Compression.DeflateStream]::new($ms,[IO.Compression.CompressionMode]::Decompress,$true)
    $target=[IO.MemoryStream]::new()
    try {
        $deflate.CopyTo($target)
        if ($target.Length -ne $item.Size) {throw "$name 解压大小不匹配"}
        return ,$target.ToArray()
    } finally { $target.Dispose(); $deflate.Dispose() }
}
function Assert-BundleFile([byte[]]$bytes,[string]$path) {
    $expected=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $actual=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
    if($expected -ne $actual){throw "$path 文件内容不匹配"}
}
$dll=Read-BundleBytes '工坊自习室.dll'
if($CheckBuild){Assert-BundleFile $dll '.\src\bin\Release\net9.0-windows\win-x64\工坊自习室.dll'}
$assembly=[Reflection.Assembly]::Load($dll)
function Assert-BundleStream([IO.Stream]$stream,[string]$path) {
    if ($null -eq $stream) { throw "未找到 $path 的嵌入资源" }
    $target=[IO.MemoryStream]::new()
    try {
        $stream.CopyTo($target)
        Assert-BundleFile $target.ToArray() $path
    } finally {
        $stream.Dispose()
        $target.Dispose()
    }
}
$voices=Get-ChildItem -LiteralPath '.\试听' -Filter '*.wav' -File
if($voices.Count -ne 46 -or @($assembly.GetManifestResourceNames() -match '\.wav$').Count -ne 46) {throw '语音数量不为 46'}
foreach($voice in $voices) {
    Assert-BundleStream $assembly.GetManifestResourceStream('voice.'+$voice.Name) $voice.FullName
}
'通过 46 条 WAV 内容校验'
Assert-BundleStream $assembly.GetManifestResourceStream('Atelier.AppCatalog.tsv') '.\src\Engine\AppCatalog.tsv'
'通过应用规则校验'
$wpfResources=[System.Resources.ResourceReader]::new($assembly.GetManifestResourceStream('工坊自习室.g.resources'))
$wpfFiles=$wpfResources.GetEnumerator() | Where-Object {$_.Key -like 'assets/*'}
if($wpfFiles.Count -ne 2){throw '图像数量不符'}
foreach($item in $wpfFiles) {
    Assert-BundleStream $item.Value (Join-Path '.\src' $item.Key)
    "通过 $($item.Key) 文件校验"
}
$wpfResources.Dispose()
$config=[Text.Encoding]::UTF8.GetString((Read-BundleBytes '工坊自习室.runtimeconfig.json')) | ConvertFrom-Json
if($config.runtimeOptions.includedFrameworks.Count -lt 2){throw '运行时信息有误'}
$config.runtimeOptions.includedFrameworks | Select-Object name,version
$r.Dispose()
$ms.Dispose()

} finally { Pop-Location }
