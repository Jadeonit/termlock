#Requires -Version 5.1
<#
.SYNOPSIS
    Remove the per-user TermLock installation.

.DESCRIPTION
    Stops TermLock, removes autostart and shortcuts, and deletes
    %LOCALAPPDATA%\Programs\TermLock. User data in %APPDATA%\TermLock
    (config, logs) is kept unless -PurgeData is passed.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\uninstall.ps1

.EXAMPLE
    .\uninstall.ps1 -PurgeData
#>
[CmdletBinding()]
param(
    [switch]$PurgeData
)

$ErrorActionPreference = "Stop"

$AppName = "TermLock"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\TermLock"
$DataDir = Join-Path $env:APPDATA "TermLock"

Write-Host ""
Write-Host "TermLock uninstaller" -ForegroundColor Green

Get-Process -Name $AppName -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

# Remove the autostart value even if the exe is already gone.
Remove-ItemProperty `
    -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" `
    -Name "TermLock" `
    -ErrorAction SilentlyContinue

# Ask the installed app to remove autostart too, when it still exists.
$exe = Join-Path $InstallDir "TermLock.exe"
if (Test-Path -LiteralPath $exe) {
    Start-Process -FilePath $exe -ArgumentList "--uninstall" -Wait
    Start-Sleep -Milliseconds 500
}

$shortcuts = @(
    (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\TermLock.lnk"),
    (Join-Path ([Environment]::GetFolderPath("Desktop")) "TermLock.lnk")
)

foreach ($shortcut in $shortcuts) {
    if ($shortcut -and (Test-Path -LiteralPath $shortcut)) {
        Remove-Item -LiteralPath $shortcut -Force
        Write-Host "  removed: $shortcut"
    }
}

# A freshly exited exe can still be locked for a moment by Defender or the
# shell. Retry a few times instead of failing the whole uninstall.
if (Test-Path -LiteralPath $InstallDir) {
    $removed = $false

    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            Remove-Item -LiteralPath $InstallDir -Recurse -Force
            $removed = $true
            break
        }
        catch {
            Start-Sleep -Milliseconds 500
        }
    }

    if ($removed) {
        Write-Host "  removed: $InstallDir"
    }
    else {
        Write-Warning "Could not remove $InstallDir. Close TermLock and run the uninstaller again."
    }
}

if ($PurgeData -and (Test-Path -LiteralPath $DataDir)) {
    Remove-Item -LiteralPath $DataDir -Recurse -Force
    Write-Host "  removed: $DataDir"
}
elseif (Test-Path -LiteralPath $DataDir) {
    Write-Host "  kept:    $DataDir (pass -PurgeData to delete config and logs)"
}

Write-Host ""
Write-Host "TermLock uninstalled." -ForegroundColor Green
Write-Host ""
