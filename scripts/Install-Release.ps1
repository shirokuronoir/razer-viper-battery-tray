[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$sourceExe = Join-Path $PSScriptRoot 'RazerViperBatteryTray.exe'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\RazerViperBatteryTray'
$installedExe = Join-Path $installDir 'RazerViperBatteryTray.exe'
$runKeyPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValueName = 'RazerViperBatteryTray'

if (-not (Test-Path -LiteralPath $sourceExe)) {
    throw "RazerViperBatteryTray.exe was not found beside Install.ps1."
}

$running = Get-Process -Name 'RazerViperBatteryTray' -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 250
}
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Copy-Item -LiteralPath $sourceExe -Destination $installedExe -Force

if (-not (Test-Path -LiteralPath $runKeyPath)) {
    New-Item -Path $runKeyPath -Force | Out-Null
}
Set-ItemProperty -LiteralPath $runKeyPath -Name $runValueName -Value ('"' + $installedExe + '"')

$process = Start-Process -FilePath $installedExe -PassThru
Start-Sleep -Seconds 2
if (-not (Get-Process -Id $process.Id -ErrorAction SilentlyContinue)) {
    throw 'The tray application did not remain running.'
}

Write-Host 'Razer Viper V3 Pro Battery Tray was installed and started.'
Write-Host 'Razer Viper V3 Pro Battery Trayをインストールして起動しました。'
