param([ValidateSet('Windows','Android')][string]$Target='Windows')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$workspaceRoot = Split-Path -Parent $projectRoot
$toolsRoot = Join-Path $workspaceRoot 'tools'
$editor = Join-Path $toolsRoot 'Unity\Editors\6000.0.30f1\Editor\Unity.exe'
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { throw 'Close the Unity Editor before batch building.' }
$env:GRADLE_USER_HOME = Join-Path $toolsRoot 'gradle-cache'
$env:TEMP = Join-Path $toolsRoot 'build-temp'
$env:TMP = $env:TEMP
$logs = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Force -Path $env:GRADLE_USER_HOME,$env:TEMP,$logs | Out-Null
$buildTarget = if ($Target -eq 'Android') { 'Android' } else { 'Win64' }
$method = 'SnowSense.Editor.IntegratedBuild.Build' + $Target
$log = Join-Path $logs ('build-' + $Target.ToLower() + '.log')
$process = Start-Process -FilePath $editor -ArgumentList @('-batchmode','-nographics','-quit','-projectPath',('"'+$projectRoot+'"'),'-buildTarget',$buildTarget,'-executeMethod',$method,'-logFile',('"'+$log+'"')) -WindowStyle Hidden -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Build failed. Inspect $log" }
Write-Output "Build succeeded: $Target"
