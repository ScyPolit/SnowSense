param([string]$Serial,[switch]$LegacyBridge,[switch]$SkipAiConfiguration)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$workspaceRoot = Split-Path -Parent $projectRoot
$adb = Join-Path $workspaceRoot 'tools\Unity\Editors\6000.0.30f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$apk = Join-Path $projectRoot 'Builds\Android\SnowSense.apk'
if (!(Test-Path -LiteralPath $apk)) { throw 'APK missing. Run Build-Project.ps1 -Target Android.' }
if (!$Serial) {
    $deviceLines = @(& $adb devices | Where-Object { $_ -match '^\S+\s+device$' })
    if ($deviceLines.Count -ne 1) { throw 'Connect and authorize exactly one headset, or pass -Serial.' }
    $Serial = ($deviceLines[0] -split '\s+')[0]
}
if($LegacyBridge) { & $PSScriptRoot\Start-Demo.ps1 -ServicesOnly }
& $adb -s $Serial install -r $apk
if ($LASTEXITCODE -ne 0) { throw 'APK installation failed.' }
$monitorPath = Join-Path $PSScriptRoot 'Keep-UsbBridge.ps1'
$runningMonitor = Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($monitorPath) -and $_.Name -in @('pwsh.exe','powershell.exe') }
if($LegacyBridge) {
    & $adb -s $Serial reverse tcp:8787 tcp:8787
    if ($LASTEXITCODE -ne 0) { throw 'USB bridge port forwarding failed.' }
    if (!$runningMonitor) { Start-Process -FilePath (Join-Path $PSHOME 'pwsh.exe') -ArgumentList @('-NoProfile','-File',('"'+$monitorPath+'"'),'-Serial',$Serial) -WindowStyle Hidden | Out-Null }
} else {
    $runningMonitor | Where-Object { $_.CommandLine.Contains($Serial) } | ForEach-Object { Stop-Process -Id $_.ProcessId }
    & $adb -s $Serial reverse --remove tcp:8787 2>$null | Out-Null
    if(!$SkipAiConfiguration) {
        $python=Join-Path $projectRoot 'voice-bridge\.venv\Scripts\python.exe'
        & $python (Join-Path $PSScriptRoot 'configure_standalone_ai.py') --serial $Serial
        if($LASTEXITCODE -ne 0) {throw 'Standalone AI provisioning failed'}
    }
}
& $adb -s $Serial shell am force-stop com.snowsense.ski
& $adb -s $Serial shell monkey -p com.snowsense.ski -c android.intent.category.LAUNCHER 1
if ($LASTEXITCODE -ne 0) { throw 'App launch failed.' }
if($LegacyBridge) {Write-Output 'Legacy bridge mode prepared.'} else {Write-Output 'PICO standalone mode launched. USB may be disconnected after setup; online AI uses headset Wi-Fi.'}
