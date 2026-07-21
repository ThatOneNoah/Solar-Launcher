param([ValidateSet('win-x64', 'win-arm64')][string]$Runtime = 'win-x64')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$appOutput = Join-Path $root "artifacts\publish\$Runtime"
$setupOutput = Join-Path $root "artifacts\setup\$Runtime"
$payloadDirectory = Join-Path $root 'artifacts\setup-payload'
$payloadZip = Join-Path $payloadDirectory 'SolarLauncherPayload.zip'
& (Join-Path $PSScriptRoot 'generate-icon.ps1') -ProjectRoot $root

dotnet publish (Join-Path $root 'src\SolarLauncher\SolarLauncher.csproj') `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    --output $appOutput

Copy-Item (Join-Path $PSScriptRoot 'uninstall.ps1') (Join-Path $appOutput 'uninstall.ps1') -Force
$oldPackagedInstallers = @(
    (Join-Path $appOutput 'Install Solar Launcher.ps1'),
    (Join-Path $appOutput 'Setup Solar Launcher.cmd')
)
foreach ($path in $oldPackagedInstallers) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
}

New-Item -ItemType Directory -Path $payloadDirectory -Force | Out-Null
if (Test-Path -LiteralPath $payloadZip) { Remove-Item -LiteralPath $payloadZip -Force }
Compress-Archive -LiteralPath @(
    (Join-Path $appOutput 'SolarLauncher.exe'),
    (Join-Path $appOutput 'uninstall.ps1')
) -DestinationPath $payloadZip -CompressionLevel Optimal

$payloadProperty = "-p:SolarPayloadPath=$payloadZip"
dotnet publish (Join-Path $root 'src\SolarLauncher.Setup\SolarLauncher.Setup.csproj') `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    $payloadProperty `
    --output $setupOutput

Write-Host "Published Solar Launcher to $appOutput"
Write-Host "Published the normal setup wizard to $(Join-Path $setupOutput 'SolarLauncherSetup.exe')"
