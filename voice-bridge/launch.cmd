@echo off
setlocal
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
  echo [voice-bridge] Creating virtual environment...
  py -3 -m venv .venv || exit /b 1
)

echo [voice-bridge] Installing dependencies...
".venv\Scripts\python.exe" -m pip install -r requirements.txt || exit /b 1

echo [voice-bridge] Starting on configured host/port...
".venv\Scripts\python.exe" -m app
endlocal
