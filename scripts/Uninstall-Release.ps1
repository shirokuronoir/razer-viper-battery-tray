[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\RazerViperBatteryTray'
$installedExe = Join-Path $installDir 'RazerViperBatteryTray.exe'
$runKeyPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValueName = 'RazerViperBatteryTray'

$running = Get-Process -Name 'RazerViperBatteryTray' -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 250
}
if (Test-Path -LiteralPath $runKeyPath) {
    Remove-ItemProperty -LiteralPath $runKeyPath -Name $runValueName -ErrorAction SilentlyContinue
}
if (Test-Path -LiteralPath $installedExe) {
    Remove-Item -LiteralPath $installedExe -Force
}
if (Test-Path -LiteralPath $installDir) {
    Remove-Item -LiteralPath $installDir -Force -ErrorAction SilentlyContinue
}

Write-Host 'Razer Viper V3 Pro Battery Tray was uninstalled.'
Write-Host 'Razer Viper V3 Pro Battery Trayをアンインストールしました。'
