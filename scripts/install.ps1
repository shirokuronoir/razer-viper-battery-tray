[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$appRoot = Split-Path -Parent $PSScriptRoot
$builtExe = Join-Path $appRoot 'dist\RazerViperBatteryTray.exe'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\RazerViperBatteryTray'
$installedExe = Join-Path $installDir 'RazerViperBatteryTray.exe'
$runKeyPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValueName = 'RazerViperBatteryTray'

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'build.ps1') | Out-Host
}
if (-not (Test-Path -LiteralPath $builtExe)) {
    throw "Built executable not found: $builtExe"
}

$running = Get-Process -Name 'RazerViperBatteryTray' -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
}

New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Copy-Item -LiteralPath $builtExe -Destination $installedExe -Force

if (-not (Test-Path -LiteralPath $runKeyPath)) {
    New-Item -Path $runKeyPath -Force | Out-Null
}
Set-ItemProperty -LiteralPath $runKeyPath -Name $runValueName -Value ('"' + $installedExe + '"')

$process = Start-Process -FilePath $installedExe -PassThru
Start-Sleep -Seconds 2
$verified = Get-Process -Id $process.Id -ErrorAction SilentlyContinue
if (-not $verified) {
    throw 'Tray application did not remain running after installation.'
}

[pscustomobject]@{
    InstalledExe = $installedExe
    ProcessId = $verified.Id
    StartupValue = (Get-ItemPropertyValue -LiteralPath $runKeyPath -Name $runValueName)
    Status = 'Running'
} | Format-List

