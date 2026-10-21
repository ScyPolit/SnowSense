param([Parameter(Mandatory=$true)][string]$Serial)
$projectRoot = Split-Path -Parent $PSScriptRoot
$workspaceRoot = Split-Path -Parent $projectRoot
$adb = Join-Path $workspaceRoot 'tools\Unity\Editors\6000.0.30f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$log = Join-Path $projectRoot 'Logs\usb-bridge.log'
$missingSince = $null
while ($true) {
    $devices = & $adb devices 2>$null
    $present = @($devices | Where-Object { $_ -match ('^' + [regex]::Escape($Serial) + '\s+device$') }).Count -gt 0
    if (!$present) {
        if (!$missingSince) { $missingSince=Get-Date }
        if (((Get-Date)-$missingSince).TotalMinutes -gt 10) { break }
    } else {
        $missingSince=$null
        $forward = & $adb -s $Serial reverse --list 2>$null
        if (!($forward -match 'tcp:8787 tcp:8787')) {
            & $adb -s $Serial reverse tcp:8787 tcp:8787 2>$null | Out-Null
            Add-Content -LiteralPath $log -Value ((Get-Date -Format o)+' restored USB voice forwarding')
        }
    }
    Start-Sleep -Seconds 3
}
