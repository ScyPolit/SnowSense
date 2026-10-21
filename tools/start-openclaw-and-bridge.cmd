@echo off
setlocal
set "OPENCLAW_ROOT=D:\scyDevelop\tools\OpenClaw"
set "PATH=%OPENCLAW_ROOT%\node;%PATH%"
set "OPENCLAW_STATE_DIR=%OPENCLAW_ROOT%\state"
set "OPENCLAW_CONFIG_PATH=%OPENCLAW_ROOT%\state\openclaw.json"
start "SnowSense OpenClaw" /D "%OPENCLAW_ROOT%" "%OPENCLAW_ROOT%\app\node_modules\.bin\openclaw.cmd" gateway run --port 18789 --bind loopback --compact
timeout /t 3 /nobreak >nul
start "SnowSense Voice Bridge" /D "D:\scyDevelop\project\voice-bridge" "D:\scyDevelop\project\voice-bridge\.venv\Scripts\python.exe" -m app
endlocal
