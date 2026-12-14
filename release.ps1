<#
.SYNOPSIS
    WPF_MES 发布脚本（UTF-8 with BOM）。

.DESCRIPTION
    无参数：Release 全量构建并生成完整部署包。
    传项目名：Release 构建该项目并生成只含变更文件的小更新包。

.PARAMETER Project
    要单独发布的项目名（不区分大小写，支持部分匹配），例如 SAJET、CodeMaker.Feature。

.PARAMETER OutputRoot
    产物根目录，默认 release。

.PARAMETER NoZip
    只保留 staging 目录，不压缩 zip。

.EXAMPLE
    .\release.ps1
    生成完整 Release 部署包

.EXAMPLE
    .\release.ps1 SAJET
    生成 SAJET 模块更新包

.EXAMPLE
    .\release.ps1 CodeMaker.Feature -Configuration Release  # 固定 Release，无需传配置
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$Project,

    [string]$OutputRoot = 'release',

    [switch]$NoZip
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

$Configuration = 'Release'
$TargetFramework = 'net10.0-windows'
$Solution = 'WPF_MES.slnx'
$HostBin = Join-Path $Root "WPF_MES_MVVM\bin\$Configuration\$TargetFramework"
$PublishRoot = Join-Path $Root $OutputRoot
$Stamp = Get-Date -Format 'yyyyMMdd_HHmm'

function Write-Step([string]$Message) { Write-Host "==> $Message" -ForegroundColor Cyan }
function Write-Ok([string]$Message) { Write-Host "OK: $Message" -ForegroundColor Green }
function Write-Fail([string]$Message) { Write-Host "失败: $Message" -ForegroundColor Red }

function New-Staging([string]$Name) {
    $path = Join-Path $PublishRoot $Name
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
    New-Item -ItemType Directory -Path $path -Force | Out-Null
    return $path
}

function Save-Zip([string]$Stage, [string]$ZipName) {
    if ($NoZip) { return }
    $zip = Join-Path $PublishRoot "$ZipName.zip"
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    Compress-Archive -Path (Join-Path $Stage '*') -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "压缩包：$zip" -ForegroundColor Yellow
}

function Copy-FilesToStage([string]$SourceDir, [string]$Relative, [string[]]$Patterns, [string[]]$Exclude = @()) {
    if (-not (Test-Path -LiteralPath $SourceDir)) { return }
    $dest = Join-Path $StageDir $Relative
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    foreach ($pattern in $Patterns) {
        Get-ChildItem -LiteralPath $SourceDir -Filter $pattern -File |
            Where-Object { $_.Name -notin $Exclude } |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $dest -Force }
    }
}

if (-not (Test-Path -LiteralPath $PublishRoot)) {
    New-Item -ItemType Directory -Path $PublishRoot -Force | Out-Null
}

