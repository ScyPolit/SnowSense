@echo off
set "OPENCLAW_ROOT=D:\scyDevelop\tools\OpenClaw"
set "PATH=%OPENCLAW_ROOT%\node;%PATH%"
set "OPENCLAW_STATE_DIR=%OPENCLAW_ROOT%\state"
set "OPENCLAW_CONFIG_PATH=%OPENCLAW_ROOT%\state\openclaw.json"
"%OPENCLAW_ROOT%\app\node_modules\.bin\openclaw.cmd" %*
