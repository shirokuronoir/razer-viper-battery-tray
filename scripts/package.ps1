[CmdletBinding()]
param(
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
$appRoot = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $appRoot 'dist\RazerViperBatteryTray.exe'
$releaseRoot = Join-Path $appRoot 'dist\release'
$stage = Join-Path $releaseRoot ('RazerViperBatteryTray-v' + $Version)
$zip = Join-Path $releaseRoot ('RazerViperBatteryTray-v' + $Version + '-win-anycpu.zip')
$checksums = Join-Path $releaseRoot 'SHA256SUMS.txt'

& (Join-Path $PSScriptRoot 'build.ps1') | Out-Host
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Executable not found: $exe"
}

if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Copy-Item -LiteralPath $exe -Destination (Join-Path $stage 'RazerViperBatteryTray.exe')
Copy-Item -LiteralPath (Join-Path $appRoot 'README.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $appRoot 'README.ja.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $appRoot 'LICENSE') -Destination $stage
Copy-Item -LiteralPath (Join-Path $appRoot 'CHANGELOG.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-Release.ps1') -Destination (Join-Path $stage 'Install.ps1')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Uninstall-Release.ps1') -Destination (Join-Path $stage 'Uninstall.ps1')

if (Test-Path -LiteralPath $zip) {
    Remove-Item -LiteralPath $zip -Force
}
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
$hash = Get-FileHash -Algorithm SHA256 -LiteralPath $zip
Set-Content -LiteralPath $checksums -Value ($hash.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($zip)) -Encoding ascii

[pscustomobject]@{
    Version = $Version
    Archive = $zip
    Sha256 = $hash.Hash.ToLowerInvariant()
    Size = (Get-Item -LiteralPath $zip).Length
} | Format-List

