param([ValidateSet('win-x64', 'win-arm64')][string]$Runtime = 'win-x64')

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$portableExe = Join-Path $PSScriptRoot 'SolarLauncher.exe'
$published = if (Test-Path -LiteralPath $portableExe) {
    $PSScriptRoot
} else {
    Join-Path $projectRoot "artifacts\publish\$Runtime"
}
$sourceExe = Join-Path $published 'SolarLauncher.exe'
if (-not (Test-Path -LiteralPath $sourceExe)) {
    throw 'SolarLauncher.exe was not found. Publish the app first or keep this installer beside the release executable.'
}

$installDirectory = Join-Path $env:LOCALAPPDATA 'Programs\Solar Launcher'
$resolvedInstall = [System.IO.Path]::GetFullPath($installDirectory)
$expectedParent = [System.IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'Programs'))
if (-not $resolvedInstall.StartsWith($expectedParent + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to install to an unexpected location.'
}

$installedExe = Join-Path $resolvedInstall 'SolarLauncher.exe'
Get-Process -Name 'SolarLauncher' -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and [System.IO.Path]::GetFullPath($_.Path).Equals($installedExe, [System.StringComparison]::OrdinalIgnoreCase) } |
    Stop-Process -Force

$programs = [Environment]::GetFolderPath('Programs')
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$legacyPaths = @()
if (-not [string]::IsNullOrWhiteSpace($programs)) {
    $legacyPaths += @((Join-Path $programs 'Solar Launcher'), (Join-Path $programs 'Solar Launcher.lnk'), (Join-Path $programs 'SolarLauncher.lnk'), (Join-Path $programs 'Solar Launcher v2.lnk'), (Join-Path $programs 'SolarLauncher-v2.lnk'))
}
if (-not [string]::IsNullOrWhiteSpace($desktop)) {
    $legacyPaths += @((Join-Path $desktop 'Solar Launcher.lnk'), (Join-Path $desktop 'SolarLauncher.lnk'), (Join-Path $desktop 'Solar Launcher v2.lnk'), (Join-Path $desktop 'SolarLauncher-v2.lnk'))
}
foreach ($path in $legacyPaths) {
    if ([string]::IsNullOrWhiteSpace($path)) { continue }
    if (Test-Path -LiteralPath $path -PathType Container) {
        Remove-Item -LiteralPath $path -Recurse -Force
    } elseif (Test-Path -LiteralPath $path -PathType Leaf) {
        Remove-Item -LiteralPath $path -Force
    }
}

New-Item -ItemType Directory -Path $resolvedInstall -Force | Out-Null
Get-ChildItem -LiteralPath $published -File |
    Where-Object { $_.Name -notin @('Setup Solar Launcher.cmd', 'Install Solar Launcher.ps1') } |
    Copy-Item -Destination $resolvedInstall -Force

if (-not [string]::IsNullOrWhiteSpace($programs)) {
    $startMenuFolder = Join-Path $programs 'Solar Launcher'
    New-Item -ItemType Directory -Path $startMenuFolder -Force | Out-Null
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut((Join-Path $startMenuFolder 'Solar Launcher.lnk'))
    $shortcut.TargetPath = $installedExe
    $shortcut.WorkingDirectory = $resolvedInstall
    $shortcut.Description = 'Launch Roblox with Solar Launcher'
    $shortcut.IconLocation = "$installedExe,0"
    $shortcut.Save()
}

Start-Process -FilePath $installedExe -ArgumentList '--setup'
Write-Host "Solar Launcher was updated at $resolvedInstall. Complete the on-screen setup wizard to add the new Windows shortcuts."
