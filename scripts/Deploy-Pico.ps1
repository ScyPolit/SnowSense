param([string]$Serial)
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
& $PSScriptRoot\Start-Demo.ps1 -ServicesOnly
& $adb -s $Serial install -r $apk
if ($LASTEXITCODE -ne 0) { throw 'APK installation failed.' }
& $adb -s $Serial reverse tcp:8787 tcp:8787
if ($LASTEXITCODE -ne 0) { throw 'USB bridge port forwarding failed.' }
$monitorPath = Join-Path $PSScriptRoot 'Keep-UsbBridge.ps1'
$runningMonitor = Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($monitorPath) -and $_.Name -in @('pwsh.exe','powershell.exe') }
if (!$runningMonitor) { Start-Process -FilePath (Join-Path $PSHOME 'pwsh.exe') -ArgumentList @('-NoProfile','-File',('"'+$monitorPath+'"'),'-Serial',$Serial) -WindowStyle Hidden | Out-Null }
& $adb -s $Serial shell am force-stop com.snowsense.ski
& $adb -s $Serial shell monkey -p com.snowsense.ski -c android.intent.category.LAUNCHER 1
if ($LASTEXITCODE -ne 0) { throw 'App launch failed.' }
Write-Output 'PICO launched. Keep USB connected for the PC voice bridge.'
