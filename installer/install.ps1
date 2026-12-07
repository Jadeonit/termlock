#Requires -Version 5.1
<#
.SYNOPSIS
    Per-user installer for TermLock.

.DESCRIPTION
    Copies TermLock into %LOCALAPPDATA%\Programs\TermLock, creates Start Menu
    and Desktop shortcuts, enables autostart, and starts the tray app.
    No administrator rights are needed.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\install.ps1

.EXAMPLE
    .\install.ps1 -NoDesktopShortcut -NoStart
#>
[CmdletBinding()]
param(
    [string]$Source = "",
    [switch]$NoAutostart,
    [switch]$NoDesktopShortcut,
    [switch]$NoStart
)

$ErrorActionPreference = "Stop"

$AppName = "TermLock"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\TermLock"

function Resolve-SourceFolder {
    param([string]$Path)

    if ($Path) {
        return (Resolve-Path -LiteralPath $Path).Path
    }

    if (Test-Path -LiteralPath (Join-Path $PSScriptRoot "TermLock.exe")) {
        return $PSScriptRoot
    }

    $parent = Split-Path -Parent $PSScriptRoot
    if (Test-Path -LiteralPath (Join-Path $parent "TermLock.exe")) {
        return $parent
    }

    throw "TermLock.exe was not found. Run this script from the extracted release folder, or pass -Source <folder>."
}

$Source = Resolve-SourceFolder $Source
$sourceExe = Join-Path $Source "TermLock.exe"

if (-not (Test-Path -LiteralPath $sourceExe)) {
    throw "TermLock.exe was not found in $Source."
}

Write-Host ""
Write-Host "TermLock installer" -ForegroundColor Green
Write-Host "  source: $Source"
Write-Host "  target: $InstallDir"
Write-Host ""

# Stop a running copy so the exe can be replaced.
Get-Process -Name $AppName -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null

# Copy the whole publish folder (the framework build has DLLs and a runtimes
# folder; the self-contained build is a single exe).
Copy-Item -Path (Join-Path $Source "*") -Destination $InstallDir -Recurse -Force

# The install folder does not need the installer itself.
Remove-Item -LiteralPath (Join-Path $InstallDir "install.ps1") -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $InstallDir "README.md") -Force -ErrorAction SilentlyContinue

$exe = Join-Path $InstallDir "TermLock.exe"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Install failed: $exe is missing."
}

# Start Menu shortcut.
$startMenu = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
New-Item -ItemType Directory -Force -Path $startMenu | Out-Null

$shell = New-Object -ComObject WScript.Shell
$startLnk = Join-Path $startMenu "TermLock.lnk"
$shortcut = $shell.CreateShortcut($startLnk)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $InstallDir
$shortcut.Description = "TermLock privacy curtain"
$shortcut.Save()
Write-Host "  start menu: $startLnk"

# Optional Desktop shortcut.
if (-not $NoDesktopShortcut) {
    $desktop = [Environment]::GetFolderPath("Desktop")
    if ($desktop) {
        $desktopLnk = Join-Path $desktop "TermLock.lnk"
        $shortcut = $shell.CreateShortcut($desktopLnk)
        $shortcut.TargetPath = $exe
        $shortcut.WorkingDirectory = $InstallDir
        $shortcut.Description = "TermLock privacy curtain"
        $shortcut.Save()
        Write-Host "  desktop:    $desktopLnk"
    }
}

# Autostart via HKCU Run, using the installed exe path.
if (-not $NoAutostart) {
    Start-Process -FilePath $exe -ArgumentList "--install" -Wait
    Write-Host "  autostart:  HKCU\Software\Microsoft\Windows\CurrentVersion\Run"
}

if (-not $NoStart) {
    Start-Process -FilePath $exe
    Write-Host "  started:    $exe"
}

Write-Host ""
Write-Host "Done. Right-click the tray icon for settings." -ForegroundColor Green
Write-Host "Uninstall with: $InstallDir\uninstall.ps1"
Write-Host ""
