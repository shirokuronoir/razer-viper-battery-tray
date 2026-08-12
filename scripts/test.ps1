[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$appRoot = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $appRoot 'dist\RazerViperBatteryTray.exe'

& (Join-Path $PSScriptRoot 'build.ps1') | Out-Host

$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('RazerViperBatteryTray-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null

try {
    $selfTestPath = Join-Path $testRoot 'self-test.json'
    $probePath = Join-Path $testRoot 'probe.json'

    $selfTest = Start-Process -FilePath $exe -ArgumentList @('--self-test', $selfTestPath) -PassThru -Wait
    if ($selfTest.ExitCode -ne 0) {
        throw "Self-test failed with exit code $($selfTest.ExitCode)."
    }

    $probe = Start-Process -FilePath $exe -ArgumentList @('--once', $probePath) -PassThru -Wait
    if ($probe.ExitCode -ne 0) {
        throw "Battery probe failed with exit code $($probe.ExitCode)."
    }

    $selfTestResult = Get-Content -LiteralPath $selfTestPath -Raw | ConvertFrom-Json
    $probeResult = Get-Content -LiteralPath $probePath -Raw | ConvertFrom-Json

    if (-not $selfTestResult.passed) {
        throw 'Parser self-test did not pass.'
    }
    if ($selfTestResult.refreshIntervalMinutes -ne 10) {
        throw "Unexpected refresh interval: $($selfTestResult.refreshIntervalMinutes) minutes."
    }
    if (-not $probeResult.found -or $probeResult.level -lt 0 -or $probeResult.level -gt 100) {
        throw 'No valid Razer Viper V3 Pro battery reading was found.'
    }
    if ($probeResult.connected -ne $true) {
        throw 'Windows PnP did not report Razer Viper V3 Pro as connected.'
    }

    [pscustomobject]@{
        SelfTest = 'PASS'
        RefreshIntervalMinutes = [int]$selfTestResult.refreshIntervalMinutes
        Device = $probeResult.device
        Level = [int]$probeResult.level
        Status = $probeResult.status
        Connected = [bool]$probeResult.connected
        Timestamp = $probeResult.timestamp
        Source = $probeResult.source
    } | Format-List
}
finally {
    if (Test-Path -LiteralPath $testRoot) {
        Remove-Item -LiteralPath $testRoot -Recurse -Force
    }
}
