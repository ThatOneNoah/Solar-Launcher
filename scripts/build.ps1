param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'generate-icon.ps1') -ProjectRoot $root
dotnet restore (Join-Path $root 'SolarLauncher.sln') --configfile (Join-Path $root 'NuGet.Config')
dotnet build (Join-Path $root 'SolarLauncher.sln') -c $Configuration --no-restore
