[CmdletBinding()]
param(
    [string]$Version = '1.0.1'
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
$installerResult = & (Join-Path $PSScriptRoot 'build-installer.ps1') -Version $Version -SkipAppBuild | Out-String
$installer = Join-Path $appRoot ('dist\installer\RazerViperBatteryTray-Setup-v' + $Version + '.exe')
if (-not (Test-Path -LiteralPath $installer)) {
    throw "Installer not found after build: $installer`n$installerResult"
}

$zipHash = Get-FileHash -Algorithm SHA256 -LiteralPath $zip
$installerHash = Get-FileHash -Algorithm SHA256 -LiteralPath $installer
$checksumLines = @(
    ($installerHash.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($installer)),
    ($zipHash.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($zip))
)
Set-Content -LiteralPath $checksums -Value $checksumLines -Encoding ascii

[pscustomobject]@{
    Version = $Version
    Installer = $installer
    InstallerSha256 = $installerHash.Hash.ToLowerInvariant()
    Archive = $zip
    ArchiveSha256 = $zipHash.Hash.ToLowerInvariant()
    Checksums = $checksums
} | Format-List
