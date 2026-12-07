#Requires -Version 5.1
<#
.SYNOPSIS
    Build the two release zips locally, the same way the GitHub release
    workflow does.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\installer\package.ps1
#>
[CmdletBinding()]
param(
    [string]$Output = "artifacts",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\TermLock\TermLock.csproj"
$outputPath = Join-Path $root $Output

Push-Location $root

try {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath -Recurse -Force
    }

    $selfContained = Join-Path $outputPath "self-contained"
    $framework = Join-Path $outputPath "framework"

    New-Item -ItemType Directory -Force -Path $selfContained | Out-Null
    New-Item -ItemType Directory -Force -Path $framework | Out-Null

    Write-Host "Publishing self-contained..." -ForegroundColor Green
    dotnet publish $project `
        -c $Configuration -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -o $selfContained

    Write-Host "Publishing framework-dependent..." -ForegroundColor Green
    dotnet publish $project `
        -c $Configuration -r win-x64 --self-contained false `
        -o $framework

    foreach ($dir in @($selfContained, $framework)) {
        Copy-Item (Join-Path $PSScriptRoot "install.ps1") $dir -Force
        Copy-Item (Join-Path $PSScriptRoot "uninstall.ps1") $dir -Force
        Copy-Item (Join-Path $PSScriptRoot "README.md") $dir -Force
    }

    $selfZip = Join-Path $outputPath "termlock-win-x64-selfcontained.zip"
    $frameworkZip = Join-Path $outputPath "termlock-win-x64-framework.zip"

    Compress-Archive -Path (Join-Path $selfContained "*") -DestinationPath $selfZip
    Compress-Archive -Path (Join-Path $framework "*") -DestinationPath $frameworkZip

    $lines = Get-ChildItem (Join-Path $outputPath "*.zip") | ForEach-Object {
        $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash
        "$hash  $($_.Name)"
    }
    $lines | Set-Content (Join-Path $outputPath "SHA256SUMS.txt")

    Write-Host ""
    Get-ChildItem $outputPath | Select-Object Name, Length | Format-Table -AutoSize
    Write-Host "Done: $outputPath" -ForegroundColor Green
}
finally {
    Pop-Location
}
