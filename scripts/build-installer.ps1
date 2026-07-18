[CmdletBinding()]
param(
    [string]$Version = '1.0.1',
    [switch]$SkipAppBuild
)

$ErrorActionPreference = 'Stop'
$appRoot = Split-Path -Parent $PSScriptRoot
$installerSource = Join-Path $appRoot 'installer\RazerViperBatteryTray.iss'
$output = Join-Path $appRoot ('dist\installer\RazerViperBatteryTray-Setup-v' + $Version + '.exe')
$isccCandidates = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
    'C:\Program Files\Inno Setup 6\ISCC.exe'
)
$iscc = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1

if (-not $iscc) {
    throw 'Inno Setup 6 was not found. Install JRSoftware.InnoSetup with winget, then retry.'
}

if (-not $SkipAppBuild) {
    & (Join-Path $PSScriptRoot 'build.ps1') | Out-Host
}

& $iscc "/DMyAppVersion=$Version" $installerSource
if ($LASTEXITCODE -ne 0) {
    throw "Installer build failed with exit code $LASTEXITCODE."
}
if (-not (Test-Path -LiteralPath $output)) {
    throw "Installer output was not found: $output"
}

$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $output
[pscustomobject]@{
    Version = $Version
    Installer = $output
    Sha256 = $hash.Hash.ToLowerInvariant()
    Size = (Get-Item -LiteralPath $output).Length
} | Format-List
