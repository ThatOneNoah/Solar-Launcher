$ErrorActionPreference = 'Stop'

$installDirectory = Join-Path $env:LOCALAPPDATA 'Programs\Solar Launcher'
$resolvedInstall = [System.IO.Path]::GetFullPath($installDirectory)
$expectedParent = [System.IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'Programs'))
if (-not $resolvedInstall.StartsWith($expectedParent, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove an unexpected installation path.'
}

$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$programs = [Environment]::GetFolderPath('Programs')
$shortcutPaths = @()
if (-not [string]::IsNullOrWhiteSpace($desktop)) {
    $shortcutPaths += @((Join-Path $desktop 'Solar Launcher.lnk'), (Join-Path $desktop 'SolarLauncher.lnk'), (Join-Path $desktop 'Solar Launcher v2.lnk'))
}
if (-not [string]::IsNullOrWhiteSpace($programs)) {
    $shortcutPaths += @((Join-Path $programs 'Solar Launcher'), (Join-Path $programs 'Solar Launcher.lnk'), (Join-Path $programs 'SolarLauncher.lnk'), (Join-Path $programs 'Solar Launcher v2.lnk'))
}
foreach ($path in $shortcutPaths) {
    if (Test-Path -LiteralPath $path -PathType Container) { Remove-Item -LiteralPath $path -Recurse -Force }
    elseif (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path -Force }
}
Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\SolarLauncher' -Recurse -Force -ErrorAction SilentlyContinue

Write-Host 'Solar Launcher shortcuts and app registration were removed.'
Write-Host "You can now remove the remaining files at: $resolvedInstall"
