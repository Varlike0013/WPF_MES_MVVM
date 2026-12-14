<#
.SYNOPSIS
    WPF_MES 构建脚本（UTF-8 with BOM）。

.DESCRIPTION
    不传参数时编译整个解决方案；传入项目名称时只编译该库/模块。

.PARAMETER Project
    要单独编译的项目名称（不区分大小写，支持部分匹配），例如 WPF_MES.Shared。
    留空则编译整个解决方案。

.PARAMETER Configuration
    Debug 或 Release，默认 Debug。

.EXAMPLE
    .\build.ps1
    编译整个解决方案（Debug）

.EXAMPLE
    .\build.ps1 WPF_MES.Shared
    单独编译 WPF_MES.Shared

.EXAMPLE
    .\build.ps1 SAJET -Configuration Release
    以 Release 编译 SAJET 模块
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$Project,

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'

# 让控制台以 UTF-8 输出中文
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# 切到脚本所在目录，保证从任意位置调用都能解析相对路径
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

$solution = 'WPF_MES.slnx'

function Write-Step([string]$Message) {
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Write-Ok([string]$Message) {
    Write-Host "OK: $Message" -ForegroundColor Green
}

function Write-Fail([string]$Message) {
    Write-Host "失败: $Message" -ForegroundColor Red
}

if ([string]::IsNullOrWhiteSpace($Project)) {
    if (-not (Test-Path $solution)) {
        Write-Fail "找不到解决方案文件：$solution"
        exit 1
    }

    Write-Step "编译整个解决方案：$solution ($Configuration)"
    & dotnet build $solution -c $Configuration --nologo
    $code = $LASTEXITCODE
}
else {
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
        Write-Fail "项目名称匹配到多个项目，请写完整名称：$Project"
        $matches | ForEach-Object { Write-Host ('  - ' + $_.BaseName) }
        exit 1
    }

    $target = $matches[0]
    Write-Step "单独编译项目：$($target.BaseName) ($Configuration)"
    & dotnet build $target.FullName -c $Configuration --nologo
    $code = $LASTEXITCODE
}

if ($code -eq 0) {
    Write-Ok '编译成功'
}
else {
    Write-Fail "编译失败，退出码：$code"
}

exit $code
