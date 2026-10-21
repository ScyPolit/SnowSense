param([switch]$ServicesOnly)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$workspaceRoot = Split-Path -Parent $projectRoot
$openclawRoot = Join-Path $workspaceRoot 'tools\OpenClaw'
$bridgeRoot = Join-Path $projectRoot 'voice-bridge'
$logRoot = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Force -Path $logRoot | Out-Null
$directConfig = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\SnowSense\雪境智感\mobile-ai-config.json'
$directAi = !$ServicesOnly -and (Test-Path -LiteralPath $directConfig)
function Test-LocalHealth([int]$Port) {
    try { return (Invoke-WebRequest -Uri "http://127.0.0.1:$Port/health" -TimeoutSec 2 -UseBasicParsing).StatusCode -eq 200 } catch { return $false }
}
if (!$directAi -and !(Test-Path -LiteralPath (Join-Path $bridgeRoot '.env'))) { throw 'Configure direct AI or voice-bridge/.env first. See DELIVERY.md.' }
if (!$directAi -and !(Test-LocalHealth 18789)) {
    $env:OPENCLAW_STATE_DIR = Join-Path $openclawRoot 'state'
    $env:OPENCLAW_CONFIG_PATH = Join-Path $openclawRoot 'state\openclaw.json'
    $env:OPENCLAW_NO_RESPAWN = '1'
    Start-Process -FilePath (Join-Path $openclawRoot 'node\node.exe') -ArgumentList @(('"'+(Join-Path $openclawRoot 'app\node_modules\openclaw\openclaw.mjs')+'"'),'gateway','run') -WorkingDirectory $openclawRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logRoot 'openclaw-demo.log') -RedirectStandardError (Join-Path $logRoot 'openclaw-demo-error.log') | Out-Null
    $readyUntil = (Get-Date).AddSeconds(40)
    while (!(Test-LocalHealth 18789) -and (Get-Date) -lt $readyUntil) { Start-Sleep -Milliseconds 500 }
    if (!(Test-LocalHealth 18789)) { throw 'OpenClaw failed to start. Inspect Logs/openclaw-demo-error.log locally.' }
}
if (!$directAi -and !(Test-LocalHealth 8787)) {
    Start-Process -FilePath (Join-Path $bridgeRoot '.venv\Scripts\python.exe') -ArgumentList @('-m','uvicorn','app.main:app','--host','127.0.0.1','--port','8787') -WorkingDirectory $bridgeRoot -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logRoot 'bridge-demo.log') -RedirectStandardError (Join-Path $logRoot 'bridge-demo-error.log') | Out-Null
    $readyUntil = (Get-Date).AddSeconds(15)
    while (!(Test-LocalHealth 8787) -and (Get-Date) -lt $readyUntil) { Start-Sleep -Milliseconds 300 }
    if (!(Test-LocalHealth 8787)) { throw 'Voice bridge failed to start. Inspect Logs/bridge-demo-error.log locally.' }
}
if($directAi) {Write-Output 'Direct AI configuration found; no PC bridge services are needed.'} else {Write-Output 'OpenClaw and voice bridge are ready.'}
if (!$ServicesOnly) {
    $player = Join-Path $projectRoot 'Builds\Windows\SnowSense.exe'
    if (!(Test-Path -LiteralPath $player)) { throw 'Windows build missing. Run Build-Project.ps1 -Target Windows.' }
    Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList @('-logFile',('"'+(Join-Path $logRoot 'windows-player.log')+'"')) | Out-Null
}
