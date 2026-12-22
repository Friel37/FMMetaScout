@echo off
cd /d "%~dp0"
if not exist "dist\runtime\node.exe" (
 echo dist\runtime\node.exe is missing. Re-extract FMMetaScout, or run: node app\server.js
 pause
 exit /b 1
)
start "" http://localhost:8765
"dist\runtime\node.exe" app\server.js
pause