if ([string]::IsNullOrWhiteSpace($Project)) {
    # ---------- 全量发布 ----------
    Write-Step "Release 全量构建：$Solution"
    & dotnet build $Solution -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { Write-Fail "构建失败，退出码：$LASTEXITCODE"; exit $LASTEXITCODE }

    $StageDir = New-Staging 'stage'
    Write-Step "整理完整部署包：$StageDir"

    # 根目录：EXE / DLL / deps.json / runtimeconfig.json，排除登录状态
    Get-ChildItem -LiteralPath $HostBin -File -Force |
        Where-Object { $_.Name -ne 'login.json' -and $_.Name -ne 'settings.json' } |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $StageDir -Force }

    # 插件与模块目录整体复制
    foreach ($dir in @('Modules', 'Features')) {
        $src = Join-Path $HostBin $dir
        if (Test-Path -LiteralPath $src) {
            Copy-Item -LiteralPath $src -Destination $StageDir -Recurse -Force
        }
    }

    # 配置：只带模板 SAJET.json，排除 login.json / settings.json 与运行时 Cache
    $configSources = @((Join-Path $HostBin 'config'), (Join-Path $HostBin 'Config'))
    $configSrc = $configSources | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($configSrc) {
        $configDst = Join-Path $StageDir 'config'
        New-Item -ItemType Directory -Path $configDst -Force | Out-Null
        Get-ChildItem -LiteralPath $configSrc -File -Filter '*.json' |
            Where-Object { $_.Name -ne 'login.json' -and $_.Name -ne 'settings.json' } |
            ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $configDst -Force }
    }

    Write-Ok "完整部署目录：$StageDir"
    Save-Zip $StageDir "WPF_MES_Release_$Stamp"
}
else {
    # ---------- 单库更新 ----------
    $projects = @(Get-ChildItem -Path $Root -Filter '*.csproj' -Recurse -File |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' })

    $matches = @($projects | Where-Object {
        $_.BaseName -ieq $Project -or $_.Directory.Name -ieq $Project
    })
    if ($matches.Count -eq 0) {
        $matches = @($projects | Where-Object { $_.BaseName -like "*$Project*" })
    }
    if ($matches.Count -eq 0) {
        Write-Fail "找不到项目：$Project"
        Write-Host '可用项目：' -ForegroundColor Yellow
        $projects | ForEach-Object { Write-Host ('  - ' + $_.BaseName) }
        exit 1
    }
    if ($matches.Count -gt 1) {
        Write-Fail "匹配到多个项目，请写完整名称：$Project"
        $matches | ForEach-Object { Write-Host ('  - ' + $_.BaseName) }
        exit 1
    }

    $target = $matches[0]
    Write-Step "Release 构建单项目：$($target.BaseName)"
    & dotnet build $target.FullName -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { Write-Fail "构建失败，退出码：$LASTEXITCODE"; exit $LASTEXITCODE }

    $td = Join-Path $target.Directory.FullName "bin\$Configuration\$TargetFramework"
    $safeName = $target.BaseName -replace '[^\w.-]', '_'
    $StageDir = New-Staging "update_${safeName}_$Stamp"

    switch -Wildcard ($target.BaseName) {
        'WPF_MES.Module.*' {
            Copy-FilesToStage $td 'Modules' @("$($target.BaseName).dll", "$($target.BaseName).pdb", "$($target.BaseName).version")
            Copy-FilesToStage $td 'Modules' @('Oracle.ManagedDataAccess.dll', 'System.DirectoryServices.Protocols.dll')
        }
        'WPF_MES_MVVM' {
            Copy-FilesToStage $td '.' @('WPF_MES_MVVM.exe', 'WPF_MES_MVVM.dll', 'WPF_MES_MVVM.pdb', 'WPF_MES_MVVM.deps.json', 'WPF_MES_MVVM.runtimeconfig.json')
            Copy-FilesToStage (Join-Path $HostBin 'config') 'config' @('*.json') @('login.json', 'settings.json')
        }
        'WPF_MES.Contracts' { Copy-FilesToStage $td '.' @('WPF_MES.Contracts.dll', 'WPF_MES.Contracts.pdb') }
        'WPF_MES.Shared' { Copy-FilesToStage $td '.' @('WPF_MES.Shared.dll', 'WPF_MES.Shared.pdb') }
        'CodeMaker.Feature' {
            Copy-FilesToStage $td 'Features' @('WPF_MES.Feature.CodeMaker.dll', 'WPF_MES.Feature.CodeMaker.pdb')
            Copy-FilesToStage $td 'Features\CodeMaker' @('*.dll', '*.pdb') @('WPF_MES.Feature.CodeMaker.dll', 'WPF_MES.Feature.CodeMaker.pdb', 'WPF_MES.Contracts.dll', 'WPF_MES.Contracts.pdb')
        }
        'CodeMaker.Core' { Copy-FilesToStage $td 'Features\CodeMaker' @('CodeMaker.Core.dll', 'CodeMaker.Core.pdb') }
        'CodeMaker.Data' { Copy-FilesToStage $td 'Features\CodeMaker' @('CodeMaker.Data.dll', 'CodeMaker.Data.pdb') }
        default { Copy-FilesToStage $td '.' @('*.dll', '*.pdb') }
    }

    if ($target.BaseName -eq 'WPF_MES.Module.SAJET') {
        Copy-FilesToStage (Join-Path $target.Directory.FullName 'Config') 'config' @('SAJET.json')
    }

    $fileCount = @(Get-ChildItem -LiteralPath $StageDir -Recurse -File).Count
    if ($fileCount -eq 0) { Write-Fail "更新包为空，请检查项目映射：$($target.BaseName)"; exit 1 }

    Write-Ok "更新包目录：$StageDir（$fileCount 个文件）"
    Save-Zip $StageDir "Update_${safeName}_$Stamp"
}

Write-Ok '发布完成'
