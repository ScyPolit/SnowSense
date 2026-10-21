@echo off
setlocal
set "UNITY=D:\scyDevelop\tools\Unity\Editors\6000.0.30f1\Editor\Unity.exe"
if not exist "%UNITY%" (
  echo Unity is not installed at %UNITY%
  exit /b 2
)
"%UNITY%" -batchmode -nographics -quit -projectPath "D:\scyDevelop\project" -executeMethod SnowSense.Editor.SnowSenseBootstrap.BuildWindowsFromCommandLine -logFile "D:\scyDevelop\project\Builds\Windows\build.log"
exit /b %errorlevel%
