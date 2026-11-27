@echo off
chcp 65001 >nul
echo Uruchamianie budowania 3xPik v2.0.0 PRO...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
pause
